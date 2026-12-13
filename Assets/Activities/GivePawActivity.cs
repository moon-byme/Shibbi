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
        private Image halo, glow, hand, cuff;
        private Texture2D haloTexture;
        private Sprite haloSprite;
        private Renderer groundHaloRenderer;
        private Transform groundHaloTransform;
        private Vector3 groundHaloBaseScale;
        private Transform groundHaloOriginalParent;
        private Vector3 groundHaloOriginalLocalPosition;
        private Quaternion groundHaloOriginalLocalRotation;
        private Vector3 groundHaloOriginalLocalScale;
        private bool groundHaloOriginalEnabled;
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
        public bool Available => phase == Phase.Request && groundHaloRenderer != null && groundHaloRenderer.enabled;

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
            CreateGroundRenderer();
            handVisual=new HandCursorVisual(canvas,"GivePaw",handSprite);
            hand=handVisual.Hand;cuff=handVisual.Cuff;
            view.GivePaw = this;
            selector.Entered += OnEntered;
            selector.Exited += OnExited;
            selector.Selected += OnSelected;
        }

        private void CreateGroundHalo()
        {
            haloSprite=CreateRing();
            glow=CreateImage("GivePawHaloGlow",haloSprite,new Vector2(72,72));
            halo=CreateImage("GivePawHalo",haloSprite,new Vector2(64,64));
            glow.color=new Color(1,.74f,.29f,0);
            halo.color=new Color(1,.77f,.32f,0);
            halo.enabled=false;
        }

        private void CreateGroundRenderer()
        {
            var source=restTarget!=null?restTarget.GetComponentInChildren<Renderer>(true):null;
            if(source==null)return;
            groundHaloRenderer=source;
            groundHaloTransform=source.transform;
            groundHaloBaseScale=source.transform.lossyScale;
            groundHaloOriginalParent=source.transform.parent;
            groundHaloOriginalLocalPosition=source.transform.localPosition;
            groundHaloOriginalLocalRotation=source.transform.localRotation;
            groundHaloOriginalLocalScale=source.transform.localScale;
            groundHaloOriginalEnabled=source.enabled;
        }

        private Image CreateImage(string objectName,Sprite sprite,Vector2 size)
        {
            var image=new GameObject(objectName,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(canvas.transform,false);
            image.transform.SetAsFirstSibling();
            image.rectTransform.sizeDelta=size;image.sprite=sprite;image.raycastTarget=false;image.enabled=false;
            return image;
        }

        private Sprite CreateRing()
        {
            const int size=256;
            haloTexture=new Texture2D(size,size,TextureFormat.RGBA32,false)
                {name="GivePaw ground ring",hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float radius=new Vector2((x-127.5f)/128,(y-127.5f)/128).magnitude;
                float distance=Mathf.Abs(radius-.86f);
                float alpha=Mathf.Exp(-Mathf.Pow(distance/.035f,2));
                pixels[y*size+x]=new Color(1,1,1,alpha);
            }
            haloTexture.SetPixels32(pixels);haloTexture.Apply(false,true);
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
            restTarget.SetVisible(false);
            if(groundHaloRenderer!=null)
            {
                groundHaloTransform.SetParent(null,true);
                groundHaloTransform.position=GroundCenter();
                groundHaloTransform.rotation=Quaternion.Euler(90,0,0);
                groundHaloTransform.localScale=groundHaloBaseScale;
                groundHaloRenderer.enabled=false;
            }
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
                    if(groundHaloRenderer!=null)groundHaloRenderer.enabled=true;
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

        private void LateUpdate()
        {
            if (!Available || view == null || view.ActivityCamera == null) return;
            if (!ProjectArea(view.ActivityCamera, canvas.scaleFactor, out var center, out _)) return;
            Place(halo, center);
            ProjectVisualEllipse(view.ActivityCamera, out var visualRadii);
            halo.rectTransform.sizeDelta = visualRadii * 2;
            glow.rectTransform.sizeDelta = visualRadii * 2.25f;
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
            var color = halo.color;
            color.a = Mathf.Lerp(.95f, .82f, pulse);
            halo.color = color;
            var glowColor=glow.color;
            glowColor.a=Mathf.Lerp(.20f,.08f,pulse);
            glow.color=glowColor;
            glow.rectTransform.localScale=Vector3.one*(scale*1.08f);
            halo.rectTransform.localScale=Vector3.one*scale;
            if(groundHaloTransform!=null)groundHaloTransform.localScale=groundHaloBaseScale*scale;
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

        private void ProjectVisualEllipse(Camera camera,out Vector2 radii)
        {
            var center=GroundCenter();
            var projected=camera.WorldToScreenPoint(center);
            var x=camera.WorldToScreenPoint(center+Vector3.right*groundHaloRadius);
            var z=camera.WorldToScreenPoint(center+Vector3.forward*groundHaloRadius);
            radii=new Vector2(Mathf.Max(26,Mathf.Abs(x.x-projected.x)),Mathf.Max(18,Mathf.Abs(z.y-projected.y)))*1.12f;
        }

        private void Place(Image image,Vector2 screen)
        {
            var eventCamera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:view.ActivityCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform,screen,eventCamera,out var local);
            image.rectTransform.anchoredPosition=local;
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
            if(groundHaloRenderer!=null)groundHaloRenderer.enabled=false;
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
            RestoreGroundHalo();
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
            if(halo!=null)Destroy(halo.gameObject);
            if(glow!=null)Destroy(glow.gameObject);
            if(haloSprite!=null)Destroy(haloSprite);
            if(haloTexture!=null)Destroy(haloTexture);
            RestoreGroundHalo();
        }

        private void RestoreGroundHalo()
        {
            if(groundHaloTransform==null)return;
            groundHaloTransform.SetParent(groundHaloOriginalParent,false);
            groundHaloTransform.localPosition=groundHaloOriginalLocalPosition;
            groundHaloTransform.localRotation=groundHaloOriginalLocalRotation;
            groundHaloTransform.localScale=groundHaloOriginalLocalScale;
            if(groundHaloRenderer!=null)groundHaloRenderer.enabled=groundHaloOriginalEnabled;
        }

        private void Record(string name, float duration = 0, string reason = "", PointerSample? sample = null)
        {
            log.Record(attempt, name, sample ?? selector.CaptureSample(), duration, reason, ActivityId, requestOrigin);
        }
    }
}
