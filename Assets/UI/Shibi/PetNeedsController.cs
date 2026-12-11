using UnityEngine;

namespace Petble.Communication
{
    public enum PetNeedType { Play, Hunger, Thirst, Hygiene, Rest, Affection, GivePaw }
    public enum PetNeedsState { Idle, Requesting, Paused }

    [DisallowMultipleComponent]
    public sealed class PetNeedsController : MonoBehaviour
    {
        [SerializeField] private ThoughtBubbleController thoughtBubble;
        [SerializeField] private Animator animator;
        [SerializeField] private Sprite playPictogram;
        [SerializeField] private Sprite restPictogram;
        private Sprite givePawPictogram;
        private PetNeedType currentNeed;
        [SerializeField] private bool requestPlayOnEnable = true;
        [SerializeField, Min(0)] private float initialDelay = 1.5f;
        [SerializeField, Min(-1)] private float playRequestDuration = -1;
        [SerializeField] private bool reinforcePlayWithTail = true;

        private static readonly int IdleState = Animator.StringToHash("Base Layer.Idle");
        private static readonly int TailWag = Animator.StringToHash("TailWag");
        private RuntimeAnimatorController parameterController;
        private bool hasTailParameter, ownsTail, active, paused, startupPending;
        private float startupRemaining;

        public PetNeedType? ActiveNeed => active ? currentNeed : (PetNeedType?)null;
        public PetNeedsState State => paused ? PetNeedsState.Paused : active ? PetNeedsState.Requesting : PetNeedsState.Idle;
        public ThoughtBubbleController ThoughtBubble => thoughtBubble;
        public Sprite PlayPictogram => playPictogram;
        public Sprite RestPictogram => restPictogram;
        public bool IsBodyIdle => animator == null || (animator.isActiveAndEnabled && animator.isInitialized &&
            !animator.IsInTransition(0) && animator.GetCurrentAnimatorStateInfo(0).fullPathHash == IdleState);

        private void OnEnable()
        {
            if (givePawPictogram == null) givePawPictogram = Resources.Load<Sprite>("GivePaw/Pictogram");
            if (thoughtBubble != null) { thoughtBubble.Hidden -= OnBubbleHidden; thoughtBubble.Hidden += OnBubbleHidden; }
            CacheAnimatorParameters();
            startupPending = requestPlayOnEnable;
            startupRemaining = initialDelay;
        }
        private void OnDisable()
        {
            if (thoughtBubble != null) thoughtBubble.Hidden -= OnBubbleHidden;
            ClearNeed(true);
        }
        public void Configure(ThoughtBubbleController bubble, Animator dogAnimator, Sprite ball)
        {
            if (thoughtBubble != null) thoughtBubble.Hidden -= OnBubbleHidden;
            thoughtBubble = bubble; animator = dogAnimator; playPictogram = ball;
            if (isActiveAndEnabled && thoughtBubble != null) thoughtBubble.Hidden += OnBubbleHidden;
            CacheAnimatorParameters();
        }
        private void Update()
        {
            if (animator != null && animator.runtimeAnimatorController != parameterController) CacheAnimatorParameters();
            if (startupPending && !paused)
            {
                startupRemaining -= Time.unscaledDeltaTime;
                if (startupRemaining <= 0) { startupPending = false; TryRequestPlay(); }
            }
            // Only the owned tail overlay is touched, never body states or triggers.
            if (ownsTail && animator != null && hasTailParameter)
                animator.SetBool(TailWag, active && !paused && IsBodyIdle);
        }
        public bool TryRequest(PetNeedType need) => TryRequest(need, null);

        public bool TryRequestSilent(PetNeedType need, Sprite pictogramOverride = null)
        {
            if ((need != PetNeedType.Play && need != PetNeedType.Rest && need != PetNeedType.Affection && need != PetNeedType.GivePaw) ||
                !isActiveAndEnabled || paused || active) return false;
            startupPending = false;
            Sprite icon=need==PetNeedType.GivePaw?givePawPictogram:need==PetNeedType.Rest?restPictogram:(pictogramOverride??playPictogram);
            bool stableRest=need==PetNeedType.Rest&&animator!=null&&animator.isInitialized&&!animator.IsInTransition(0)&&
                (animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.RestBelly.Rest")||animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.RestSide.Rest"));
            if (icon == null || (!IsBodyIdle && !stableRest)) return false;
            thoughtBubble?.Hide(true);
            currentNeed=need; active=true;
            if ((need==PetNeedType.Play || need==PetNeedType.Affection) && reinforcePlayWithTail && animator != null && hasTailParameter && !animator.GetBool(TailWag))
            { ownsTail = true; animator.SetBool(TailWag, true); }
            return true;
        }

        public bool TryRequest(PetNeedType need, Sprite pictogramOverride)
        {
            // Other enum values are architecture only. No simultaneous needs or pending queue.
            if ((need != PetNeedType.Play && need != PetNeedType.Rest && need != PetNeedType.Affection && need != PetNeedType.GivePaw) || !isActiveAndEnabled || paused || active) return false;
            startupPending = false;
            Sprite icon=need==PetNeedType.GivePaw?givePawPictogram:need==PetNeedType.Rest?restPictogram:(pictogramOverride??playPictogram);
            bool stableRest=need==PetNeedType.Rest&&animator!=null&&animator.isInitialized&&!animator.IsInTransition(0)&&
                (animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.RestBelly.Rest")||animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.RestSide.Rest"));
            if (thoughtBubble == null || icon == null || (!IsBodyIdle&&!stableRest) ||
                !thoughtBubble.Show(icon, playRequestDuration)) return false;
            currentNeed=need; active = true;
            if ((need==PetNeedType.Play || need==PetNeedType.Affection) && reinforcePlayWithTail && animator != null && hasTailParameter && !animator.GetBool(TailWag))
            { ownsTail = true; animator.SetBool(TailWag, true); }
            return true;
        }
        public bool TryRequestPlay() => TryRequest(PetNeedType.Play);
        public void ClearNeed(bool immediately = false)
        {
            startupPending = false; active = false;
            ReleaseTail();
            if (thoughtBubble != null) thoughtBubble.Hide(immediately);
        }
        public void SetPaused(bool value)
        {
            paused = value;
            if (thoughtBubble != null) thoughtBubble.SetPaused(value);
            if (ownsTail && animator != null && hasTailParameter) animator.SetBool(TailWag, active && !paused && IsBodyIdle);
        }
        private void OnBubbleHidden() { active = false; ReleaseTail(); }
        private void ReleaseTail()
        {
            if (ownsTail && animator != null && hasTailParameter && animator.runtimeAnimatorController == parameterController)
                animator.SetBool(TailWag, false);
            ownsTail = false;
        }
        private void CacheAnimatorParameters()
        {
            var nextController = animator != null ? animator.runtimeAnimatorController : null;
            if (nextController != parameterController) ownsTail = false;
            parameterController = nextController;
            hasTailParameter = false;
            if (parameterController == null) { ownsTail = false; return; }
            foreach (var parameter in animator.parameters)
                if (parameter.nameHash == TailWag && parameter.type == AnimatorControllerParameterType.Bool) hasTailParameter = true;
        }
        [ContextMenu("Play/Request")]
        private void RequestFromInspector() { if (Application.isPlaying) TryRequestPlay(); }
        [ContextMenu("Play/Clear")]
        private void ClearFromInspector() { if (Application.isPlaying) ClearNeed(); }
        [ContextMenu("Play/Pause")]
        private void PauseFromInspector() { if (Application.isPlaying) SetPaused(true); }
        [ContextMenu("Play/Resume")]
        private void ResumeFromInspector() { if (Application.isPlaying) SetPaused(false); }
    }
}
