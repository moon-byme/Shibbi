using UnityEditor;
using UnityEngine;
using Petble.Activities;

namespace Petble.EditorTools
{
    public static class ShibbiBallAnimationPreviewMenu
    {
        [MenuItem("Shibbi/Preview Ball Paw-Pass")]
        public static void PreviewBallPawPass()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogError("Enter Play Mode before running Shibbi/Preview Ball Paw-Pass.");
                return;
            }

            var activity = Object.FindAnyObjectByType<BallActivity>();
            if (activity != null && activity.IsActive)
            {
                Debug.LogWarning("Stop the current Ball activity before previewing the paw-to-paw choreography.");
                return;
            }

            if (Object.FindAnyObjectByType<BallPawPassPreview>() != null)
            {
                Debug.LogWarning("Ball paw-pass preview is already running.");
                return;
            }

            BallPawPassPreview.Create();
        }
    }
}
