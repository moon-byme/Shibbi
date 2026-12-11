using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Petble.Communication;
using Petble.Activities;
namespace Petble.Interaction
{
    public enum BallActivityState { Preparing, AwaitingSelection, Reacting, Completed, Paused, Cancelled, Unavailable }
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public sealed class BallActivityController : MonoBehaviour
    {
        [SerializeField] private PetNeedsController needs;
        [SerializeField] private DwellSelector selector;
        [SerializeField] private DwellProgressView progressView;
        [SerializeField] private ShibiReactionController reaction;
        [SerializeField] private InteractionEventLog eventLog;
        [SerializeField] private Animator animator;
        [SerializeField] private ProgressionController progression;
        [SerializeField] private RestInterfaceView view;
        [SerializeField,Min(0)] private float requestDelay=1.5f;
        [SerializeField] private bool enableTechnicalShortcuts=true;
        [SerializeField] private bool autoRequestOnStart=false;
        private BallActivityState state=BallActivityState.Cancelled,resumeState;
        private string attemptId;
        private float delayRemaining,savedAnimatorSpeed=1;
        private bool waitingForIdle,selectionSuspended,speedOwned;
        public BallActivityState State => state;
        public string AttemptId => attemptId;
        public DwellSelector Selector => selector;
        public InteractionEventLog EventLog => eventLog;
        internal bool TryRequest()
        {
            if(!isActiveAndEnabled)return false;
            if(state!=BallActivityState.Cancelled)Cancel("menu_replaced");
            Restart();return state==BallActivityState.Preparing;
        }
        public void Configure(PetNeedsController communication,DwellSelector dwell,DwellProgressView indicator,ShibiReactionController response,InteractionEventLog log,Animator dog)
        {needs=communication;selector=dwell;progressView=indicator;reaction=response;eventLog=log;animator=dog;}
        public void Configure(PetNeedsController communication,DwellSelector dwell,DwellProgressView indicator,ShibiReactionController response,InteractionEventLog log,Animator dog,ProgressionController rewards,RestInterfaceView ui)
        {Configure(communication,dwell,indicator,response,log,dog);progression=rewards;view=ui;}
        private void OnEnable()
        {
            if(selector!=null){selector.Entered+=OnEnter;selector.Exited+=OnExit;selector.Selected+=OnSelected;}
            if(reaction!=null){reaction.Completed+=OnReactionCompleted;reaction.Failed+=OnReactionFailed;}
        }
        private BallInteractionTarget ballTarget;
        private void Start()
        {
            ballTarget=selector?.CurrentTarget as BallInteractionTarget;
            if(ballTarget==null)ballTarget=FindAnyObjectByType<BallInteractionTarget>(FindObjectsInactive.Include);
            if(ballTarget!=null)selector.SetTarget(ballTarget);
            if(autoRequestOnStart)Restart();
        }
        private void OnDisable()
        {
            Cancel();
            if(selector!=null){selector.Entered-=OnEnter;selector.Exited-=OnExit;selector.Selected-=OnSelected;}
            if(reaction!=null){reaction.Completed-=OnReactionCompleted;reaction.Failed-=OnReactionFailed;}
        }
        private PointerSample Sample=>selector!=null?selector.CaptureSample():new PointerSample(Vector2.zero,Time.realtimeSinceStartupAsDouble,false,PointerDataKind.MouseSimulation,"mouse-debug");
        private void Record(string name,float duration=0,string reason="")=>eventLog?.Record(attemptId,name,Sample,duration,reason);
        private void Update()
        {
            if(enableTechnicalShortcuts && Application.isFocused && Keyboard.current!=null)
            {
                if(Keyboard.current.escapeKey.wasPressedThisFrame)Cancel();
                else if(Keyboard.current.rKey.wasPressedThisFrame)Restart();
                else if(Keyboard.current.spaceKey.wasPressedThisFrame){if(state==BallActivityState.Paused)Resume();else Pause();}
            }
            if(state==BallActivityState.Preparing)
            {
                if(!Configured()){Fail("missing_reference");return;}
                if(waitingForIdle)
                {if(!needs.IsBodyIdle)return;waitingForIdle=false;}
                delayRemaining-=Time.unscaledDeltaTime;
                if(delayRemaining>0)return;
                if(needs.ActiveNeed==null && !needs.TryRequestPlay())return;
                if(!needs.ThoughtBubble.IsVisible || needs.ThoughtBubble.Opacity<.999f)return;
                state=BallActivityState.AwaitingSelection;selector.BeginSelection();progressView.SetPresented(true);Record("request_presented");
            }
            else if(state==BallActivityState.AwaitingSelection)
            {
                if(!Configured() || needs.ActiveNeed!=PetNeedType.Play){Cancel("request_or_target_unavailable");return;}
                bool ready=needs.IsBodyIdle && needs.ThoughtBubble.IsVisible;
                if(!ready && !selectionSuspended)
                {selectionSuspended=true;selector.StopSelection("body_busy");progressView.SetPresented(false);}
                else if(ready && selectionSuspended)
                {selectionSuspended=false;selector.BeginSelection();progressView.SetPresented(true);}
            }
        }
        private bool Configured()=>needs!=null && needs.ThoughtBubble!=null && selector!=null && selector.isActiveAndEnabled && selector.HasConfiguration &&
            progressView!=null && reaction!=null && animator!=null && animator.runtimeAnimatorController!=null && eventLog!=null;
        public void Restart()
        {
            if(!isActiveAndEnabled)return;
            if(ballTarget==null)ballTarget=FindAnyObjectByType<BallInteractionTarget>(FindObjectsInactive.Include);
            if(!string.IsNullOrEmpty(attemptId) && state!=BallActivityState.Completed && state!=BallActivityState.Cancelled)Cancel("restart");
            RestoreSpeed();needs?.SetPaused(false);needs?.ClearNeed(true);reaction?.Cancel();selector?.StopSelection("restart");
            progressView?.SetPaused(false);progressView?.SetPresented(false);
            ballTarget?.SetVisible(true);
            attemptId=Guid.NewGuid().ToString("N");delayRemaining=requestDelay;waitingForIdle=true;selectionSuspended=false;
            state=BallActivityState.Preparing;Record("attempt_started");
            if(!Configured())Fail("missing_reference");
        }
        public void Pause()
        {
            if(state!=BallActivityState.Preparing && state!=BallActivityState.AwaitingSelection && state!=BallActivityState.Reacting)return;
            resumeState=state;state=BallActivityState.Paused;selector?.StopSelection("paused");
            needs?.SetPaused(true);progressView?.SetPaused(true);reaction?.SetPaused(true);
            if(animator!=null){savedAnimatorSpeed=animator.speed;animator.speed=0;speedOwned=true;}
            Record("paused");
        }
        public void Resume()
        {
            if(state!=BallActivityState.Paused)return;
            RestoreSpeed();needs?.SetPaused(false);progressView?.SetPaused(false);reaction?.SetPaused(false);state=resumeState;
            if(state==BallActivityState.AwaitingSelection){selectionSuspended=false;selector.BeginSelection();progressView.SetPresented(true);}
            Record("resumed");
        }
        public void Cancel()=>Cancel("cancelled_by_supervisor");
        private void Cancel(string reason)
        {
            if(string.IsNullOrEmpty(attemptId))return;
            bool terminal=state==BallActivityState.Cancelled || state==BallActivityState.Completed || state==BallActivityState.Unavailable;
            selector?.StopSelection(reason);RestoreSpeed();reaction?.Cancel();needs?.SetPaused(false);needs?.ClearNeed();if(ballTarget!=null)ballTarget.SetVisible(false);
            progressView?.SetPaused(false);progressView?.SetPresented(false);
            state=BallActivityState.Cancelled;if(!terminal)Record("cancelled",0,reason);
        }
        private void RestoreSpeed(){if(speedOwned && animator!=null)animator.speed=savedAnimatorSpeed;speedOwned=false;}
        private void OnEnter(PointerSample sample)=>eventLog?.Record(attemptId,"target_entered",sample);
        private void OnExit(PointerSample sample,float seconds,string reason)=>eventLog?.Record(attemptId,"target_exited",sample,seconds,reason);
        private void OnSelected(PointerSample sample,float seconds)
        {
            if(state!=BallActivityState.AwaitingSelection)return;
            state=BallActivityState.Reacting;eventLog.Record(attemptId,"selection_completed",sample,seconds);
            needs.ClearNeed();progressView.ShowSuccess();Record("reaction_requested");
            if(!reaction.Request())Fail("reaction_unavailable");
        }
        private void OnReactionCompleted()
        {
            if(state!=BallActivityState.Reacting)return;
            state=BallActivityState.Completed;Record("reaction_completed");
            if(progression!=null&&progression.Complete("play",attemptId))
            {
                view?.PlayActivitySuccess();
                Record("activity_completed");Record("reward_granted",0,"recreational");
            }
        }
        private void OnReactionFailed(string reason)=>Fail(reason);
        private void Fail(string reason){Cancel(reason);state=BallActivityState.Unavailable;Record("unavailable",0,reason);}
        [ContextMenu("Technical tests/Restart attempt")]private void TestRestart(){if(Application.isPlaying)Restart();}
        [ContextMenu("Technical tests/Pause")]private void TestPause(){if(Application.isPlaying)Pause();}
        [ContextMenu("Technical tests/Resume")]private void TestResume(){if(Application.isPlaying)Resume();}
        [ContextMenu("Technical tests/Cancel")]private void TestCancel(){if(Application.isPlaying)Cancel();}
    }
}
