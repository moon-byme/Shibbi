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
        private static readonly Vector2 InteractionRadii = new Vector2(78, 62);
        private const float HaloCycleSeconds = 2.6f;
        [SerializeField, Min(.05f)] private float groundHaloRadius = .28f;
        [SerializeField, Min(.05f)] private float groundInteractionRadius = .40f;
        [SerializeField] private Vector3 groundOffset = Vector3.zero;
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
        private LineRenderer halo, glow;
        private Material haloMaterial, glowMaterial;
        private Image hand, cuff;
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

            CreateGroundHalo();
            handVisual=new HandCursorVisual(canvas,"GivePaw",handSprite);
            hand=handVisual.Hand;cuff=handVisual.Cuff;
            view.GivePaw = this;
            selector.Entered += OnEntered;
            selector.Exited += OnExited;
            selector.Selected += OnSelected;
        }

        private void CreateGroundHalo()
        {
            haloMaterial=CreateHaloMaterial("GivePaw ground halo",new Color(1,.77f,.32f,0));
            glowMaterial=CreateHaloMaterial("GivePaw ground glow",new Color(1,.74f,.29f,0));
            glow=CreateGroundRing("GivePawHaloGlow",groundHaloRadius*1.08f,.075f,glowMaterial);
            halo=CreateGroundRing("GivePawHalo",groundHaloRadius,.035f,haloMaterial);
            glow.transform.SetSiblingIndex(halo.transform.GetSiblingIndex());
            halo.enabled=glow.enabled=false;
        }

        private Material CreateHaloMaterial(string name,Color color)
        {
            var shader=Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            var material=new Material(shader){name=name,hideFlags=HideFlags.HideAndDontSave};
            material.color=color;
            return material;
        }

        private LineRenderer CreateGroundRing(string objectName,float radius,float width,Material material)
        {
            var ring=new GameObject(objectName).AddComponent<LineRenderer>();
            ring.useWorldSpace=false;ring.loop=true;ring.positionCount=64;ring.widthMultiplier=width;
            ring.numCapVertices=4;ring.numCornerVertices=4;ring.material=material;
            for(int i=0;i<ring.positionCount;i++)
            {
                float angle=i*Mathf.PI*2/ring.positionCount;
                ring.SetPosition(i,new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius));
            }
            ring.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows=false;ring.alignment=LineAlignment.View;
            ring.transform.position=GroundCenter()+Vector3.up*.012f;
            return ring;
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
            restTarget.SetVisible(false);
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
            halo.transform.position = GroundCenter() + Vector3.up*.012f;
            glow.transform.position = halo.transform.position;
            halo.transform.localScale = new Vector3(scale, 1, scale);
            glow.transform.localScale = new Vector3(scale, 1, scale);
            var color = haloMaterial.color;
            color.a = Mathf.Lerp(.95f, .82f, pulse);
            haloMaterial.color = color;
            var glowColor = glowMaterial.color;
            glowColor.a = Mathf.Lerp(.20f, .08f, pulse);
            glowMaterial.color = glowColor;
            haloTime = Mathf.Repeat(haloTime + Mathf.Min(.1f, Time.unscaledDeltaTime), HaloCycleSeconds);
        }

        private float GroundY() => restTarget != null ? restTarget.transform.position.y : paw.position.y;

        private Vector3 GroundCenter()
        {
            var point=paw.position+groundOffset;
            point.y=GroundY();
            return point;
        }

        public bool ProjectArea(Camera camera, float scale, out Vector2 center, out Vector2 radii)
        {
            center = radii = Vector2.zero;
            if (!Available || camera == null) return false;
            Vector3 worldCenter=GroundCenter();
            Vector3 projected = camera.WorldToScreenPoint(worldCenter);
            Vector3 xProjected=camera.WorldToScreenPoint(worldCenter+Vector3.right*groundInteractionRadius);
            Vector3 zProjected=camera.WorldToScreenPoint(worldCenter+Vector3.forward*groundInteractionRadius);
            radii = new Vector2(Mathf.Max(InteractionRadii.x*scale,Mathf.Abs(xProjected.x-projected.x)),
                Mathf.Max(InteractionRadii.y*scale,Mathf.Abs(zProjected.y-projected.y)));
            center = projected;
            Rect safe = Screen.safeArea;
            center = new Vector2(Mathf.Clamp(center.x, safe.xMin + radii.x, safe.xMax - radii.x),
                Mathf.Clamp(center.y, safe.yMin + radii.y, safe.yMax - radii.y));
            return projected.z > camera.nearClipPlane && camera.pixelRect.Contains(projected);
        }

        internal bool DrawPointer(bool valid, Vector2 screen, bool show)
        {
            if (hand == null) return false;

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
            if (haloMaterial != null) Destroy(haloMaterial);
            if (glowMaterial != null) Destroy(glowMaterial);
        }

        private void Record(string name, float duration = 0, string reason = "", PointerSample? sample = null)
        {
            log.Record(attempt, name, sample ?? selector.CaptureSample(), duration, reason, ActivityId, requestOrigin);
        }
    }
}
