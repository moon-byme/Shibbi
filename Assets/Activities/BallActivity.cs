using Petble.Communication;
using Petble.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Petble.Activities
{
    public enum BallActivityState { Idle, Request, Reacting, Paused, Cancelled, Unavailable }

    // Bola uses the shared request, dwell, pointer, reward and free-interval contracts.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(850)]
    public sealed class BallActivity : MonoBehaviour
    {
        private const string ActivityId = "play";
        [SerializeField] private BallInteractionTarget target;
        [SerializeField] private BallReactionController reaction;
        [SerializeField, Min(.2f)] private float dwellSeconds = 2;
        [SerializeField] private bool technicalKeyboardControls = true;
        private RestActivityController rest;
        private PetNeedsController needs;
        private ProgressionController progression;
        private RestInterfaceView view;
        private InteractionEventLog log;
        private DwellSelector selector;
        private DwellProgressView progress;
        private Renderer contactShadowRenderer;
        private string attempt, requestOrigin;
        private BallActivityState state = BallActivityState.Idle, beforePause;
        private bool completed, selectionSuspended;

        public bool IsActive => state == BallActivityState.Request || state == BallActivityState.Reacting || state == BallActivityState.Paused;
        public bool IsReady => isActiveAndEnabled && target != null && reaction != null && selector != null && progress != null;
        public BallActivityState State => state;

        internal void Configure(RestActivityController owner, PetNeedsController communication, ProgressionController rewards,
            RestInterfaceView presentation, InteractionEventLog eventLog, BallInteractionTarget ball, BallReactionController response)
        {
            rest = owner; needs = communication; progression = rewards; view = presentation; log = eventLog; target = ball; reaction = response;
            if (view == null || view.ActivityCanvas == null || view.ActivityCamera == null || view.Pointer == null || target == null || reaction == null)
            { state = BallActivityState.Unavailable; return; }
            var selectorObject = new GameObject("BallActivityInput");
            selectorObject.transform.SetParent(transform, false);
            selector = selectorObject.AddComponent<DwellSelector>();
            selector.Configure(view.Pointer, target, view.ActivityCamera, view.ActivityCanvas);
            selector.SetDwellSeconds(dwellSeconds);
            CreateProgressView();
            selector.Entered += OnEntered; selector.Exited += OnExited; selector.Selected += OnSelected;
            reaction.Completed += OnReactionCompleted; reaction.Configure(view.PoseAnimator); ResolveContactShadow(); target.SetVisible(true); state = BallActivityState.Idle;
        }

        internal bool TryRequest(bool fromMenu, string origin = null)
        {
            if (!IsReady || IsActive || !rest.CanRequestBall(fromMenu) || !selector.HasConfiguration || !needs.TryRequest(PetNeedType.Play)) return false;
            requestOrigin = fromMenu ? "child_initiated" : origin ?? "automatic";
            attempt = System.Guid.NewGuid().ToString("N"); completed = false; selectionSuspended = false; state = BallActivityState.Request;
            reaction.SetReadiness(true); target.SetVisible(true); selector.SetTarget(target); selector.SetDwellSeconds(dwellSeconds); selector.BeginSelection(); progress.SetPresented(true); Record("request_presented");
            return true;
        }

        private void Update()
        {
            if (technicalKeyboardControls && Application.isFocused && Keyboard.current != null)
            {
                if (Keyboard.current.escapeKey.wasPressedThisFrame) Cancel();
                else if (Keyboard.current.spaceKey.wasPressedThisFrame) SetPaused(state != BallActivityState.Paused);
            }
            if (state != BallActivityState.Request) return;
            if (needs.ActiveNeed != PetNeedType.Play) { Cancel(); return; }
            bool ready = needs.IsBodyIdle && needs.ThoughtBubble != null && needs.ThoughtBubble.IsVisible;
            if (!ready && !selectionSuspended) { selectionSuspended = true; selector.SuspendSelection("body_busy"); progress.SetPresented(false); }
            else if (ready && selectionSuspended) { selectionSuspended = false; selector.ResumeSelection(); progress.SetPresented(true); }
        }

        private void OnEntered(PointerSample sample) { if (state == BallActivityState.Request) Record("target_entered", sample: sample); }
        private void OnExited(PointerSample sample, float seconds, string reason) { if (state == BallActivityState.Request) Record("target_exited", seconds, reason, sample); }

        private void OnSelected(PointerSample sample, float seconds)
        {
            if (state != BallActivityState.Request || completed || !needs.IsBodyIdle) return;
            Record("selection_completed", seconds, sample: sample); needs.ClearNeed(); progress.ShowSuccess(); reaction.SetReadiness(false);
            if (!reaction.Play()) { Fail("reaction_unavailable"); return; }
            SetContactShadowVisible(false);
            state = BallActivityState.Reacting;
        }

        private void OnReactionCompleted()
        {
            if (state != BallActivityState.Reacting) return;
            if (!completed)
            {
                completed = true;
                if (progression.Complete(ActivityId, attempt)) { Record("activity_completed"); Record("reward_granted", reason: "recreational"); }
            }
            state = BallActivityState.Cancelled; SetContactShadowVisible(true); target.SetVisible(true); progress.SetPresented(false); rest.BeginFreeInterval(ActivityId, attempt, requestOrigin);
        }

        internal void SetPaused(bool value)
        {
            if (!IsActive || (value && state == BallActivityState.Paused)) return;
            if (value)
            {
                beforePause = state; state = BallActivityState.Paused; selector.StopSelection("paused"); needs.SetPaused(true); reaction.SetPaused(true); progress.SetPaused(true); Record("paused");
            }
            else
            {
                needs.SetPaused(false); reaction.SetPaused(false); progress.SetPaused(false); state = beforePause;
                if (state == BallActivityState.Request) { selectionSuspended = false; selector.BeginSelection(); progress.SetPresented(true); }
                Record("resumed");
            }
        }

        internal void Cancel()
        {
            if (!IsActive) return;
            if (state == BallActivityState.Paused) SetPaused(false);
            selector.StopSelection("cancelled"); if (state == BallActivityState.Reacting) reaction.Cancel(); reaction.SetReadiness(false); needs.ClearNeed(); SetContactShadowVisible(true); target.SetVisible(true); progress.SetPresented(false); Record("cancelled"); state = BallActivityState.Cancelled;
        }

        private void Fail(string reason) { Cancel(); state = BallActivityState.Unavailable; Record("unavailable", reason: reason); }

        private void CreateProgressView()
        {
            var root = new GameObject("BallDwellFeedback", typeof(RectTransform), typeof(CanvasGroup)); root.transform.SetParent(view.ActivityCanvas.transform, false);
            var group = root.GetComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false; group.alpha = 0;
            var ring = new GameObject("Ring", typeof(RectTransform), typeof(Image)).GetComponent<Image>(); ring.transform.SetParent(root.transform, false); ring.sprite = view.ActivityHalo; ring.raycastTarget = false;
            var fill = new GameObject("Progress", typeof(RectTransform), typeof(Image)).GetComponent<Image>(); fill.transform.SetParent(root.transform, false); fill.sprite = view.ActivityHalo; fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Radial360; fill.fillOrigin = (int)Image.Origin360.Top; fill.fillClockwise = true; fill.raycastTarget = false;
            ring.rectTransform.sizeDelta = fill.rectTransform.sizeDelta = new Vector2(120, 120);
            progress = root.AddComponent<DwellProgressView>(); progress.Configure(target, selector, view.ActivityCamera, view.ActivityCanvas, ring.rectTransform, fill, group);
            progress.SetColors(new Color(.16f, .60f, .67f, 1), new Color(1, .77f, .29f, 1));
        }

        private void Record(string name, float duration = 0, string reason = "", PointerSample? sample = null)
            => log?.Record(attempt ?? "", name, sample ?? selector.CaptureSample(), duration, reason, ActivityId, requestOrigin);

        private void ResolveContactShadow()
        {
            contactShadowRenderer = null;
            if (target == null) return;
            foreach (var renderer in target.GetComponentsInChildren<Renderer>(true))
                if (renderer.transform.name == "ContactShadow") { contactShadowRenderer = renderer; break; }
        }

        private void SetContactShadowVisible(bool value)
        {
            if (contactShadowRenderer != null) contactShadowRenderer.enabled = value;
        }

        private void OnDisable()
        {
            if (selector != null) { selector.Entered -= OnEntered; selector.Exited -= OnExited; selector.Selected -= OnSelected; }
            if (reaction != null) { reaction.Completed -= OnReactionCompleted; reaction.Cancel(); }
            SetContactShadowVisible(true);
            if (target != null) target.SetVisible(true);
        }
    }
}
