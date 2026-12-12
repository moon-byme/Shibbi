using System;
using UnityEngine;
namespace Petble.Activities
{
    [CreateAssetMenu(menuName="Petble/Affection reaction pose")]
    public sealed class AffectionReactionPose : ScriptableObject
    {
        [Serializable] public sealed class BonePose
        {
            public string jointName;
            public Quaternion localRotation;
        }
        public AnimationClip responseClip;
        public string[] animatedJoints;
        public float blinkSourceSeconds;
        public float sourceSeconds=.6f;
        public BonePose[] headBones;
        public BonePose[] tailReference;
    }
}
