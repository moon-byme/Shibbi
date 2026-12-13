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
        private static readonly Vector2 HaloVisualRadii = new Vector2(32, 32);
        private static readonly Vector2 InteractionRadii = new Vector2(78, 62);
        private const float HaloCycleSeconds = 2.6f;
        [SerializeField] private Vector2 haloOffset = new Vector2(-6, 24);
        private string requestOrigin;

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
        private Image halo, glow, hand, cuff;
        private Texture2D haloTexture;
        private Sprite haloSprite;
        private HandCursorVisual handVisual;
        private Phase phase;
        private string attempt;
        private Vector2 selectedAt;
        private float greetingTime;
        private float haloTime;
        private bool paused, completed, ownsTail, observedMotion;

        public bool IsActive => phase != Phase.Idle;
        internal bool IsPaused => paused;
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
            if (paw == null || pictogram == null || handSprite == null) return;

            haloSprite = CreateRing();
            glow = CreateImage("GivePawHaloGlow", haloSprite, HaloVisualRadii * 2.45f);
            halo = CreateImage("GivePawHalo", haloSprite, HaloVisualRadii * 2);
            glow.transform.SetAsFirstSibling();
            halo.transform.SetSiblingIndex(glow.transform.GetSiblingIndex() + 1);
            glow.color = new Color(1, .74f, .29f, 0);
            halo.color = new Color(1, .77f, .32f, 0);
            handVisual=new HandCursorVisual(canvas,"GivePaw",handSprite);
            hand=handVisual.Hand;cuff=handVisual.Cuff;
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

        private Sprite CreateRing()
        {
            const int size=256;
            haloTexture=new Texture2D(size,size,TextureFormat.RGBA32,false)
                {name="GivePaw soft ring",hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float radius=new Vector2((x-127.5f)/128,(y-127.5f)/128).magnitude;
                float distance=Mathf.Abs(radius-.86f);
                float alpha=Mathf.Exp(-Mathf.Pow(distance/.035f,2));
                pixels[y*size+x]=new Color(1,1,1,alpha);
            }
            haloTexture.SetPixels32(pixels);
            haloTexture.Apply(false,true);
            return Sprite.Create(haloTexture,new Rect(0,0,size,size),Vector2.one*.5f);
        }

        public bool TryRequest()=>TryRequest(fromMenu:false,origin:"operator");

        internal bool TryRequest(bool fromMenu,string origin=null)
        {
            if (!IsReady || IsActive || !rest.CanRequestGivePaw(fromMenu) ||
                !selector.HasConfiguration || !needs.TryRequest(PetNeedType.GivePaw, pictogram)) return false;

            requestOrigin=fromMenu?"child_initiated":origin??"automatic";
            phase = Phase.Request;
            attempt = Guid.NewGuid().ToString("N");
            completed = false;
            observedMotion = false;
            haloTime = 0;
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
                if (needs.ThoughtBubble.Opacity >= .99f && !selector.IsSelecting)
                {
                    halo.enabled = glow.enabled = true;
                    selector.BeginSelection();
                }
                if (halo.enabled) AnimateHalo();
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
                    Record("activity_completed");
                    Record("reward_granted", reason: "recreational");
                }
            }
        }

        private Vector3 PawScreen() => view.ActivityCamera.WorldToScreenPoint(paw.position);

        private void AnimateHalo()
        {
            float phase = haloTime / HaloCycleSeconds;
            const float contractionEnd = .72f;
            float pulse = phase < contractionEnd
                ? Mathf.SmoothStep(0, 1, phase / contractionEnd)
                : Mathf.SmoothStep(1, 0, (phase - contractionEnd) / (1 - contractionEnd));
            float scale = 1.10f * Mathf.Lerp(1.12f, 1.02f, pulse);
            halo.rectTransform.localScale = new Vector3(scale, scale, 1);
            var color = halo.color;
            color.a = Mathf.Lerp(.95f, .82f, pulse);
            halo.color = color;
            var glowColor = glow.color;
            glowColor.a = Mathf.Lerp(.20f, .08f, pulse);
            glow.color = glowColor;
            glow.rectTransform.localScale = new Vector3(scale * 1.08f, scale * 1.08f, 1);
            haloTime = Mathf.Repeat(haloTime + Mathf.Min(.1f, Time.unscaledDeltaTime), HaloCycleSeconds);
        }

        public bool ProjectArea(Camera camera, float scale, out Vector2 center, out Vector2 radii)
        {
            center = radii = Vector2.zero;
            if (!Available || camera == null) return false;
            Vector3 projected = camera.WorldToScreenPoint(paw.position);
            radii = InteractionRadii * scale;
            center = (Vector2)projected + haloOffset * scale;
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

            cuff.enabled = hand.enabled = show && UsesHand && (!FollowsPointer || valid);
            if (!hand.enabled) return false;

            if (FollowsPointer) { PlaceHand(screen, 1); return true; }

            var state = pose.Animator.GetCurrentAnimatorStateInfo(0);
            float approach = Mathf.SmoothStep(0, 1, Mathf.Clamp01(greetingTime / .45f));
            Vector2 contact = (Vector2)PawScreen() - Vector2.up * (7 * canvas.scaleFactor);
            float alpha = state.fullPathHash == Exit ? 1 - Mathf.Clamp01(state.normalizedTime * 1.8f) : 1;
            PlaceHand(Vector2.Lerp(selectedAt, contact, approach), alpha);
            return true;
        }

        private void PlaceHand(Vector2 screen, float alpha)
        {
            handVisual.Place(screen,alpha);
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
            needs.ClearNeed();
            halo.enabled = glow.enabled = false;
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
            cuff.enabled = hand.enabled = false;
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
            halo.enabled = glow.enabled = cuff.enabled = hand.enabled = false;
            selector.SetTarget(restTarget);
            if (atStableIdle && completed) rest.BeginFreeInterval(ActivityId, attempt, requestOrigin);
        }

        private void OnDisable()
        {
            if (IsActive) Finish();
        }

        private void OnDestroy()
        {
            handVisual?.Dispose();
            if (selector != null)
            {
                selector.Entered -= OnEntered;
                selector.Exited -= OnExited;
                selector.Selected -= OnSelected;
            }
            if (halo != null)
            {
                Destroy(halo.gameObject);
            }
            if (glow != null) Destroy(glow.gameObject);
            if (haloSprite != null) Destroy(haloSprite);
            if (haloTexture != null) Destroy(haloTexture);
        }

        private void Record(string name, float duration = 0, string reason = "", PointerSample? sample = null)
        {
            log.Record(attempt, name, sample ?? selector.CaptureSample(), duration, reason, ActivityId, requestOrigin);
        }
    }
}
