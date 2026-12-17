using UnityEditor;
using UnityEngine;
using Petble.Activities;

namespace Petble.EditorTools
{
    public static class ShibbiBallValidationMenu
    {
        [MenuItem("Shibbi/Validate Ball in Play Mode")]
        public static void ValidateBallInPlayMode()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("BALL_VALIDATION_REQUIRES_PLAY_MODE: enter Play Mode before checking the live activity.");
                return;
            }
            var activity = Object.FindAnyObjectByType<BallActivity>();
            if (activity == null)
            {
                Debug.LogError("BALL_VALIDATION_UNAVAILABLE: BallActivity was not instantiated by RestActivityController.");
                return;
            }
            Debug.Log($"BALL_VALIDATION_SNAPSHOT: state={activity.State}; ready={activity.IsReady}; active={activity.IsActive}. Complete the visual checklist in Docs/BallActivity.md before changing the catalog status.");
        }
    }
}
