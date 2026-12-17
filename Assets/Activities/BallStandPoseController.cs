using System;
using System.Collections.Generic;
using UnityEngine;

namespace Petble.Activities
{
    // Reversible additive pose layer used only while BallActivity owns the body.
    // The Animator remains in Idle; root position and scale are never changed.
    [DisallowMultipleComponent]
    public sealed class BallStandPoseController : MonoBehaviour
    {
        private enum Phase { Idle, Standing, StandingHold, Returning }
        private struct JointPose
        {
            public Transform Transform;
            public Quaternion BaseRotation;
            public Vector3 Offset;
        }

        [SerializeField, Min(.2f)] private float standSeconds = 1.35f;
        [SerializeField, Min(.2f)] private float returnSeconds = 1.1f;
        private readonly List<JointPose> joints = new List<JointPose>();
        private Animator animator;
        private Phase phase;
        private float clock;
        private Action completed;

        public bool IsStanding => phase == Phase.Standing || phase == Phase.StandingHold;
        public bool IsAnimating => phase == Phase.Standing || phase == Phase.Returning;

        internal void Configure(Animator value)
        {
            animator = value;
            joints.Clear();
            if (animator == null) return;
            AddJoint("pelvis_jnt.6", Vector3.zero);
            AddJoint("chest_jnt.37", Vector3.zero);
            AddJoint("L_hip_jnt.24", Vector3.zero);
            AddJoint("R_hip_jnt.14", Vector3.zero);
            AddJoint("L_knee_jnt.25", Vector3.zero);
            AddJoint("R_knee_jnt.15", Vector3.zero);
            AddJoint("L_ankle_jnt.26", Vector3.zero);
            AddJoint("R_ankle_jnt.16", Vector3.zero);
        }

        internal void BeginStanding(Action finished)
        {
            if (animator == null || joints.Count == 0) { finished?.Invoke(); return; }
            completed = finished;
            clock = 0;
            phase = Phase.Standing;
        }

        internal void BeginReturn(Action finished)
        {
            completed = finished;
            clock = 0;
            phase = Phase.Returning;
        }

        internal void SetPaused(bool value)
        {
            if (animator != null) animator.speed = value ? 0 : 1;
        }

        internal void Cancel()
        {
            phase = Phase.Idle;
            clock = 0;
            completed = null;
            Restore();
            if (animator != null) animator.speed = 1;
        }

        private void AddJoint(string name, Vector3 unused)
        {
            foreach (var candidate in animator.GetComponentsInChildren<Transform>(true))
                if (candidate.name == name)
                {
                    joints.Add(new JointPose { Transform = candidate, BaseRotation = candidate.localRotation });
                    return;
                }
        }

        private void Update()
        {
            if (phase == Phase.Idle || phase == Phase.StandingHold) return;
            clock += Mathf.Min(.1f, Time.unscaledDeltaTime);
            float duration = phase == Phase.Standing ? standSeconds : returnSeconds;
            float t = Mathf.Clamp01(clock / Mathf.Max(.01f, duration));
            ApplyPose(phase == Phase.Standing ? t : 1 - t);
            if (t < 1) return;
            if (phase == Phase.Standing)
            {
                phase = Phase.StandingHold;
                completed?.Invoke();
                completed = null;
            }
            else
            {
                phase = Phase.Idle;
                Restore();
                completed?.Invoke();
                completed = null;
            }
        }

        private void LateUpdate()
        {
            if (phase == Phase.StandingHold) ApplyPose(1);
        }

        private void ApplyPose(float t)
        {
            // Four readable authorial moments: seated, forward lean, hips up, standing.
            float lean = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .28f, t));
            float hipsUp = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.22f, .62f, t));
            float stand = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.58f, 1, t));
            foreach (var joint in joints)
            {
                if (joint.Transform == null) continue;
                Vector3 euler = Vector3.zero;
                if (joint.Transform.name == "pelvis_jnt.6") euler = new Vector3(-13 * lean + 7 * hipsUp, 0, 0);
                else if (joint.Transform.name == "chest_jnt.37") euler = new Vector3(10 * lean - 4 * stand, 0, 0);
                else if (joint.Transform.name == "L_hip_jnt.24" || joint.Transform.name == "R_hip_jnt.14") euler = new Vector3(10 * hipsUp - 18 * stand, 0, 0);
                else if (joint.Transform.name == "L_knee_jnt.25" || joint.Transform.name == "R_knee_jnt.15") euler = new Vector3(-22 * hipsUp + 5 * stand, 0, 0);
                else if (joint.Transform.name == "L_ankle_jnt.26" || joint.Transform.name == "R_ankle_jnt.16") euler = new Vector3(12 * hipsUp - 5 * stand, 0, 0);
                joint.Transform.localRotation = joint.BaseRotation * Quaternion.Euler(euler);
            }
        }

        private void Restore()
        {
            foreach (var joint in joints)
                if (joint.Transform != null) joint.Transform.localRotation = joint.BaseRotation;
        }

        private void OnDisable() => Cancel();
    }
}
