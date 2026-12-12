using System;
using Petble.Communication;
using Petble.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Petble.Activities
{
    [DisallowMultipleComponent]
    public sealed class GivePawActivity : MonoBehaviour, IDwellTarget
    {
        private enum Phase { Idle, Request, Greeting, CancelledGreeting }
        private const string ActivityId = "give-paw";
        private static readonly int GivePaw = Animator.StringToHash("GivePaw");
        private static readonly int Hold = Animator.StringToHash("Base Layer.GivePaw.Hold");
        private static readonly int Exit = Animator.StringToHash("Base Layer.GivePaw.Exit");
        private static readonly int TailWag = Animator.StringToHash("TailWag");
        private static readonly Vector2 HaloRadii = new Vector2(60, 40);

        private RestActivityController rest;
        private PetNeedsController needs;
        private DwellSelector selector;
        private RestInteractionTarget restTarget;
        private RestPoseController pose;
        private ProgressionController progression;
        private RestInterfaceView view;
        private InteractionEventLog log;
        private Transform paw;
        private Canvas canvas;
        private Sprite pictogram;
        private Image halo, hand;
        private Texture2D fallbackHaloTexture;
        private Sprite fallbackHaloSprite;
        private Phase phase;
        private string attempt;
        private Vector2 selectedAt;
        private float greetingTime;
        private bool paused, completed, ownsTail, observedMotion;
        private bool silentRequest;

        public bool IsActive => phase != Phase.Idle;
        internal bool IsReady => isActiveAndEnabled && hand != null;
        internal bool UsesHand => phase == Phase.Request || phase == Phase.Greeting;
        internal bool FollowsPointer => phase == Phase.Request;
        public bool Available => phase == Phase.Request && halo != null && halo.enabled;

        internal void Configure(RestActivityController restActivity, PetNeedsController communication,
            DwellSelector dwell, RestInteractionTarget previousTarget, RestPoseController restPose,
            ProgressionController rewards, RestInterfaceView ui, InteractionEventLog eventLog)
        {
            rest = restActivity;
            needs = communication;
            selector = dwell;
            restTarget = previousTarget;
            pose = restPose;
            progression = rewards;
            view = ui;
            log = eventLog;
            canvas = ui.ActivityCanvas;
            if (canvas == null || ui.ActivityCamera == null || pose.Animator == null) return;
            foreach (Transform joint in pose.Animator.GetComponentsInChildren<Transform>(true))
                if (joint.name == "LF_toes_jnt.109") { paw = joint; break; }

            pictogram = Resources.Load<Sprite>("GivePaw/Pictogram");
            var handSprite = Resources.Load<Sprite>("GivePaw/OpenPalm");
            var haloSprite = ui.ActivityHalo ?? CreateFallbackHalo();
            if (paw == null || pictogram == null || handSprite == null || haloSprite == null) return;

            halo = CreateImage("GivePawHalo", haloSprite, HaloRadii * 2);
            halo.transform.SetAsFirstSibling();
            halo.color = new Color(1, .76f, .32f, .85f);
            hand = CreateImage("GivePawOpenPalm", handSprite, new Vector2(99, 57));
            hand.rectTransform.pivot = new Vector2(.60f, .68f);
            view.GivePaw = this;
            selector.Entered += OnEntered;
            selector.Exited += OnExited;
            selector.Selected += OnSelected;
        }

        private Image CreateImage(string objectName, Sprite sprite, Vector2 size)
        {
            var image = new GameObject(objectName, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(canvas.transform, false);
            image.rectTransform.sizeDelta = size;
            image.sprite = sprite;
            image.raycastTarget = false;
            image.enabled = false;
            return image;
        }

        public bool TryRequest()=>TryRequest(fromMenu:false);

        internal bool TryRequest(bool fromMenu)
        {
            if (!IsReady || IsActive || !rest.CanRequestGivePaw(fromMenu) ||
                !selector.HasConfiguration || !(fromMenu?needs.TryRequestSilent(PetNeedType.GivePaw, pictogram):needs.TryRequest(PetNeedType.GivePaw, pictogram))) return false;

            phase = Phase.Request;
            silentRequest=fromMenu;
            attempt = Guid.NewGuid().ToString("N");
            completed = false;
            observedMotion = false;
            selector.SetTarget(this);
            Record("request_presented");
            return true;
        }

        private void Update()
        {
            if (!IsActive) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && Application.isFocused)
            {
                if (keyboard.spaceKey.wasPressedThisFrame) SetPaused(!paused);
                if (keyboard.escapeKey.wasPressedThisFrame) Cancel();
            }
            if (paused || !IsActive) return;

            if (phase == Phase.Request)
            {
                if (needs.ActiveNeed != PetNeedType.GivePaw) { Cancel(); return; }
                if ((silentRequest || needs.ThoughtBubble.Opacity >= .99f) && !selector.IsSelecting)
                {
                    halo.enabled = true;
                    selector.BeginSelection();
                }
                return;
            }

            if (!pose.Ready) { Finish(); return; }
            greetingTime += Mathf.Min(.1f, Time.unscaledDeltaTime);
            var animator = pose.Animator;
            var state = animator.GetCurrentAnimatorStateInfo(0);
            observedMotion |= !pose.IsIdle;
            if (pose.IsIdle && observedMotion)
            {
                Finish(atStableIdle: true);
                return;
            }

            if (phase == Phase.Greeting && state.fullPathHash == Hold && !completed)
            {
                completed = true;
                ownsTail = !animator.GetBool(TailWag);
                if (ownsTail) animator.SetBool(TailWag, true);
                if (progression.Complete(ActivityId, attempt))
                {
                    view.PlayActivitySuccess();
                    Record("activity_completed");
                    Record("reward_granted", reason: "recreational");
                }
            }
        }

        private Vector3 PawScreen() => view.ActivityCamera.WorldToScreenPoint(paw.position);

        public bool ProjectArea(Camera camera, float scale, out Vector2 center, out Vector2 radii)
        {
            center = radii = Vector2.zero;
            if (!Available || camera == null) return false;
            Vector3 projected = camera.WorldToScreenPoint(paw.position);
            radii = HaloRadii * scale;
            center = (Vector2)projected + new Vector2(0, 32 * scale);
            Rect safe = Screen.safeArea;
            center = new Vector2(Mathf.Clamp(center.x, safe.xMin + radii.x, safe.xMax - radii.x),
                Mathf.Clamp(center.y, safe.yMin + radii.y, safe.yMax - radii.y));
            return projected.z > camera.nearClipPlane && camera.pixelRect.Contains(projected);
        }

        internal bool DrawPointer(bool valid, Vector2 screen, bool show)
        {
            if (hand == null) return false;
            if (Available && ProjectArea(view.ActivityCamera, canvas.scaleFactor, out Vector2 center, out _))
                Place(halo, center);

            hand.enabled = show && UsesHand && (!FollowsPointer || valid);
            if (!hand.enabled) return false;

            if (FollowsPointer) { hand.color = Color.white; Place(hand, screen); return true; }

            var state = pose.Animator.GetCurrentAnimatorStateInfo(0);
            float approach = Mathf.SmoothStep(0, 1, Mathf.Clamp01(greetingTime / .45f));
            Vector2 contact = (Vector2)PawScreen() - Vector2.up * (7 * canvas.scaleFactor);
            Place(hand, Vector2.Lerp(selectedAt, contact, approach));
            float alpha = state.fullPathHash == Exit ? 1 - Mathf.Clamp01(state.normalizedTime * 1.8f) : 1;
            hand.color = new Color(1, 1, 1, alpha);
            return true;
        }

        private void Place(Image image, Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)canvas.transform, screen, null, out Vector2 local);
            image.rectTransform.anchoredPosition = local;
        }

        private void OnEntered(PointerSample sample)
        {
            if (phase == Phase.Request) Record("target_entered", sample: sample);
        }

        private void OnExited(PointerSample sample, float seconds, string reason)
        {
            if (phase == Phase.Request) Record("target_exited", seconds, reason, sample);
        }

        private void OnSelected(PointerSample sample, float seconds)
        {
            if (phase != Phase.Request) return;
            if (!pose.IsIdle) { Cancel(); return; }
            Record("selection_completed", seconds, sample: sample);
            view.PlayTargetConfirmed();
            needs.ClearNeed();
            halo.enabled = false;
            selectedAt = Vector2.Scale(sample.Position, new Vector2(Screen.width, Screen.height));
            greetingTime = 0;
            phase = Phase.Greeting;
            pose.Animator.SetTrigger(GivePaw);
        }

        public void SetPaused(bool value)
        {
            if (!IsActive || paused == value) return;
            paused = value;
            selector.StopSelection("paused");
            needs.SetPaused(value);
            pose.SetPaused(value);
            view.SetPaused(value);
            Record(value ? "paused" : "resumed");
        }

        public void Cancel()
        {
            if (!IsActive || phase == Phase.CancelledGreeting) return;
            SetPaused(false);
            selector.StopSelection("cancelled");
            Record("cancelled");
            if (phase == Phase.Request || pose.IsIdle) { Finish(atStableIdle: pose.IsIdle); return; }
            // Allow the original clip to finish lowering the paw.
            phase = Phase.CancelledGreeting;
            hand.enabled = false;
            ReleaseTail();
        }

        private void ReleaseTail()
        {
            if (ownsTail && pose.Ready) pose.Animator.SetBool(TailWag, false);
            ownsTail = false;
        }

        private void Finish(bool atStableIdle = false)
        {
            SetPaused(false);
            ReleaseTail();
            if (needs.ActiveNeed == PetNeedType.GivePaw) needs.ClearNeed();
            if (pose.Ready) pose.Animator.ResetTrigger(GivePaw);
            phase = Phase.Idle;
            halo.enabled = hand.enabled = false;
            selector.SetTarget(restTarget);
            if (atStableIdle && completed) rest.BeginFreeInterval(ActivityId, attempt);
        }

        private void OnDisable()
        {
            if (IsActive) Finish();
        }

        private void OnDestroy()
        {
            if (selector != null)
            {
                selector.Entered -= OnEntered;
                selector.Exited -= OnExited;
                selector.Selected -= OnSelected;
            }
            if (halo != null) Destroy(halo.gameObject);
            if (hand != null) Destroy(hand.gameObject);
            if (fallbackHaloSprite != null) Destroy(fallbackHaloSprite);
            if (fallbackHaloTexture != null) Destroy(fallbackHaloTexture);
        }

        private Sprite CreateFallbackHalo()
        {
            const int size = 128;
            fallbackHaloTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "GivePaw fallback halo",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float radius = new Vector2((x - 63.5f) / 64f, (y - 63.5f) / 64f).magnitude;
                float alpha = Mathf.Exp(-Mathf.Pow(Mathf.Abs(radius - .84f) / .045f, 2f));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            fallbackHaloTexture.SetPixels32(pixels);
            fallbackHaloTexture.Apply(false, true);
            fallbackHaloSprite = Sprite.Create(fallbackHaloTexture, new Rect(0f, 0f, size, size), Vector2.one * .5f);
            return fallbackHaloSprite;
        }

        private void Record(string name, float duration = 0, string reason = "", PointerSample? sample = null)
        {
            log.Record(attempt, name, sample ?? selector.CaptureSample(), duration, reason, ActivityId);
        }
    }
}
