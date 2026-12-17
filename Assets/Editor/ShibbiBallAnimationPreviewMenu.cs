using UnityEditor;
using UnityEngine;

namespace Petble.EditorTools
{
    public static class ShibbiBallAnimationPreviewMenu
    {
        [MenuItem("Shibbi/Preview Ball Paw-Pass")]
        public static void PreviewBallPawPass()
        {
            Debug.Log("Ball preview is now owned by BallActivity; request the Ball activity through the HUD or its automatic invitation.");
        }
    }
}
