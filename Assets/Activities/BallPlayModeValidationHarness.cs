using System.Collections;
using UnityEngine;
using Petble.Communication;
using Petble.Interaction;

namespace Petble.Activities
{
    // Runtime-only validation helper. It is created from the Shibbi editor menu and never saved in the scene.
    public sealed class BallPlayModeValidationHarness : MonoBehaviour, IInteractionPointerSource
    {
        private sealed class SyntheticPointer : IInteractionPointerSource
        {
            public Vector2 Position;
            public bool Valid = true;
            public PointerSample ReadSample() => new PointerSample(Position, Time.realtimeSinceStartupAsDouble, Valid,
                PointerDataKind.SyntheticTest, "ball-playmode-validation");
        }

        private RestActivityController rest;
        private BallActivity ball;
        private BallInteractionTarget target;
        private PointerInputRouter router;
        private ProgressionController progression;
        private Canvas canvas;
        private Camera activityCamera;
        private SyntheticPointer pointer;
        private Vector2 targetCenter;
        private Vector2 targetRadii;
        private ActivityIconTarget playIcon;
        private bool failed;

        public PointerSample ReadSample() => pointer != null ? pointer.ReadSample() : default;

        private void Start()
        {
            rest = FindAnyObjectByType<RestActivityController>();
            ball = FindAnyObjectByType<BallActivity>();
            target = FindAnyObjectByType<BallInteractionTarget>();
            router = FindAnyObjectByType<PointerInputRouter>();
            progression = FindAnyObjectByType<ProgressionController>();
            var view = FindAnyObjectByType<RestInterfaceView>();
            canvas = view != null ? view.ActivityCanvas : null;
            activityCamera = view != null ? view.ActivityCamera : null;
            pointer = new SyntheticPointer { Position = Vector2.zero };
            if (router != null) router.SetSource(pointer);
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            if (rest == null || ball == null || target == null || router == null || progression == null || canvas == null || activityCamera == null)
            { Fail("required references"); yield break; }

            PrepareRuntimeCatalog();
            rest.Cancel();
            yield return new WaitForSecondsRealtime(.75f);
            yield return RequestBallForValidation("operator request");
            if (failed) yield break;
            yield return null;
            if (!target.ProjectArea(activityCamera, canvas.scaleFactor, out targetCenter, out targetRadii))
            { Fail("target projection"); yield break; }

            yield return CancelAttempt();
            if (failed) yield break;

            yield return RequestBallForValidation("pause request");
            if (failed) yield break;
            yield return new WaitForSecondsRealtime(.35f);
            pointer.Position = ToNormalized(targetCenter);
            yield return new WaitForSecondsRealtime(.35f);
            rest.Pause();
            yield return new WaitForSecondsRealtime(.25f);
            if (ball.State != BallActivityState.Paused) { Fail("pause state"); yield break; }
            rest.Resume();
            pointer.Position = Vector2.zero;
            yield return new WaitForSecondsRealtime(.25f);
            yield return CompleteAttempt();
            if (failed) yield break;
            if (progression.Model.Total != 5) { Fail("first reward"); yield break; }
            if (rest.FreeSecondsRemaining <= .5f || rest.FreeSecondsRemaining > 7.1f) { Fail("free interval"); yield break; }

            playIcon = FindIcon("Activity-play");
            if (playIcon == null) { Fail("play icon target"); yield break; }
            yield return RequestFromPlayIcon();
            if (failed) yield break;
            yield return LoseInputThenRearm();
            if (failed) yield break;
            yield return CompleteAttempt();
            if (failed) yield break;
            if (progression.Model.Total != 6) { Fail("repeat reward"); yield break; }

            rest.Cancel();
            Debug.Log("BALL_PLAYMODE_VALIDATION_PASS: request, dwell, cancel, pause, input loss and repeat reward");
            Destroy(gameObject);
        }

        private IEnumerator CancelAttempt()
        {
            rest.Cancel();
            yield return new WaitForSecondsRealtime(.25f);
            if (ball.IsActive) Fail("cancel");
        }

        private IEnumerator RequestBallForValidation(string failureReason)
        {
            // Descanso may have just started its common free interval. The validator
            // must wait for a stable Idle state instead of reporting that expected
            // cooldown as an application error.
            const int maxAttempts = 80;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                if (ball != null && ball.TryRequest(true, "validation")) yield break;
                yield return new WaitForSecondsRealtime(.1f);
            }

            Fail(failureReason);
        }

        private IEnumerator LoseInputThenRearm()
        {
            pointer.Position = ToNormalized(targetCenter);
            yield return new WaitForSecondsRealtime(.35f);
            pointer.Valid = false;
            yield return new WaitForSecondsRealtime(.35f);
            pointer.Valid = true;
            yield return new WaitForSecondsRealtime(.3f);
            if (ball.State != BallActivityState.Request) { Fail("input loss cancellation"); yield break; }
            pointer.Position = Vector2.zero;
            yield return new WaitForSecondsRealtime(.25f);
        }

        private IEnumerator CompleteAttempt()
        {
            pointer.Position = ToNormalized(targetCenter);
            yield return new WaitForSecondsRealtime(2.15f);
            yield return new WaitForSecondsRealtime(2.0f);
            if (ball.IsActive) Fail("activity did not end");
        }

        private IEnumerator RequestFromPlayIcon()
        {
            pointer.Position = Vector2.zero;
            yield return new WaitForSecondsRealtime(.3f);
            if (!playIcon.ProjectArea(activityCamera, canvas.scaleFactor, out var center, out _))
            { Fail("play icon projection"); yield break; }
            pointer.Position = ToNormalized(center);
            yield return new WaitForSecondsRealtime(2.1f);
            if (ball.State != BallActivityState.Request) Fail("play icon dwell request");
        }

        private static ActivityIconTarget FindIcon(string objectName)
        {
            foreach (var candidate in FindObjectsByType<ActivityIconTarget>(FindObjectsInactive.Include))
                if (candidate != null && candidate.gameObject.name == objectName) return candidate;
            return null;
        }

        private Vector2 ToNormalized(Vector2 screenPoint)
            => new Vector2(screenPoint.x / Mathf.Max(1, Screen.width), screenPoint.y / Mathf.Max(1, Screen.height));

        private void PrepareRuntimeCatalog()
        {
            var catalog = ScriptableObject.CreateInstance<ActivityCatalog>();
            foreach (var item in catalog.activities)
                if (item != null && item.id == "play") item.implemented = true;
            progression.Configure(catalog);
            progression.ResetSession();
        }

        private void Fail(string reason)
        {
            if (failed) return;
            failed = true;
            Debug.LogError("BALL_PLAYMODE_VALIDATION_FAIL: " + reason);
            Destroy(gameObject);
        }
    }
}
