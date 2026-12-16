using System;
using UnityEngine;

namespace Petble.Activities
{
    // Short additive response; it never changes the Animator state or character root.
    [DisallowMultipleComponent]
    public sealed class BallReactionController : MonoBehaviour
    {
        private static readonly int TailWag = Animator.StringToHash("TailWag");
        private static readonly int LookAround = Animator.StringToHash("LookAround");

        [SerializeField] private Animator animator;
        [SerializeField, Min(.4f)] private float reactionSeconds = 1.35f;
        [SerializeField, Min(1f)] private float lookAroundInterval = 4.8f;
        private Transform chest, head, leftShoulder, leftElbow, rightShoulder, rightElbow;
        private Transform[] joints;
        private Quaternion[] previousRotations;
        private float clock, lookClock;
        private bool playing, paused, readinessEnabled, ownsTail, poseApplied;

        public bool IsBusy => playing;
        public bool Ready => animator != null && animator.isActiveAndEnabled && animator.isInitialized && animator.runtimeAnimatorController != null;
        public event Action Completed;

        public void Configure(Animator dog)
        {
            animator = dog;
            ResolveJoints();
        }

        public void SetReadiness(bool value)
        {
            readinessEnabled = value;
            if (!value) lookClock = 0;
        }

        public bool Play()
        {
            if (playing || !Ready || !IsBodyIdle()) return false;
            RestorePose();
            playing = true; paused = false; clock = 0; readinessEnabled = false;
            ownsTail = !animator.GetBool(TailWag);
            if (ownsTail) animator.SetBool(TailWag, true);
            return true;
        }

        public void SetPaused(bool value)
        {
            paused = value;
            if (paused) RestorePose();
        }

        public void Cancel()
        {
            RestorePose();
            if (ownsTail && Ready) animator.SetBool(TailWag, false);
            ownsTail = false; playing = false; paused = false; readinessEnabled = false; clock = 0;
        }

        private void Update()
        {
            if (!Ready) return;
            if (playing && !paused)
            {
                clock += Mathf.Min(.1f, Time.unscaledDeltaTime);
                if (clock >= reactionSeconds)
                {
                    playing = false; RestorePose();
                    if (ownsTail) animator.SetBool(TailWag, false);
                    ownsTail = false; Completed?.Invoke();
                }
                return;
            }
            if (!readinessEnabled || paused || !IsBodyIdle()) return;
            lookClock += Mathf.Min(.1f, Time.unscaledDeltaTime);
            if (lookClock >= lookAroundInterval)
            {
                lookClock = 0; animator.ResetTrigger(LookAround); animator.SetTrigger(LookAround);
            }
        }

        private void LateUpdate()
        {
            RestorePose();
            if (!playing || paused || joints == null || joints.Length == 0) return;
            float t = Mathf.Clamp01(clock / Mathf.Max(.01f, reactionSeconds));
            float envelope = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .22f)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.68f, 1, t)));
            Apply(chest, Quaternion.Euler(-3.5f * envelope, 0, 0));
            Apply(head, Quaternion.Euler(-2.5f * envelope, 0, 0));
            Apply(leftShoulder, Quaternion.Euler(0, 0, -2.2f * envelope));
            Apply(rightShoulder, Quaternion.Euler(0, 0, 2.2f * envelope));
            Apply(leftElbow, Quaternion.Euler(-2.4f * envelope, 0, 0));
            Apply(rightElbow, Quaternion.Euler(-2.4f * envelope, 0, 0));
        }

        private void Apply(Transform joint, Quaternion offset)
        {
            if (joint == null) return;
            for (int i = 0; i < joints.Length; i++) if (joints[i] == joint) previousRotations[i] = joint.localRotation;
            joint.localRotation *= offset; poseApplied = true;
        }

        private void RestorePose()
        {
            if (!poseApplied || joints == null) return;
            for (int i = 0; i < joints.Length; i++) if (joints[i] != null) joints[i].localRotation = previousRotations[i];
            poseApplied = false;
        }

        private bool IsBodyIdle() => Ready && !animator.IsInTransition(0) && animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle");

        private void ResolveJoints()
        {
            if (animator == null) return;
            foreach (var joint in animator.GetComponentsInChildren<Transform>(true))
            {
                switch (joint.name)
                {
                    case "chest_jnt.37": chest = joint; break;
                    case "head_jnt.40": head = joint; break;
                    case "L_shoulder_jnt.105": leftShoulder = joint; break;
                    case "L_elbow_jnt.106": leftElbow = joint; break;
                    case "R_shoulder_jnt.115": rightShoulder = joint; break;
                    case "R_elbow_jnt.116": rightElbow = joint; break;
                }
            }
            joints = new[] { chest, head, leftShoulder, leftElbow, rightShoulder, rightElbow };
            previousRotations = new Quaternion[joints.Length];
        }

        private void OnDisable() => Cancel();
    }
}
