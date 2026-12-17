using System;
using System.Collections;
using Petble.Communication;
using Petble.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Petble.Activities
{
    public enum BallActivityState
    {
        Idle, AwaitingGrab, Carrying, StandingUp, ReadyToThrow, Throwing,
        Reacting, ReturningToIdle, Finished, Paused, Unavailable
    }

    // The only runtime owner of the Ball flow. Preview presentation is composed into it.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(850)]
    public sealed class BallActivity : MonoBehaviour
    {
        private const string ActivityId = "play";
        [SerializeField] private BallInteractionTarget target;
        [SerializeField, Min(.2f)] private float dwellSeconds = 2;
        [SerializeField, Min(40)] private float minimumThrowDistancePixels = 130;
        [SerializeField, Min(20)] private float minimumThrowSpeedPixels = 160;
        [SerializeField, Min(.2f)] private float assistedThrowDwellSeconds = 1.1f;
        [SerializeField] private bool technicalKeyboardControls = true;

        private RestActivityController rest;
        private PetNeedsController needs;
        private ProgressionController progression;
        private RestInterfaceView view;
        private InteractionEventLog log;
        private RestInteractionTarget previousTarget;
        private DwellSelector selector;
        private BallPawPassPreview presentation;
        private BallReactionController reaction;
        private BallStandPoseController stand;
        private string attempt, requestOrigin;
        private BallActivityState state = BallActivityState.Idle, beforePause;
        private bool rewardGranted, trackingLossLogged;
        private Vector2 previousPointer;
        private bool hasPreviousPointer;
        private float assistedClock;
        private Coroutine reactionWatchdog;
        private Coroutine returnWatchdog;

        public bool IsActive => state == BallActivityState.AwaitingGrab || state == BallActivityState.Carrying ||
            state == BallActivityState.StandingUp || state == BallActivityState.ReadyToThrow ||
            state == BallActivityState.Throwing || state == BallActivityState.Reacting ||
            state == BallActivityState.ReturningToIdle || state == BallActivityState.Paused;
        public bool IsReady => isActiveAndEnabled && presentation != null && presentation.IsConfigured &&
            selector != null && selector.HasConfiguration;
        public BallActivityState State => state;

        internal void Configure(RestActivityController owner, PetNeedsController communication,
            ProgressionController rewards, RestInterfaceView presentationView, InteractionEventLog eventLog,
            RestInteractionTarget restTarget, DwellSelector sharedSelector, BallInteractionTarget ball)
        {
            rest = owner; needs = communication; progression = rewards; view = presentationView; log = eventLog;
            previousTarget = restTarget; target = ball;
            selector = sharedSelector;
            if (selector == null || target == null || view == null || view.Pointer == null || view.ActivityCamera == null)
            {
                state = BallActivityState.Unavailable;
                Debug.LogError($"BALL_ACTIVITY_UNAVAILABLE: selector={selector != null}, target={target != null}, view={view != null}, pointer={view != null && view.Pointer != null}, camera={view != null && view.ActivityCamera != null}");
                return;
            }
            presentation = gameObject.AddComponent<BallPawPassPreview>();
            presentation.Configure(target, view);
            reaction = gameObject.AddComponent<BallReactionController>();
            reaction.Configure(view.PoseAnimator);
            reaction.Completed += OnReactionCompleted;
            stand = gameObject.AddComponent<BallStandPoseController>();
            stand.Configure(view.PoseAnimator);
            selector.Entered += OnEntered;
            selector.Exited += OnExited;
            selector.Selected += OnSelected;
            target.SetVisible(true);
            state = presentation.IsConfigured ? BallActivityState.Idle : BallActivityState.Unavailable;
        }

        internal bool TryRequest(bool fromMenu, string origin = null)
        {
            if (!IsReady || IsActive || !rest.CanRequestBall(fromMenu) ||
                !needs.TryRequest(PetNeedType.Play)) return false;
            requestOrigin = fromMenu ? "child_initiated" : origin ?? "automatic";
            attempt = Guid.NewGuid().ToString("N");
            rewardGranted = false;
            trackingLossLogged = false;
            hasPreviousPointer = false;
            assistedClock = 0;
            state = BallActivityState.AwaitingGrab;
            reaction.SetReadiness(true);
            presentation.BeginRequest();
            selector.SetTarget(target);
            selector.SetDwellSeconds(dwellSeconds);
            selector.BeginSelection();
            Record("request_presented");
            return true;
        }

        public bool RequestForValidation()
        {
            if (!Application.isPlaying) return false;
            return TryRequest(true, "operator_validation");
        }

        private void Update()
        {
            if (technicalKeyboardControls && Application.isFocused && Keyboard.current != null)
            {
                if (Keyboard.current.escapeKey.wasPressedThisFrame) Cancel();
                else if (Keyboard.current.spaceKey.wasPressedThisFrame) SetPaused(state != BallActivityState.Paused);
                else if (Keyboard.current.cKey.wasPressedThisFrame && state == BallActivityState.AwaitingGrab) CaptureForValidation();
                // Operator-only fallback for deterministic authoring tests; children do not need it.
                else if (Keyboard.current.tKey.wasPressedThisFrame && state == BallActivityState.ReadyToThrow) StartThrow("operator_keyboard");
            }
            if (state == BallActivityState.AwaitingGrab)
            {
                if (needs.ActiveNeed != PetNeedType.Play) { Cancel(); return; }
                presentation.SetDwellProgress(selector.Progress);
            }
            else if (state == BallActivityState.Carrying)
            {
                state = BallActivityState.StandingUp;
                reaction.SetReadiness(false);
                stand.BeginStanding(() => state = BallActivityState.ReadyToThrow);
                Record("standing_started");
            }
            else if (state == BallActivityState.ReadyToThrow) UpdateThrowIntent();
        }

        private void UpdateThrowIntent()
        {
            if (!presentation.ReadPointer(out var current))
            {
                hasPreviousPointer = false;
                if (!trackingLossLogged) { trackingLossLogged = true; Record("tracking_lost", reason: "throw_input_invalid"); }
                return;
            }
            trackingLossLogged = false;
            float dt = Mathf.Max(.001f, Time.unscaledDeltaTime);
            Vector2 dog = view.ActivityCamera.WorldToScreenPoint(view.PoseAnimator.transform.position + Vector3.up * 1.1f);
            Vector2 currentPixels = current;
            Vector2 previousPixels = previousPointer;
            bool nearDog = Vector2.Distance(currentPixels, dog) <= 120;
            assistedClock = nearDog ? assistedClock + dt : 0;
            if (!hasPreviousPointer)
            {
                previousPointer = currentPixels;
                hasPreviousPointer = true;
                return;
            }
            Vector2 delta = currentPixels - previousPixels;
            float speed = delta.magnitude / dt;
            Vector2 towardDog = dog - previousPixels;
            bool directed = delta.sqrMagnitude > 1 && towardDog.sqrMagnitude > 1 &&
                Vector2.Dot(delta.normalized, towardDog.normalized) >= .35f;
            previousPointer = currentPixels;
            if ((directed && delta.magnitude >= minimumThrowDistancePixels && speed >= minimumThrowSpeedPixels) ||
                assistedClock >= assistedThrowDwellSeconds)
                StartThrow(directed ? "directed_displacement" : "assisted_dwell");
        }

        private void StartThrow(string reason)
        {
            if (state != BallActivityState.ReadyToThrow) return;
            state = BallActivityState.Throwing;
            Record("throw_started", reason: reason);
            // Stop just in front of Shibi so the response remains visible in
            // the approved camera framing instead of ending inside the mesh.
            Vector3 destination = view.PoseAnimator.transform.position + Vector3.up * 1.1f -
                view.ActivityCamera.transform.forward * 3f;
            presentation.BeginThrow(destination, OnThrowFinished);
        }

        private void OnEntered(PointerSample sample)
        {
            if (state == BallActivityState.AwaitingGrab) Record("target_entered", sample: sample);
        }

        private void OnExited(PointerSample sample, float seconds, string reason)
        {
            if (state == BallActivityState.AwaitingGrab) Record("target_exited", seconds, reason, sample);
        }

        private void OnSelected(PointerSample sample, float seconds)
        {
            if (state != BallActivityState.AwaitingGrab) return;
            CompleteCapture(sample, seconds, "ball_captured");
        }

        public void CaptureForValidation()
        {
            if (state != BallActivityState.AwaitingGrab) return;
            presentation.CaptureForValidation();
            CompleteCapture(selector.CaptureSample(), 0, "operator_validation");
        }

        public void ThrowForValidation()
        {
            if (state == BallActivityState.Carrying || state == BallActivityState.StandingUp)
            {
                // The operator path intentionally skips the authoring stand-in
                // animation so its completion callback cannot overwrite the
                // Throwing state before the visual throw finishes.
                stand.Cancel();
                state = BallActivityState.ReadyToThrow;
            }
            if (state == BallActivityState.ReadyToThrow) StartThrow("operator_validation");
        }

        public void RunFullSequenceForValidation()
        {
            if (Application.isPlaying) StartCoroutine(ValidationSequence());
        }

        private IEnumerator ValidationSequence()
        {
            Cancel();
            rest.Cancel();
            needs.ClearNeed(true);
            yield return new WaitForSecondsRealtime(.35f);
            if (!TryRequest(true, "operator_validation")) yield break;
            yield return new WaitForSecondsRealtime(.9f);
            CaptureForValidation();
            yield return new WaitForSecondsRealtime(.25f);
            ThrowForValidation();
        }

        private void CompleteCapture(PointerSample sample, float seconds, string reason)
        {
            Record("selection_completed", seconds, reason: reason, sample: sample);
            selector.StopSelection(reason);
            needs.ClearNeed();
            presentation.Capture();
            state = BallActivityState.Carrying;
        }

        private void OnThrowFinished()
        {
            if (state != BallActivityState.Throwing) return;
            Record("throw_completed");
            if (!rewardGranted)
            {
                rewardGranted = progression.Complete(ActivityId, attempt);
                if (rewardGranted) { Record("activity_completed"); Record("reward_granted", reason: "recreational"); }
            }
            state = BallActivityState.Reacting;
            if (!reaction.Play()) BeginReturnToIdle("reaction_unavailable");
            else
            {
                if (reactionWatchdog != null) StopCoroutine(reactionWatchdog);
                reactionWatchdog = StartCoroutine(EnsureReactionCompletes());
            }
        }

        private void OnReactionCompleted()
        {
            if (state == BallActivityState.Reacting) BeginReturnToIdle("reaction_completed");
        }

        private void BeginReturnToIdle(string reason)
        {
            if (state == BallActivityState.ReturningToIdle) return;
            if (reactionWatchdog != null) { StopCoroutine(reactionWatchdog); reactionWatchdog = null; }
            reaction.Cancel();
            state = BallActivityState.ReturningToIdle;
            Record("return_to_idle_started", reason: reason);
            stand.BeginReturn(FinishActivity);
            if (returnWatchdog != null) StopCoroutine(returnWatchdog);
            returnWatchdog = StartCoroutine(EnsureReturnCompletes());
        }

        private IEnumerator EnsureReactionCompletes()
        {
            yield return new WaitForSecondsRealtime(2.5f);
            reactionWatchdog = null;
            if (state == BallActivityState.Reacting) BeginReturnToIdle("reaction_timeout");
        }

        private IEnumerator EnsureReturnCompletes()
        {
            yield return new WaitForSecondsRealtime(1.6f);
            returnWatchdog = null;
            if (state == BallActivityState.ReturningToIdle) FinishActivity();
        }

        private void FinishActivity()
        {
            if (state != BallActivityState.ReturningToIdle) return;
            if (reactionWatchdog != null) { StopCoroutine(reactionWatchdog); reactionWatchdog = null; }
            if (returnWatchdog != null) { StopCoroutine(returnWatchdog); returnWatchdog = null; }
            selector.SetTarget(previousTarget);
            presentation.ResetActivity();
            needs.ClearNeed();
            state = BallActivityState.Finished;
            Record("activity_ended");
            rest.BeginFreeInterval(ActivityId, attempt, requestOrigin);
            state = BallActivityState.Idle;
        }

        internal void SetPaused(bool value)
        {
            if (!IsActive || (value && state == BallActivityState.Paused)) return;
            if (value)
            {
                beforePause = state;
                state = BallActivityState.Paused;
                selector.StopSelection("paused");
                needs.SetPaused(true);
                presentation.SetPaused(true);
                stand.SetPaused(true);
                reaction.SetPaused(true);
                Record("paused");
            }
            else
            {
                needs.SetPaused(false); presentation.SetPaused(false); stand.SetPaused(false); reaction.SetPaused(false);
                state = beforePause;
                if (state == BallActivityState.AwaitingGrab) selector.BeginSelection();
                Record("resumed");
            }
        }

        internal void Cancel()
        {
            if (!IsActive) return;
            if (reactionWatchdog != null) { StopCoroutine(reactionWatchdog); reactionWatchdog = null; }
            if (returnWatchdog != null) { StopCoroutine(returnWatchdog); returnWatchdog = null; }
            if (state == BallActivityState.Paused) SetPaused(false);
            selector.StopSelection("cancelled");
            reaction.Cancel();
            stand.Cancel();
            presentation.ResetActivity();
            needs.ClearNeed();
            selector.SetTarget(previousTarget);
            Record("cancelled");
            state = BallActivityState.Idle;
        }

        private void Record(string name, float duration = 0, string reason = "", PointerSample? sample = null)
            => log?.Record(attempt ?? "", name, sample ?? selector.CaptureSample(), duration, reason, ActivityId, requestOrigin);

        private void OnDisable()
        {
            if (selector != null) { selector.Entered -= OnEntered; selector.Exited -= OnExited; selector.Selected -= OnSelected; }
            if (reaction != null) { reaction.Completed -= OnReactionCompleted; reaction.Cancel(); }
            stand?.Cancel();
            presentation?.ResetActivity();
            state = BallActivityState.Idle;
        }
    }
}
