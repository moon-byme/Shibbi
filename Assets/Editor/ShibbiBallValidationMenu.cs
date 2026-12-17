using UnityEditor;
using UnityEngine;
using Petble.Activities;
using Petble.Communication;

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
            Object.FindAnyObjectByType<RestActivityController>()?.Cancel();
            Object.FindAnyObjectByType<PetNeedsController>()?.ClearNeed(true);
            Debug.Log($"BALL_VALIDATION_SNAPSHOT: state={activity.State}; ready={activity.IsReady}; active={activity.IsActive}. Complete the visual checklist in Docs/BallActivity.md before changing the catalog status.");
            if (!activity.IsActive)
            {
                bool requested = activity.RequestForValidation();
                Debug.Log($"BALL_REQUEST_RESULT: accepted={requested}; state={activity.State}; active={activity.IsActive}");
            }
        }

        [MenuItem("Shibbi/Request Ball in Play Mode")]
        public static void RequestBallInPlayMode()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("BALL_REQUEST_REQUIRES_PLAY_MODE: enter Play Mode before requesting the live activity.");
                return;
            }
            var activity = Object.FindAnyObjectByType<BallActivity>();
            if (activity == null || !activity.RequestForValidation())
                Debug.LogWarning("BALL_REQUEST_NOT_ACCEPTED: the live BallActivity is unavailable or another activity is active.");
        }

        [MenuItem("Shibbi/Capture Ball in Play Mode")]
        public static void CaptureBallInPlayMode()
        {
            if (!EditorApplication.isPlaying) return;
            Object.FindAnyObjectByType<BallActivity>()?.CaptureForValidation();
        }

        [MenuItem("Shibbi/Throw Ball in Play Mode")]
        public static void ThrowBallInPlayMode()
        {
            if (!EditorApplication.isPlaying) return;
            Object.FindAnyObjectByType<BallActivity>()?.ThrowForValidation();
        }

        [MenuItem("Shibbi/Run Full Ball Validation")]
        public static void RunFullBallValidation()
        {
            if (!EditorApplication.isPlaying) return;
            Object.FindAnyObjectByType<BallActivity>()?.RunFullSequenceForValidation();
        }
    }
}
