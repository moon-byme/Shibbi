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
        // Kept for serialized scene compatibility with the former residency timer.
        [SerializeField,Min(60)] private float sessionLimitSeconds=0;
        [SerializeField] private bool technicalKeyboardControls=true;
        private RestActivityState beforePause;
        private GivePawActivity givePaw;
        private AffectionActivity affection;
        private float remaining,settled,cooldown,automaticRequestElapsed;
        private int cooldownStartedFrame;
        private string cooldownActivity,cooldownAttempt;
        private bool completed, offeredGivePawAfterRest;
        private bool offeredAffectionAfterGivePaw;
        private bool silentRequest;
        private const float AutomaticRequestSeconds=60f;
        private const int MissedRequestsBeforeEnd=3;
        private bool sessionEnded,waitingForAutomaticRequest;
        private int missedRequests;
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
        {if(affection!=null)affection.enabled=true;sessionEnded=false;automaticRequestElapsed=0;waitingForAutomaticRequest=false;missedRequests=0;if(sessionVersion!=InteractionSession.Version){sessionVersion=InteractionSession.Version;cooldown=0;offeredGivePawAfterRest=false;offeredAffectionAfterGivePaw=false;}State=RestActivityState.Preparing;remaining=requestDelay;if(selector!=null){selector.Entered+=OnEnter;selector.Exited+=OnExit;selector.Selected+=OnSelected;}}
        private void Start()
        {
            
            if(needs==null||selector==null||target==null||pose==null||progression==null||view==null||!view.HasSleepSignals||eventLog==null)
            {State=RestActivityState.Unavailable;if(target!=null)target.SetVisible(false);return;}
            needs.ClearNeed(true);target.SetVisible(false);remaining=requestDelay;State=RestActivityState.Preparing;
            givePaw=gameObject.AddComponent<GivePawActivity>();
            givePaw.Configure(this,needs,selector,target,pose,progression,view,eventLog);
            affection=gameObject.AddComponent<AffectionActivity>();
            affection.Configure(this,needs,selector,target,pose,progression,view,eventLog);
            view.Affection=affection;
            view.ConfigureHud(needs,RequestFromMenu);
        }
        private void OnDisable()
        {
            if(selector!=null){selector.StopSelection("disabled");selector.Entered-=OnEnter;selector.Exited-=OnExit;selector.Selected-=OnSelected;}
            if(needs!=null){needs.SetPaused(false);needs.ClearNeed(true);}
            if(target!=null)target.SetVisible(false);
            if(affection!=null)affection.enabled=false;
            if(pose!=null){pose.SetPaused(false);pose.WakeForFutureActivity();}
            if(view!=null){view.SetPaused(false);view.StopSleepSignals();}
        }
        private void Update()
        {
            var keyboard=Keyboard.current;
            if(technicalKeyboardControls&&keyboard!=null&&Application.isFocused)
            {
                if(keyboard.spaceKey.wasPressedThisFrame){if(State==RestActivityState.Paused)Resume();else Pause();}
                if(keyboard.escapeKey.wasPressedThisFrame)
                {
                    if(affection!=null&&affection.IsActive){affection.Cancel();return;}
                    if(State==RestActivityState.Awake||State==RestActivityState.Preparing||State==RestActivityState.Cancelled){EndSession();return;}
                    Cancel();
                }
                // R always starts a fresh residency session. Requesting Rest is
                // still available through the HUD and the automatic flow.
                if(keyboard.rKey.wasPressedThisFrame)RestartSession();
                if(keyboard.gKey.wasPressedThisFrame&&givePaw!=null)givePaw.TryRequest();
            }
            if(State==RestActivityState.Paused||State==RestActivityState.Unavailable)return;
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            UpdateAutomaticRequestTimeout(dt);
            if(sessionEnded)return;
            if(givePaw!=null&&givePaw.IsActive)return;
            if(cooldown>0 && Time.frameCount!=cooldownStartedFrame)
            {
                cooldown=Mathf.Max(0,cooldown-dt);
                if(cooldown==0) LogFreeInterval("free_interval_finished");
            }
            if(State==RestActivityState.Cancelled)return;
            if(State==RestActivityState.Preparing)
            {
                remaining-=dt;
                if(remaining<=0&&TryRequestRest())
                {
                    BeginAutomaticRequest();
                    view.PlayFeedback(Trilha2FeedbackAudio.Cue.BubbleAppear);
                }
            }
            else if(State==RestActivityState.AwaitingSelection)
            {
                if(needs.ActiveNeed!=PetNeedType.Rest){Cancel();return;}
                if(!selector.IsSelecting&&(silentRequest||needs.ThoughtBubble.Opacity>=.99f))selector.BeginSelection();
            }
            else if(State==RestActivityState.AwaitingAffection)
            {
                if(needs.ActiveNeed!=PetNeedType.Affection){Cancel();return;}
                if(!selector.IsSelecting&&(silentRequest||needs.ThoughtBubble.Opacity>=.99f))selector.BeginSelection();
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

            if(State==RestActivityState.Awake && !offeredGivePawAfterRest && cooldown<=0 &&
                (affection==null||!affection.IsActive) && givePaw!=null && givePaw.TryRequest())
            {
                offeredGivePawAfterRest=true;
                BeginAutomaticRequest();
                view.PlayFeedback(Trilha2FeedbackAudio.Cue.BubbleAppear);
            }

            // Complete the automatic first-level sequence: after GivePaw's
            // cooldown, offer Affection with its pictogram/thought bubble when
            // it has not already been completed manually.
            if(State==RestActivityState.Awake &&
                !offeredAffectionAfterGivePaw && cooldown<=0 && affection!=null &&
                (givePaw==null||!givePaw.IsActive) &&
                progression.Model!=null && progression.Model.IsCompleted("give-paw") &&
                !progression.Model.IsCompleted("affection") &&
                affection.TryRequest(false,"automatic"))
            {
                offeredAffectionAfterGivePaw=true;
                BeginAutomaticRequest();
                view.PlayFeedback(Trilha2FeedbackAudio.Cue.BubbleAppear);
            }
        }

        private void BeginAutomaticRequest()
        {
            waitingForAutomaticRequest=true;
            automaticRequestElapsed=0;
        }

        private bool IsWaitingForAutomaticResponse()
        {
            if(State==RestActivityState.AwaitingSelection)return true;
            if(givePaw!=null&&givePaw.FollowsPointer)return true;
            if(affection!=null&&affection.FollowsPointer)return true;
            return false;
        }

        private void UpdateAutomaticRequestTimeout(float dt)
        {
            if(!waitingForAutomaticRequest)return;
            if(!IsWaitingForAutomaticResponse())
            {
                waitingForAutomaticRequest=false;
                automaticRequestElapsed=0;
                return;
            }
            automaticRequestElapsed+=dt;
            if(automaticRequestElapsed<AutomaticRequestSeconds)return;
            waitingForAutomaticRequest=false;
            automaticRequestElapsed=0;
            missedRequests++;
            view.PlayFeedback(Trilha2FeedbackAudio.Cue.RequestExpired);
            if(missedRequests<MissedRequestsBeforeEnd)view.ShowMissedRequest(missedRequests,MissedRequestsBeforeEnd);
            selector.StopSelection("request_timeout");
            givePaw?.Cancel();
            affection?.Cancel();
            needs.ClearNeed(true);
            target.SetVisible(false);
            selector.SetTarget(target);
            cooldown=Mathf.Max(7,freeIntervalSeconds);
            State=RestActivityState.Awake;
            Log("request_timeout",reason:"automatic_request_expired");
            if(missedRequests>=MissedRequestsBeforeEnd)EndSession();
        }
        internal void BeginFreeInterval(string activity,string attempt)
        {
            // Manual activities can begin while the controller is Preparing.
            // Once any activity returns to Idle, the scheduler must resume
            // from Awake so the next automatic request can be offered.
            State=RestActivityState.Awake;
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
        private void RequestFromMenu(PetNeedType activity)
        {
            // An automatic pictorial request has priority. Do not let a menu
            // click replace the pending need while its thought bubble is up.
            if(needs!=null&&needs.ActiveNeed.HasValue&&needs.ThoughtBubble!=null&&needs.ThoughtBubble.IsRequested)return;
            if(!pose.IsIdle||!selector.HasConfiguration||State==RestActivityState.Paused||
                givePaw!=null&&givePaw.IsActive||affection!=null&&affection.IsActive)return;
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
                affection?.TryRequest(true,"child_initiated");
            }
        }
        public bool TryRequestRest()=>TryRequestRest(fromMenu:false);

        private bool TryRequestRest(bool fromMenu)
        {
            if((givePaw!=null&&givePaw.IsActive)||(!fromMenu&&cooldown>0)||(State!=RestActivityState.Preparing&&State!=RestActivityState.Resting&&State!=RestActivityState.Cancelled&&State!=RestActivityState.Awake))return false;
            if(!pose.Ready||(!pose.IsIdle&&!pose.IsResting)||!selector.HasConfiguration||State==RestActivityState.Resting)return false;
            if(!(fromMenu?needs.TryRequestSilent(PetNeedType.Rest):needs.TryRequest(PetNeedType.Rest)))return false;
            AttemptId=Guid.NewGuid().ToString("N");completed=false;settled=0;silentRequest=fromMenu;
            target.SetVisible(true);State=RestActivityState.AwaitingSelection;Log("request_presented");
            if(fromMenu)selector.BeginSelection();
            return true;
        }
        private void OnEnter(PointerSample sample){if(State==RestActivityState.AwaitingSelection)Log("target_entered");}
        private void OnExit(PointerSample sample,float seconds,string reason)
        {if(givePaw==null||!givePaw.IsActive)Log("target_exited",seconds,reason);}
        private void OnSelected(PointerSample sample,float seconds)
        {
            if(State!=RestActivityState.AwaitingSelection||completed)return;
            Log("selection_completed",seconds);view.PlayTargetConfirmed();needs.ClearNeed();target.SetVisible(false);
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
            if(affection!=null&&affection.IsActive){affection.Cancel();return;}
            selector.StopSelection("cancelled");needs.ClearNeed();target.SetVisible(false);selector.SetTarget(target);view.StopSleepSignals();Log("cancelled");
            bool waitingForRestExit=State==RestActivityState.Resting||State==RestActivityState.NaturalWaking||State==RestActivityState.Waking;
            pose.WakeForFutureActivity();
            if(pose.IsIdle)
            {
                // Cancelling an activity must not end the session. Return to the
                // available state so the automatic scheduler can offer the next
                // activity after the normal short interval.
                State=RestActivityState.Awake;
                cooldown=Mathf.Max(cooldown,7f);
                cooldownStartedFrame=Time.frameCount;
                if(completed&&waitingForRestExit) BeginFreeInterval("rest",AttemptId);
            }
            else State=RestActivityState.Waking;
        }
        private void EndSession()
        {
            if(sessionEnded)return;
            sessionEnded=true;waitingForAutomaticRequest=false;selector.StopSelection("session_ended");needs.ClearNeed(true);target.SetVisible(false);givePaw?.Cancel();if(affection!=null)affection.Cancel();selector.SetTarget(target);view.StopSleepSignals();view.ShowSessionEnded(false);State=RestActivityState.Cancelled;Log("session_ended",reason:"missed_requests");
        }
        private void RestartSession()
        {
            givePaw?.Cancel();
            affection?.Cancel();
            selector.StopSelection("session_restart");
            selector.SetTarget(target);
            needs.ClearNeed(true);
            target.SetVisible(false);
            pose.WakeForFutureActivity();
            progression.ResetSession();
            sessionEnded=false;automaticRequestElapsed=0;waitingForAutomaticRequest=false;missedRequests=0;cooldown=0;remaining=requestDelay;completed=false;
            offeredGivePawAfterRest=false;offeredAffectionAfterGivePaw=false;State=RestActivityState.Preparing;
            Log("session_restart");
        }
        // Future schedulers must wait for IsIdle; no body trigger is queued.
        public void WakeForFutureActivity()=>Cancel();
        internal void BeginFreeInterval(string activity,string attempt,string origin)=>BeginFreeInterval(activity,attempt);
        private void Log(string name,float duration=0,string reason="")
        {eventLog?.Record(AttemptId??"",name,selector!=null?selector.CaptureSample():default,duration,reason,"rest");}
        [ContextMenu("Rest/Request or repeat")] private void RequestMenu(){if(Application.isPlaying)TryRequestRest();}
        [ContextMenu("Rest/Pause")] private void PauseMenu(){if(Application.isPlaying)Pause();}
        [ContextMenu("Rest/Resume")] private void ResumeMenu(){if(Application.isPlaying)Resume();}
        [ContextMenu("Rest/Cancel and wake")] private void CancelMenu(){if(Application.isPlaying)Cancel();}
    }
}
