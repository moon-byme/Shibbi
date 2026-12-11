using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Petble.Interaction;
using Petble.Communication;
namespace Petble.Activities
{
    public enum RestActivityState { Preparing,AwaitingSelection,AwaitingAffection,EnteringRest,FreeInterval,Resting,Paused,Cancelled,Unavailable,Waking,NaturalWaking,Awake }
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
        private BallActivityController ball;
        private MusicActivityController music;
        private float remaining,settled,cooldown;
        private int cooldownStartedFrame;
        private string cooldownActivity,cooldownAttempt;
        private bool completed, offeredGivePawAfterRest;
        private bool sessionEnded;
        private int sessionVersion=-1;
        public RestActivityState State {get;private set;}
        public string AttemptId {get;private set;}
        public DwellSelector Selector=>selector;
        public InteractionEventLog EventLog=>eventLog;
        internal RestInteractionTarget InteractionTarget=>target;
        public float FreeSecondsRemaining=>cooldown;
        public void Configure(PetNeedsController n,DwellSelector s,RestInteractionTarget t,RestPoseController p,ProgressionController progress,RestInterfaceView ui,InteractionEventLog log)
        { needs=n;selector=s;target=t;pose=p;progression=progress;view=ui;eventLog=log; }
        private void OnEnable()
        {sessionEnded=false;if(sessionVersion!=InteractionSession.Version){sessionVersion=InteractionSession.Version;cooldown=0;offeredGivePawAfterRest=false;}State=RestActivityState.Preparing;remaining=requestDelay;if(selector!=null){selector.Entered+=OnEnter;selector.Exited+=OnExit;selector.Selected+=OnSelected;}}
        private void Start()
        {
            
            if(needs==null||selector==null||target==null||pose==null||progression==null||view==null||!view.HasSleepSignals||eventLog==null)
            {State=RestActivityState.Unavailable;if(target!=null)target.SetVisible(false);return;}
            needs.ClearNeed(true);target.SetVisible(false);remaining=requestDelay;State=RestActivityState.Preparing;
            givePaw=gameObject.AddComponent<GivePawActivity>();
            givePaw.Configure(this,needs,selector,target,pose,progression,view,eventLog);
            ball=FindAnyObjectByType<BallActivityController>(FindObjectsInactive.Include);
            if(ball!=null)
            {
                if(!ball.gameObject.activeSelf)ball.gameObject.SetActive(true);
                ball.Configure(needs,ball.Selector,null,ball.GetComponent<ShibiReactionController>(),ball.EventLog,pose.Animator,progression,view);
            }
            music=gameObject.AddComponent<MusicActivityController>();
            music.Configure(this,needs,selector,progression,view,eventLog);
            view.ConfigureHud(needs,RequestFromMenu);
        }
        private void OnDisable()
        {
            if(selector!=null){selector.StopSelection("disabled");selector.Entered-=OnEnter;selector.Exited-=OnExit;selector.Selected-=OnSelected;}
            if(needs!=null){needs.SetPaused(false);needs.ClearNeed(true);}
            if(target!=null)target.SetVisible(false);
            if(pose!=null){pose.SetPaused(false);pose.WakeForFutureActivity();}
            if(view!=null){view.SetPaused(false);view.StopSleepSignals();}
            music?.Cancel("disabled");ball?.Cancel();
        }
        private void Update()
        {
            var keyboard=Keyboard.current;
            if(givePaw!=null&&givePaw.IsActive)return;
            if(technicalKeyboardControls&&keyboard!=null&&Application.isFocused)
            {
                if(keyboard.spaceKey.wasPressedThisFrame){if(State==RestActivityState.Paused)Resume();else Pause();}
                if(keyboard.escapeKey.wasPressedThisFrame)
                {
                    if(State==RestActivityState.Awake||State==RestActivityState.Preparing||State==RestActivityState.Cancelled){EndSession();return;}
                    Cancel();
                }
                if(keyboard.rKey.wasPressedThisFrame)TryRequestRest();
                if(keyboard.gKey.wasPressedThisFrame&&givePaw!=null)givePaw.TryRequest();
            }
            if(State==RestActivityState.Paused||State==RestActivityState.Unavailable)return;
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            if(cooldown>0 && Time.frameCount!=cooldownStartedFrame)
            {
                cooldown=Mathf.Max(0,cooldown-dt);
                if(cooldown==0) LogFreeInterval("free_interval_finished");
            }
            if(State==RestActivityState.Cancelled)return;
            if(State==RestActivityState.Preparing)
            { remaining-=dt;if(remaining<=0)TryRequestRest(); }
            else if(State==RestActivityState.AwaitingSelection)
            {
                if(needs.ActiveNeed!=PetNeedType.Rest){Cancel();return;}
                if(!selector.IsSelecting&&needs.ThoughtBubble.Opacity>=.99f)selector.BeginSelection();
            }
            else if(State==RestActivityState.AwaitingAffection)
            {
                if(needs.ActiveNeed!=PetNeedType.Affection){Cancel();return;}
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
                        {view.PlayActivitySuccess();Log("activity_completed");Log("reward_granted",0,"recreational");}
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

            if(State==RestActivityState.Awake && !offeredGivePawAfterRest && cooldown<=0 &&
                givePaw!=null && givePaw.TryRequest())
                offeredGivePawAfterRest=true;
        }
        internal void BeginFreeInterval(string activity,string attempt)
        {
            cooldown=Mathf.Max(7,freeIntervalSeconds);
            cooldownStartedFrame=Time.frameCount;
            cooldownActivity=activity;
            cooldownAttempt=attempt;
            LogFreeInterval("activity_ended");
            LogFreeInterval("free_interval_started");
        }

        private void LogFreeInterval(string name)
        {
            eventLog.Record(cooldownAttempt,name,selector.CaptureSample(),activity:cooldownActivity);
        }

        internal bool CanRequestGivePaw(bool fromMenu) => (fromMenu||cooldown<=0)&&pose.IsIdle&&
            (State==RestActivityState.Preparing||State==RestActivityState.Awake||State==RestActivityState.Cancelled);
        internal bool CanRequestOptionalActivity()=>pose.Ready&&pose.IsIdle&&
            (State==RestActivityState.Preparing||State==RestActivityState.Awake||State==RestActivityState.Cancelled);

        private void RequestFromMenu(PetNeedType activity)
        {
            if(!pose.IsIdle||!selector.HasConfiguration||State==RestActivityState.Paused||givePaw!=null&&givePaw.IsActive)return;
            if(activity==PetNeedType.Play&&ball!=null)
            {
                if(State==RestActivityState.AwaitingSelection||State==RestActivityState.AwaitingAffection)Cancel();
                if(!ball.gameObject.activeSelf)ball.gameObject.SetActive(true);
                ball.TryRequest();return;
            }
            if(activity==PetNeedType.Music&&music!=null)
            {
                if(State==RestActivityState.AwaitingSelection||State==RestActivityState.AwaitingAffection)Cancel();
                music.TryRequest();return;
            }
            if(activity==PetNeedType.Rest)
            {
                if(givePaw.FollowsPointer)givePaw.Cancel();
                TryRequestRest(fromMenu:true);
            }
            else if(activity==PetNeedType.GivePaw&&givePaw.IsReady)
            {
                if(State==RestActivityState.AwaitingSelection)Cancel();
                givePaw.TryRequest(fromMenu:true);
            }
            else if(activity==PetNeedType.Affection)
            {
                if(State==RestActivityState.AwaitingSelection)Cancel();
                TryRequestAffection(fromMenu:true);
            }
        }
        public bool TryRequestRest()=>TryRequestRest(fromMenu:false);

        private bool TryRequestRest(bool fromMenu)
        {
            if((givePaw!=null&&givePaw.IsActive)||(!fromMenu&&cooldown>0)||(State!=RestActivityState.Preparing&&State!=RestActivityState.Resting&&State!=RestActivityState.Cancelled&&State!=RestActivityState.Awake))return false;
            if(!pose.Ready||(!pose.IsIdle&&!pose.IsResting)||!selector.HasConfiguration||State==RestActivityState.Resting)return false;
            if(!needs.TryRequest(PetNeedType.Rest))return false;
            AttemptId=Guid.NewGuid().ToString("N");completed=false;settled=0;
            target.SetVisible(true);State=RestActivityState.AwaitingSelection;Log("request_presented");return true;
        }
        private bool TryRequestAffection(bool fromMenu)
        {
            if((givePaw!=null&&givePaw.IsActive)||(!fromMenu&&cooldown>0)||
                (State!=RestActivityState.Preparing&&State!=RestActivityState.Cancelled&&State!=RestActivityState.Awake)||
                !pose.Ready||!pose.IsIdle||!selector.HasConfiguration||!needs.TryRequest(PetNeedType.Affection,view.AffectionPictogram))return false;
            AttemptId=Guid.NewGuid().ToString("N");completed=false;target.SetVisible(true);State=RestActivityState.AwaitingAffection;Log("affection_request_presented");return true;
        }
        private void OnEnter(PointerSample sample){if(State==RestActivityState.AwaitingSelection)Log("target_entered");}
        private void OnExit(PointerSample sample,float seconds,string reason)
        {if(givePaw==null||!givePaw.IsActive)Log("target_exited",seconds,reason);}
        private void OnSelected(PointerSample sample,float seconds)
        {
            if(State==RestActivityState.AwaitingAffection)
            {
                Log("affection_selected",seconds);needs.ClearNeed();target.SetVisible(false);completed=true;
                if(progression.Complete("affection",AttemptId)){view.PlayActivitySuccess();Log("activity_completed");Log("reward_granted",0,"recreational");}
                State=RestActivityState.Awake;return;
            }
            if(State!=RestActivityState.AwaitingSelection||completed)return;
            Log("selection_completed",seconds);needs.ClearNeed();target.SetVisible(false);
            if(!pose.TryRest()){Cancel();return;}
            settled=0;State=RestActivityState.EnteringRest;
        }
        public void Pause()
        {
            if(State==RestActivityState.Paused||State==RestActivityState.Unavailable||(State==RestActivityState.Cancelled&&cooldown<=0))return;
            beforePause=State;State=RestActivityState.Paused;
            selector.StopSelection("paused");needs.SetPaused(true);pose.SetPaused(true);view.SetPaused(true);Log("paused");
        }
        public void Resume()
        {
            if(State!=RestActivityState.Paused)return;
            needs.SetPaused(false);pose.SetPaused(false);view.SetPaused(false);State=beforePause;Log("resumed");
        }
        public void Cancel()
        {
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
        private void EndSession()
        {
            if(sessionEnded)return;
            sessionEnded=true;selector.StopSelection("session_ended");needs.ClearNeed(true);target.SetVisible(false);view.StopSleepSignals();view.ShowSessionEnded();State=RestActivityState.Cancelled;Log("session_ended");
        }
        // Future schedulers must wait for IsIdle; no body trigger is queued.
        public void WakeForFutureActivity()=>Cancel();
        private void Log(string name,float duration=0,string reason="")
        {eventLog?.Record(AttemptId??"",name,selector!=null?selector.CaptureSample():default,duration,reason,"rest");}
        [ContextMenu("Rest/Request or repeat")] private void RequestMenu(){if(Application.isPlaying)TryRequestRest();}
        [ContextMenu("Rest/Pause")] private void PauseMenu(){if(Application.isPlaying)Pause();}
        [ContextMenu("Rest/Resume")] private void ResumeMenu(){if(Application.isPlaying)Resume();}
        [ContextMenu("Rest/Cancel and wake")] private void CancelMenu(){if(Application.isPlaying)Cancel();}
    }
}
