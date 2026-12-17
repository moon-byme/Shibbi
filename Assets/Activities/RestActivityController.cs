using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Petble.Interaction;
using Petble.Communication;
namespace Petble.Activities
{
    public enum RestActivityState { Preparing,AwaitingSelection,EnteringRest,FreeInterval,Resting,Paused,Cancelled,Unavailable,Waking,NaturalWaking,Awake }
    [DisallowMultipleComponent]
    public sealed class RestActivityController : MonoBehaviour
    {
        [SerializeField] private PetNeedsController needs;
        [SerializeField] private DwellSelector selector;
        [SerializeField] private RestInteractionTarget target;
        [SerializeField] private RestPoseController pose;
        [SerializeField] private ProgressionController progression;
        [SerializeField] private RestInterfaceView view;
        [SerializeField] private InteractionEventLog eventLog;
        [SerializeField,Min(7)] private float freeIntervalSeconds=7;
        [SerializeField,Min(0)] private float requestDelay=1.5f;
        [SerializeField] private bool technicalKeyboardControls=true;
        private RestActivityState beforePause;
        private GivePawActivity givePaw;
        private AffectionActivity affection;
        [SerializeField] private BallInteractionTarget ballTarget;
        private BallActivity ball;
        private bool automaticPending;
        private int nextAutomatic;
        private float remaining,settled,cooldown;
        private int cooldownStartedFrame;
        private string cooldownActivity,cooldownAttempt,requestOrigin,cooldownOrigin;
        private bool completed;
        private int sessionVersion=-1;
        public RestActivityState State {get;private set;}
        public string AttemptId {get;private set;}
        public DwellSelector Selector=>selector;
        public InteractionEventLog EventLog=>eventLog;
        public float FreeSecondsRemaining=>cooldown;
        public void Configure(PetNeedsController n,DwellSelector s,RestInteractionTarget t,RestPoseController p,ProgressionController progress,RestInterfaceView ui,InteractionEventLog log)
        { needs=n;selector=s;target=t;pose=p;progression=progress;view=ui;eventLog=log; }
        private void OnEnable()
        {if(affection!=null)affection.enabled=true;if(ball!=null)ball.enabled=true;if(sessionVersion!=InteractionSession.Version){sessionVersion=InteractionSession.Version;cooldown=0;automaticPending=false;nextAutomatic=0;}State=RestActivityState.Awake;remaining=0;if(selector!=null){selector.Entered+=OnEnter;selector.Exited+=OnExit;selector.Selected+=OnSelected;}}
        private void Start()
        {
            
            if(needs==null||selector==null||target==null||pose==null||progression==null||view==null||!view.HasSleepSignals||eventLog==null)
            {State=RestActivityState.Unavailable;if(target!=null)target.SetVisible(false);return;}
            needs.ClearNeed(true);target.SetVisible(false);remaining=0;State=RestActivityState.Awake;
            givePaw=gameObject.AddComponent<GivePawActivity>();
            givePaw.Configure(this,needs,selector,target,pose,progression,view,eventLog);
            affection=gameObject.AddComponent<AffectionActivity>();
            affection.Configure(this,needs,selector,target,pose,progression,view,eventLog);
            if(ballTarget==null) ballTarget=FindAnyObjectByType<BallInteractionTarget>();
            ball=gameObject.AddComponent<BallActivity>();
            ball.Configure(this,needs,progression,view,eventLog,target,selector,ballTarget);
            view.ConfigureHud(needs,RequestFromMenu,()=>CanRequestFromMenu);
        }
        private void OnDisable()
        {
            if(affection!=null)affection.enabled=false;
            if(ball!=null)ball.enabled=false;
            if(selector!=null){selector.StopSelection("disabled");selector.Entered-=OnEnter;selector.Exited-=OnExit;selector.Selected-=OnSelected;}
            if(needs!=null){needs.SetPaused(false);needs.ClearNeed(true);}
            if(target!=null)target.SetVisible(false);
            if(pose!=null){pose.SetPaused(false);pose.WakeForFutureActivity();}
            if(view!=null){view.SetPaused(false);view.StopSleepSignals();}
        }
        private void Update()
        {
            var keyboard=Keyboard.current;
            if((givePaw!=null&&givePaw.IsActive)||(affection!=null&&affection.IsActive)||(ball!=null&&ball.IsActive))return;
            if(technicalKeyboardControls&&keyboard!=null&&Application.isFocused)
            {
                if(keyboard.spaceKey.wasPressedThisFrame){if(State==RestActivityState.Paused)Resume();else Pause();}
                if(keyboard.escapeKey.wasPressedThisFrame)Cancel();
                if(keyboard.rKey.wasPressedThisFrame)TryRequestRest();
                if(keyboard.gKey.wasPressedThisFrame&&givePaw!=null)givePaw.TryRequest();
                if(keyboard.bKey.wasPressedThisFrame&&ball!=null)ball.TryRequest(false,"operator_keyboard");
            }
            if(State==RestActivityState.Paused||State==RestActivityState.Unavailable)return;
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            if(cooldown>0 && Time.frameCount!=cooldownStartedFrame)
            {
                cooldown=Mathf.Max(0,cooldown-dt);
                if(cooldown==0) LogFreeInterval("free_interval_finished");
            }
            if(State==RestActivityState.Cancelled&&!automaticPending)return;
            // Activities are now started only by an explicit menu/operator
            // request. The previous main-sequence auto scheduler is retired.
            if(State==RestActivityState.Preparing) State=RestActivityState.Awake;
            else if(State==RestActivityState.AwaitingSelection)
            {
                if(needs.ActiveNeed!=PetNeedType.Rest){Cancel();return;}
                if(!selector.IsSelecting&&needs.ThoughtBubble.Opacity>=.99f)selector.BeginSelection();
            }
            else if(State==RestActivityState.EnteringRest)
            {
                if(pose.IsResting)
                {
                    settled+=dt;
                    if(settled>=.25f&&!completed)
                    {
                        completed=true;
                        if(progression.Complete("rest",AttemptId))
                        {Log("activity_completed");Log("reward_granted",0,"recreational");}
                        view.BeginSleepSignals();State=RestActivityState.Resting;
                    }
                }
                else settled=0;
            }
            else if(State==RestActivityState.Waking&&pose.IsIdle)
            {
                State=RestActivityState.Cancelled;
                if(completed) BeginFreeInterval("rest",AttemptId);
            }
            else if(State==RestActivityState.NaturalWaking&&pose.IsIdle)
            {
                State=RestActivityState.Awake;
                Log("natural_wake_completed");
                BeginFreeInterval("rest",AttemptId);
            }
            if(State==RestActivityState.Resting&&view.SleepSignalsFinished)
            {pose.WakeNaturally();State=RestActivityState.NaturalWaking;Log("natural_wake_started");}

            if(automaticPending && cooldown<=0 && CanRequestFromMenu && State!=RestActivityState.AwaitingSelection)
            {
                bool requested=nextAutomatic==3 ? ball.TryRequest(false,"automatic") :
                    nextAutomatic==2 ? affection.TryRequest(false,"automatic") :
                    nextAutomatic==1 ? givePaw.TryRequest(false,"automatic") : TryRequestRest(false,"automatic");
                if(requested)automaticPending=false;
            }
        }
        internal void BeginFreeInterval(string activity,string attempt,string origin=null)
        {
            // The previous main-sequence scheduler also launched Ball after
            // Affection. Ball is now independently requestable from its HUD
            // icon and must remain available without being auto-started.
            automaticPending=false;
            nextAutomatic=0;
            cooldown=Mathf.Max(7,freeIntervalSeconds);
            cooldownStartedFrame=Time.frameCount;
            cooldownActivity=activity;
            cooldownAttempt=attempt;cooldownOrigin=origin??requestOrigin;
            LogFreeInterval("activity_ended");
            LogFreeInterval("free_interval_started");
        }

        private void LogFreeInterval(string name)
        {
            eventLog.Record(cooldownAttempt,name,selector.CaptureSample(),activity:cooldownActivity,requestOrigin:cooldownOrigin);
        }

        internal bool CanRequestGivePaw(bool fromMenu) => (fromMenu||cooldown<=0)&&pose.IsIdle&&(affection==null||!affection.IsActive)&&
            (State==RestActivityState.Preparing||State==RestActivityState.Awake||State==RestActivityState.Cancelled);

        internal bool CanRequestBall(bool fromMenu) => (fromMenu||cooldown<=0)&&pose.IsIdle&&
            (fromMenu||(needs==null||needs.IsBodyIdle))&&
            (givePaw==null||!givePaw.IsActive)&&(affection==null||!affection.IsActive)&&
            (ball==null||!ball.IsActive);

        private bool HasPendingInvitation => needs!=null &&
            (needs.ActiveNeed.HasValue || (needs.ThoughtBubble!=null &&
             (needs.ThoughtBubble.IsRequested || needs.ThoughtBubble.Opacity>.001f)));

        internal bool CanRequestFromMenu => isActiveAndEnabled&&pose!=null&&pose.IsIdle&&!HasPendingInvitation&&
            State!=RestActivityState.Paused&&State!=RestActivityState.Unavailable&&
            (givePaw==null||!givePaw.IsActive)&&(affection==null||!affection.IsActive)&&
            (ball==null||!ball.IsActive)&&
             (State==RestActivityState.Preparing||State==RestActivityState.Awake||State==RestActivityState.Cancelled||
             (ball!=null&&ball.IsReady));

        private void RequestFromMenu(PetNeedType activity)
        {
            if(!CanRequestFromMenu||!selector.HasConfiguration)return;
            if(activity==PetNeedType.Rest)TryRequestRest(fromMenu:true);
            else if(activity==PetNeedType.GivePaw&&givePaw.IsReady)givePaw.TryRequest(fromMenu:true);
            else if(activity==PetNeedType.Affection&&affection.IsReady)affection.TryRequest(true);
            else if(activity==PetNeedType.Play&&ball!=null&&ball.IsReady)ball.TryRequest(true);
        }
        public bool TryRequestRest()=>TryRequestRest(fromMenu:false,origin:"operator");

        private bool TryRequestRest(bool fromMenu,string origin=null)
        {
            if((affection!=null&&affection.IsActive)||(givePaw!=null&&givePaw.IsActive)||(!fromMenu&&cooldown>0)||(State!=RestActivityState.Preparing&&State!=RestActivityState.Resting&&State!=RestActivityState.Cancelled&&State!=RestActivityState.Awake))return false;
            if(!pose.Ready||(!pose.IsIdle&&!pose.IsResting)||!selector.HasConfiguration||State==RestActivityState.Resting)return false;
            if(!needs.TryRequest(PetNeedType.Rest))return false;
            requestOrigin=fromMenu?"child_initiated":origin??"automatic";
            AttemptId=Guid.NewGuid().ToString("N");completed=false;settled=0;
            target.SetVisible(true);State=RestActivityState.AwaitingSelection;Log("request_presented");return true;
        }
        private void OnEnter(PointerSample sample){if(State==RestActivityState.AwaitingSelection)Log("target_entered");}
        private void OnExit(PointerSample sample,float seconds,string reason)
        {if((givePaw==null||!givePaw.IsActive)&&(affection==null||!affection.IsActive))Log("target_exited",seconds,reason);}
        private void OnSelected(PointerSample sample,float seconds)
        {
            if(State!=RestActivityState.AwaitingSelection||completed)return;
            Log("selection_completed",seconds);needs.ClearNeed();target.SetVisible(false);
            if(!pose.TryRest()){Cancel();return;}
            settled=0;State=RestActivityState.EnteringRest;
        }
        public void Pause()
        {
            if(ball!=null&&ball.IsActive){ball.SetPaused(true);return;}
            if(affection!=null&&affection.IsActive){affection.SetPaused(true);return;}
            if(State==RestActivityState.Paused||State==RestActivityState.Unavailable)return;
            beforePause=State;State=RestActivityState.Paused;
            selector.StopSelection("paused");needs.SetPaused(true);pose.SetPaused(true);view.SetPaused(true);Log("paused");
        }
        public void Resume()
        {
            if(ball!=null&&ball.State==BallActivityState.Paused){ball.SetPaused(false);return;}
            if(affection!=null&&affection.IsActive){affection.SetPaused(false);return;}
            if(State!=RestActivityState.Paused)return;
            needs.SetPaused(false);pose.SetPaused(false);view.SetPaused(false);State=beforePause;Log("resumed");
        }
        public void Cancel()
        {
            if(ball!=null&&ball.IsActive){ball.Cancel();return;}
            if(affection!=null&&affection.IsActive){affection.Cancel();return;}
            if(State==RestActivityState.Unavailable)return;
            if(State==RestActivityState.Paused)Resume();
            selector.StopSelection("cancelled");needs.ClearNeed();target.SetVisible(false);view.StopSleepSignals();Log("cancelled");
            bool waitingForRestExit=State==RestActivityState.Resting||State==RestActivityState.NaturalWaking||State==RestActivityState.Waking;
            pose.WakeForFutureActivity();
            if(pose.IsIdle)
            {
                State=RestActivityState.Cancelled;
                if(completed&&waitingForRestExit) BeginFreeInterval("rest",AttemptId);
            }
            else State=RestActivityState.Waking;
        }
        // Future schedulers must wait for IsIdle; no body trigger is queued.
        public void WakeForFutureActivity()=>Cancel();
        private void Log(string name,float duration=0,string reason="")
        {eventLog?.Record(AttemptId??"",name,selector!=null?selector.CaptureSample():default,duration,reason,"rest",requestOrigin);}
        [ContextMenu("Rest/Request or repeat")] private void RequestMenu(){if(Application.isPlaying)TryRequestRest();}
        [ContextMenu("Rest/Pause")] private void PauseMenu(){if(Application.isPlaying)Pause();}
        [ContextMenu("Rest/Resume")] private void ResumeMenu(){if(Application.isPlaying)Resume();}
        [ContextMenu("Rest/Cancel and wake")] private void CancelMenu(){if(Application.isPlaying)Cancel();}
    }
}
