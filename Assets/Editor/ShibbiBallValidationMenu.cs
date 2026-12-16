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
                Debug.LogError("Enter Play Mode before running Shibbi/Validate Ball in Play Mode.");
                return;
            }
            if (Object.FindAnyObjectByType<BallPlayModeValidationHarness>() != null)
            {
                Debug.LogWarning("Ball Play Mode validation is already running.");
                return;
            }
            var runner = new GameObject("BallPlayModeValidationHarness");
            runner.AddComponent<BallPlayModeValidationHarness>();
            Debug.Log("Started Ball Play Mode validation harness.");
        }
    }
}
