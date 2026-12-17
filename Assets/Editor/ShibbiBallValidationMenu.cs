using UnityEditor;
using UnityEngine;

namespace Petble.EditorTools
{
    public static class ShibbiBallValidationMenu
    {
        [MenuItem("Shibbi/Validate Ball in Play Mode")]
        public static void ValidateBallInPlayMode()
        {
            Debug.LogWarning("Ball activity validation is disabled while the activity sequence is being refactored.");
        }
    }
}
