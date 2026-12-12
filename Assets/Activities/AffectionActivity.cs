using System;
using Petble.Communication;
using Petble.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Petble.Activities
{
    // Activity-specific presentation; pointer, dwell, requests and rewards remain shared.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(900)]
    public sealed class AffectionActivity : MonoBehaviour, IDwellTarget
    {
        private enum Phase { Idle, Request, Reacting, Returning }
        private static readonly int TailWag = Animator.StringToHash("TailWag");
        [SerializeField] private Vector2 haloRadii = new Vector2(90, 66);
        [SerializeField] private Vector2 haloOffset = new Vector2(8, 28);
        [SerializeField] private Vector2 haloVisualRadii = new Vector2(34, 14);
        [SerializeField, Min(2)] private float reactionSeconds = 4;
        [SerializeField, Min(.2f)] private float expressionBlendSeconds = .75f;
        [SerializeField,Min(.2f)] private float rewardMomentSeconds=1.25f;
        [SerializeField] private Vector2 reactionHandOffset=new Vector2(-5,24);
        [SerializeField,Min(0)] private float strokeHeight=7;
        [SerializeField,Min(.6f)] private float strokePeriodSeconds=1.4f;
        private AffectionReactionPose reactionPose;
        private Transform[] reactionBones;
        private Quaternion[] baseRotations;
        private HandCursorVisual handVisual;
        private Vector2 selectedAt;
        private bool cancelled;
        private float cancelledAt;
        private RestActivityController rest;
        private PetNeedsController needs;
        private DwellSelector selector;
        private RestInteractionTarget previousTarget;
        private RestPoseController pose;
        private ProgressionController progression;
        private RestInterfaceView view;
        private InteractionEventLog log;
        private Canvas canvas;
        private Transform head, jaw;
        private Sprite pictogram, ringSprite;
        private Texture2D ringTexture;
        private Image halo, glow, progress;
        private Phase phase;
        private bool paused, completed, ownsTail, expressionApplied;
        private bool silentRequest;
        private float clock, haloClock, expressionWeight, tailWeight;
        private int tailLayer=-1, stableFrames;
        private string attempt, requestOrigin;
        public bool IsActive => phase != Phase.Idle;
        public bool FollowsPointer => phase == Phase.Request;
        public bool IsPaused => paused;
        internal bool UsesHand => IsActive;
        public bool IsReady => isActiveAndEnabled && halo != null && head != null && pictogram != null && reactionPose != null;
        public bool Available => FollowsPointer && !paused && halo != null && halo.enabled;

        internal void Configure(RestActivityController owner, PetNeedsController communication, DwellSelector dwell,
            RestInteractionTarget target, RestPoseController body, ProgressionController rewards,
            RestInterfaceView presentation, InteractionEventLog eventLog)
        {
            rest=owner;needs=communication;selector=dwell;previousTarget=target;pose=body;
            progression=rewards;view=presentation;log=eventLog;canvas=view.ActivityCanvas;
            if(canvas==null||view.ActivityCamera==null||pose.Animator==null)return;
            foreach(var joint in pose.Animator.GetComponentsInChildren<Transform>(true))
            {
                if(joint.name=="head_jnt.40")head=joint;
                if(joint.name=="jaw_jnt.41")jaw=joint;
            }
            reactionPose=Resources.Load<AffectionReactionPose>("Affection/ReactionPose");
            if(reactionPose==null||reactionPose.responseClip==null||reactionPose.animatedJoints==null)return;
            var joints=pose.Animator.GetComponentsInChildren<Transform>(true);
            reactionBones=ResolveBones(joints,reactionPose.animatedJoints);
            if(reactionBones==null||reactionBones.Length==0)return;
            baseRotations=new Quaternion[reactionBones.Length];
            pictogram=Resources.Load<Sprite>("Affection/Pictogram");
            tailLayer=pose.Animator.GetLayerIndex("Tail");
            if(head==null||jaw==null||pictogram==null||tailLayer<0)return;
            var palm=Resources.Load<Sprite>("Affection/PettingHand");if(palm==null)return;
            // Use the original palm orientation for Carinho; do not mirror or
            // rotate it, so the hand keeps the approved natural reading.
            handVisual=new HandCursorVisual(canvas,"Affection",palm,false);handVisual.Hand.preserveAspect=true;handVisual.Hand.rectTransform.pivot=new Vector2(.9f,.5f);view.Affection=this;
            ringSprite=CreateRing();
            glow=CreateImage("AffectionGlow",new Color(1,.75f,.28f,.12f));
            halo=CreateImage("AffectionHalo",new Color(1,.77f,.32f,.88f));
            progress=CreateImage("AffectionProgress",new Color(1,.96f,.72f,1));
            glow.transform.SetSiblingIndex(0);halo.transform.SetSiblingIndex(1);
            progress.transform.SetSiblingIndex(2);
            progress.type=Image.Type.Filled;progress.fillMethod=Image.FillMethod.Radial360;
            progress.fillOrigin=(int)Image.Origin360.Top;progress.fillClockwise=true;
            selector.Entered+=OnEntered;selector.Exited+=OnExited;selector.Selected+=OnSelected;
        }
        private Image CreateImage(string name, Color color)
        {
            var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(canvas.transform,false);image.transform.SetAsFirstSibling();
            image.rectTransform.sizeDelta=haloVisualRadii*2;image.sprite=ringSprite;image.color=color;
            image.raycastTarget=false;image.enabled=false;return image;
        }
        private Sprite CreateRing()
        {
            const int size=256;
            ringTexture=new Texture2D(size,size,TextureFormat.RGBA32,false)
                {name="Affection soft ring",hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float radius=new Vector2((x-127.5f)/128,(y-127.5f)/128).magnitude;
                float distance=Mathf.Abs(radius-.86f);
                float alpha=Mathf.Exp(-Mathf.Pow(distance/.035f,2));
                pixels[y*size+x]=new Color(1,1,1,alpha);
            }
            ringTexture.SetPixels32(pixels);ringTexture.Apply(false,true);
            return Sprite.Create(ringTexture,new Rect(0,0,size,size),Vector2.one*.5f);
        }
        public bool TryRequest()=>TryRequest(false,"operator");
        internal bool TryRequest(bool fromMenu,string origin=null)
        {
            if(!IsReady||IsActive||!rest.CanRequestGivePaw(fromMenu)||!selector.HasConfiguration||
                !(fromMenu?needs.TryRequestSilent(PetNeedType.Affection,pictogram):needs.TryRequest(PetNeedType.Affection,pictogram)))return false;
            cancelled=false;silentRequest=fromMenu;phase=Phase.Request;completed=false;clock=haloClock=expressionWeight=0;stableFrames=0;
            attempt=Guid.NewGuid().ToString("N");requestOrigin=fromMenu?"child_initiated":origin??"automatic";
            selector.SetTarget(this);Record("request_presented");return true;
        }
        private void Update()
        {
            RestoreExpression();
            if(!IsActive)return;
            var keyboard=Keyboard.current;
            if(keyboard!=null&&Application.isFocused)
            {
                if(keyboard.spaceKey.wasPressedThisFrame)SetPaused(!paused);
            }
            if(paused||!IsActive)return;
            if(!pose.Ready){Record("activity_unavailable",reason:"animator_unavailable");Finish(false);return;}
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            if(phase==Phase.Request)
            {
                if(needs.ActiveNeed!=PetNeedType.Affection){Cancel();return;}
                if(silentRequest||needs.ThoughtBubble.Opacity>=.99f)
                {halo.enabled=glow.enabled=progress.enabled=true;if(!selector.IsSelecting)selector.BeginSelection();}
                haloClock+=dt;return;
            }
            clock+=dt;
            expressionWeight=Mathf.MoveTowards(expressionWeight,phase==Phase.Reacting?1:0,dt/expressionBlendSeconds);
            if(phase==Phase.Reacting&&clock>=Mathf.Max(expressionBlendSeconds,rewardMomentSeconds)&&expressionWeight>=.99f&&!completed)
            {
                // Credit after the response has visibly blended in, never on invitation/selection.
                completed=true;
                if(progression.Complete("affection",attempt))
                {Record("activity_completed");Record("reward_granted",reason:"recreational");}
            }
            if(phase==Phase.Reacting&&clock>=reactionSeconds)phase=Phase.Returning;
            if(phase==Phase.Returning&&expressionWeight<=0&&pose.IsIdle)
            {if(++stableFrames>=2)Finish(true);}
            else stableFrames=0;
        }
        private void LateUpdate()
        {
            if(!IsActive)return;
            if(phase==Phase.Request)
            {
                if(!Available||!ProjectArea(view.ActivityCamera,canvas.scaleFactor,out var center,out _))return;
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform,center,null,out var local);
                halo.rectTransform.anchoredPosition=glow.rectTransform.anchoredPosition=progress.rectTransform.anchoredPosition=local;
                float breath=(1-Mathf.Cos(haloClock*Mathf.PI*2/3.2f))*.5f;
                halo.rectTransform.localScale=Vector3.one*Mathf.Lerp(1.15f,1.02f,breath);
                glow.rectTransform.localScale=Vector3.one*Mathf.Lerp(1.30f,1.13f,breath);
                progress.rectTransform.localScale=Vector3.one*1.02f;
                progress.fillAmount=selector.Progress;
                return;
            }
            for(int i=0;i<reactionBones.Length;i++)baseRotations[i]=reactionBones[i].localRotation;
            float time=(cancelled?cancelledAt:clock)*reactionPose.responseClip.length/(reactionSeconds+expressionBlendSeconds);
            reactionPose.responseClip.SampleAnimation(pose.Animator.gameObject,Mathf.Min(time,reactionPose.responseClip.length));
            for(int i=0;i<reactionBones.Length;i++)
                reactionBones[i].localRotation=Quaternion.Slerp(baseRotations[i],reactionBones[i].localRotation,expressionWeight);
            if(handVisual.Hand.enabled)PlaceReactionHand();
            expressionApplied=true;
        }
        public bool ProjectArea(Camera camera,float scale,out Vector2 center,out Vector2 radii)
        {
            center=radii=Vector2.zero;
            if(!Available||camera==null||head==null)return false;
            var screen=camera.WorldToScreenPoint(head.position);
            if(screen.z<=camera.nearClipPlane||!camera.pixelRect.Contains(screen))return false;
            radii=haloRadii*scale;center=(Vector2)screen+haloOffset*scale;
            Rect safe=Screen.safeArea;
            center=new Vector2(Mathf.Clamp(center.x,safe.xMin+radii.x,safe.xMax-radii.x),
                Mathf.Clamp(center.y,safe.yMin+radii.y,safe.yMax-radii.y));
            return true;
        }
        private void OnEntered(PointerSample sample){if(FollowsPointer)Record("target_entered",sample:sample);}
        private void OnExited(PointerSample sample,float seconds,string reason){if(FollowsPointer)Record("target_exited",seconds,reason,sample);}
        private void OnSelected(PointerSample sample,float seconds)
        {
            if(!FollowsPointer||paused)return;
            if(!pose.IsIdle){Cancel();return;}
            Record("selection_completed",seconds,sample:sample);needs.ClearNeed();HideHalo();
            view.PlayTargetConfirmed();
            selectedAt=Vector2.Scale(sample.Position,new Vector2(Screen.width,Screen.height));
            clock=0;phase=Phase.Reacting;
            ownsTail=!pose.Animator.GetBool(TailWag);tailWeight=pose.Animator.GetLayerWeight(tailLayer);
            if(ownsTail){pose.Animator.SetLayerWeight(tailLayer,1);pose.Animator.SetBool(TailWag,true);}
        }
        public void SetPaused(bool value)
        {
            if(!IsActive||paused==value)return;
            paused=value;selector.StopSelection("paused");needs.SetPaused(value);pose.SetPaused(value);view.SetPaused(value);
            if(phase==Phase.Request)halo.enabled=glow.enabled=progress.enabled=!value;
            Record(value?"paused":"resumed");
        }
        public void Cancel()
        {
            if(!IsActive)return;
            SetPaused(false);selector.StopSelection("cancelled");Record("cancelled");
            if(phase==Phase.Request){Finish(false);return;}
            cancelled=true;cancelledAt=clock;phase=Phase.Returning;HideHalo();
        }
        private void HideHalo(){if(halo!=null)halo.enabled=glow.enabled=progress.enabled=false;}
        private void Finish(bool atIdle)
        {
            SetPaused(false);RestoreExpression();
            if(ownsTail&&pose.Ready){pose.Animator.SetBool(TailWag,false);pose.Animator.SetLayerWeight(tailLayer,tailWeight);}
            ownsTail=false;
            if(needs.ActiveNeed==PetNeedType.Affection)needs.ClearNeed(true);
            phase=Phase.Idle;HideHalo();handVisual?.SetVisible(false);selector.SetTarget(previousTarget);
            if(atIdle&&completed)rest.BeginFreeInterval("affection",attempt,requestOrigin);
        }
        private void RestoreExpression()
        {
            if(!expressionApplied)return;
            for(int i=0;i<reactionBones.Length;i++)
                if(reactionBones[i]!=null)reactionBones[i].localRotation=baseRotations[i];
            expressionApplied=false;
        }
        private static Transform[] ResolveBones(Transform[] joints,string[] bones)
        {
            var result=new Transform[bones.Length];
            for(int i=0;i<bones.Length;i++)
            {
                foreach(var joint in joints)if(joint.name==bones[i]){result[i]=joint;break;}
                if(result[i]==null)return null;
            }
            return result;
        }
        internal bool DrawPointer(bool valid,Vector2 screen,bool show)
        {
            if(handVisual==null)return false;
            handVisual.SetVisible(show&&UsesHand&&(!FollowsPointer||valid));
            if(!handVisual.Hand.enabled)return false;
            if(FollowsPointer)handVisual.Place(screen,1);else PlaceReactionHand();
            return true;
        }
        private void PlaceReactionHand()
        {
            Vector2 contact=(Vector2)view.ActivityCamera.WorldToScreenPoint(head.position)+reactionHandOffset*canvas.scaleFactor;
            float strokeTime=Mathf.Max(0,(cancelled?cancelledAt:clock)-.45f);
            float strokePhase=strokeTime*Mathf.PI*2/Mathf.Max(.6f,strokePeriodSeconds);
            float strokeWeight=Mathf.SmoothStep(0,1,Mathf.Clamp01(strokeTime/.35f))*expressionWeight;
            var stroke=Vector2.up*(Mathf.Sin(strokePhase)*strokeHeight);
            contact+=stroke*strokeWeight*canvas.scaleFactor;
            float approach=Mathf.SmoothStep(0,1,Mathf.Clamp01(clock/.45f));
            handVisual.Place(Vector2.Lerp(selectedAt,contact,approach),phase==Phase.Returning?expressionWeight:1);
        }
        private void OnDisable(){if(IsActive)Finish(false);}
        private void OnDestroy()
        {
            handVisual?.Dispose();
            if(selector!=null){selector.Entered-=OnEntered;selector.Exited-=OnExited;selector.Selected-=OnSelected;}
            foreach(var image in new[]{halo,glow,progress})if(image!=null)Destroy(image.gameObject);
            if(ringSprite!=null)Destroy(ringSprite);if(ringTexture!=null)Destroy(ringTexture);
        }
        private void Record(string name,float duration=0,string reason="",PointerSample? sample=null)
        {
            string originReason=string.IsNullOrWhiteSpace(requestOrigin)?reason:
                string.IsNullOrWhiteSpace(reason)?"origin="+requestOrigin:reason+";origin="+requestOrigin;
            log.Record(attempt,name,sample??selector.CaptureSample(),duration,originReason,"affection");
        }
    }
}
