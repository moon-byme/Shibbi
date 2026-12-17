using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEngine;
using Petble.Activities;

namespace Petble.EditorTools
{
    [InitializeOnLoad]
    public static class ShibbiBallAnimationPreviewMenu
    {
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

        static ShibbiBallAnimationPreviewMenu()
        {
            EditorApplication.update -= AutoStartOnEditorUpdate;
            EditorApplication.update += AutoStartOnEditorUpdate;
        }

        [InitializeOnLoadMethod]
        private static void EnsureAutoStartHook()
        {
            EditorApplication.update -= AutoStartOnEditorUpdate;
            EditorApplication.update += AutoStartOnEditorUpdate;
        }

        private static void AutoStartOnEditorUpdate()
        {
            if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().path != SampleScenePath) return;
            if (Object.FindAnyObjectByType<BallPawPassPreview>() != null)
            {
                EditorApplication.update -= AutoStartOnEditorUpdate;
                return;
            }

            BallPawPassPreview.Create();
            EditorApplication.update -= AutoStartOnEditorUpdate;
            Debug.Log("BALL_PAW_PASS_PREVIEW_AUTO_STARTED: basic ball interaction is ready for review.");
        }

        [MenuItem("Shibbi/Preview Ball Paw-Pass")]
        public static void PreviewBallPawPass()
        {
            StartPreviewIfAvailable();
        }

        private static void StartPreviewIfAvailable()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogError("Enter Play Mode before running Shibbi/Preview Ball Paw-Pass.");
                return;
            }

            if (Object.FindAnyObjectByType<BallPawPassPreview>() != null) return;

            BallPawPassPreview.Create();
        }
    }
}
