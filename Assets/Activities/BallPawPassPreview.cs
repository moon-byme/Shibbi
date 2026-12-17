using System;
using Petble.Interaction;
using UnityEngine;
using UnityEngine.UI;

namespace Petble.Activities
{
    // Presentation owned by BallActivity. It is intentionally not self-starting.
    [DisallowMultipleComponent]
    public sealed class BallPawPassPreview : MonoBehaviour
    {
        private enum Phase { Inactive, AwaitingGrab, Carrying, Throwing }

        [SerializeField] private Vector2 safeAreaMinNormalized = new Vector2(.18f, .10f);
        [SerializeField] private Vector2 safeAreaMaxNormalized = new Vector2(.82f, .48f);
        [SerializeField] private Vector2 initialBallScreenNormalized = new Vector2(.68f, .28f);
        [SerializeField, Min(0)] private float ballRotationDegreesPerSecond = 72f;
        [SerializeField, Min(.1f)] private float throwSeconds = .9f;
        [SerializeField, Min(.1f)] private float throwArcHeight = 2.3f;

        private BallInteractionTarget ball;
        private RestInterfaceView view;
        private PointerInputRouter pointer;
        private Camera activityCamera;
        private Rigidbody rigidbody;
        private Collider ballCollider;
        private Renderer contactShadowRenderer;
        private bool originalVisible, originalColliderEnabled, originalShadowEnabled;
        private Vector3 originalPosition;
        private Quaternion originalRotation;
        private Vector3 carryPosition;
        private float ballDepth;
        private float throwClock;
        private Vector3 throwDestination;
        private Vector3 throwStartVisualPosition;
        private Action throwCompleted;
        private Phase phase;
        private bool paused;

        private Image haloGlow;
        private Image haloRing;
        private Image haloProgress;
        private RectTransform haloRoot;
        private Canvas haloCanvas;
        private CanvasGroup haloGroup;
        private Sprite ringSprite;
        private Sprite glowSprite;
        private Texture2D ringTexture;
        private Texture2D glowTexture;
        private float haloProgressValue;
        private float haloOpacity;

        public bool IsConfigured => ball != null && view != null && pointer != null && activityCamera != null;
        public bool IsCarrying => phase == Phase.Carrying;
        public bool IsThrowing => phase == Phase.Throwing;

        internal void Configure(BallInteractionTarget target, RestInterfaceView presentation)
        {
            ball = target;
            view = presentation;
            pointer = view != null ? view.Pointer : null;
            activityCamera = view != null ? view.ActivityCamera : Camera.main;
            if (activityCamera == null || ball == null || pointer == null) return;

            originalPosition = ball.transform.position;
            originalRotation = ball.transform.rotation;
            originalVisible = ball.Available;
            ballCollider = ball.GetComponent<Collider>();
            originalColliderEnabled = ballCollider != null && ballCollider.enabled;
            ballDepth = Mathf.Max(.1f, Vector3.Dot(originalPosition - activityCamera.transform.position, activityCamera.transform.forward));
            CacheContactShadow();
            EnsureRigidbody();
            phase = Phase.Inactive;
        }

        internal void BeginRequest()
        {
            if (!IsConfigured || !EnsureRigidbody()) return;
            ball.SetVisible(true);
            rigidbody.isKinematic = true;
            rigidbody.useGravity = false;
            rigidbody.detectCollisions = false;
            if (ballCollider != null) ballCollider.enabled = false;
            carryPosition = PointerWorld(initialBallScreenNormalized * new Vector2(Screen.width, Screen.height));
            SetVisualPosition(carryPosition);
            CreateApprovedHalo();
            phase = Phase.AwaitingGrab;
            paused = false;
            throwClock = 0;
            SetContactShadowVisible(true);
            SetHalo(true);
            SetDwellProgress(0);
        }

        internal void SetDwellProgress(float value) => haloProgressValue = Mathf.Clamp01(value);

        internal void Capture()
        {
            if (phase != Phase.AwaitingGrab) return;
            if (ReadPointer(out var screen)) carryPosition = PointerWorld(ClampToSafeArea(screen));
            CompleteCapturePresentation();
        }

        internal void CaptureForValidation()
        {
            if (phase != Phase.AwaitingGrab) return;
            CompleteCapturePresentation();
        }

        private void CompleteCapturePresentation()
        {
            SetVisualPosition(carryPosition);
            phase = Phase.Carrying;
            SetContactShadowVisible(false);
            if (rigidbody != null) rigidbody.isKinematic = true;
            SetHalo(false);
        }

        internal bool ReadPointer(out Vector2 screen)
        {
            screen = Vector2.zero;
            PointerSample sample = pointer != null ? pointer.ReadSample() : default;
            if (!sample.IsFresh(Time.realtimeSinceStartupAsDouble)) return false;
            screen = Vector2.Scale(sample.Position, new Vector2(Screen.width, Screen.height));
            return true;
        }

        internal Vector2 ClampToSafeArea(Vector2 screen)
        {
            Rect safe = Screen.safeArea;
            Vector2 min = new Vector2(Mathf.Lerp(safe.xMin, safe.xMax, safeAreaMinNormalized.x),
                Mathf.Lerp(safe.yMin, safe.yMax, safeAreaMinNormalized.y));
            Vector2 max = new Vector2(Mathf.Lerp(safe.xMin, safe.xMax, safeAreaMaxNormalized.x),
                Mathf.Lerp(safe.yMin, safe.yMax, safeAreaMaxNormalized.y));
            float margin = Mathf.Max(90, ball.VisualDiameter * 10f);
            min += Vector2.one * margin;
            max -= Vector2.one * margin;
            return new Vector2(Mathf.Clamp(screen.x, min.x, max.x), Mathf.Clamp(screen.y, min.y, max.y));
        }

        internal void BeginThrow(Vector3 destination, Action completed)
        {
            if (phase != Phase.Carrying || rigidbody == null)
                return;
            throwDestination = destination;
            throwStartVisualPosition = ball.Visual != null ? ball.Visual.position : ball.transform.position;
            throwCompleted = completed;
            throwClock = 0;
            phase = Phase.Throwing;
            SetHalo(false);
            SetContactShadowVisible(false);
            ball.SetVisible(true);
            // Keep the existing prefab and target, but animate the response
            // directly so the activity is deterministic across editor and
            // runtime physics configurations.
            rigidbody.isKinematic = true;
            rigidbody.useGravity = false;
            rigidbody.detectCollisions = false;
            if (ballCollider != null) ballCollider.enabled = false;
        }

        internal void SetPaused(bool value)
        {
            paused = value;
            if (rigidbody == null || phase != Phase.Throwing) return;
            if (value) rigidbody.isKinematic = true;
            else { rigidbody.isKinematic = false; rigidbody.useGravity = true; }
        }

        internal void ResetActivity()
        {
            if (rigidbody != null)
            {
                // Unity ignores velocity writes on kinematic bodies and logs a warning.
                // Clear the dynamic state before switching back to the held/reset state.
                rigidbody.isKinematic = false;
                rigidbody.linearVelocity = Vector3.zero;
                rigidbody.angularVelocity = Vector3.zero;
                rigidbody.isKinematic = true;
                rigidbody.useGravity = false;
                rigidbody.detectCollisions = false;
            }
            if (ball != null)
            {
                ball.transform.position = originalPosition;
                ball.transform.rotation = originalRotation;
                // The ball is part of the approved bedroom presentation and
                // must remain available after the activity returns to Idle.
                ball.SetVisible(true);
                if (ballCollider != null) ballCollider.enabled = originalColliderEnabled;
            }
            SetContactShadowVisible(originalShadowEnabled);
            DestroyHalo();
            phase = Phase.Inactive;
            paused = false;
            throwCompleted = null;
        }

        private void Update()
        {
            if (paused || phase == Phase.Inactive || rigidbody == null) return;
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
            if (phase == Phase.Carrying && ReadPointer(out var screen))
                carryPosition = PointerWorld(ClampToSafeArea(screen));
            if (phase == Phase.Carrying)
            {
                SetVisualPosition(carryPosition);
                RotateBall(dt);
            }
            else if (phase == Phase.AwaitingGrab) RotateBall(dt);
            else if (phase == Phase.Throwing)
            {
                throwClock += dt;
                float t = Mathf.Clamp01(throwClock / Mathf.Max(.1f, throwSeconds));
                float eased = Mathf.SmoothStep(0, 1, t);
                Vector3 position = Vector3.Lerp(throwStartVisualPosition, throwDestination, eased);
                position += Vector3.up * (Mathf.Sin(t * Mathf.PI) * throwArcHeight);
                SetVisualPosition(position);
                RotateBall(dt);
                if (t >= 1)
                {
                    // Keep the visual at the destination while BallActivity
                    // plays the reaction and completes the shared lifecycle.
                    phase = Phase.Inactive;
                    throwCompleted?.Invoke();
                    throwCompleted = null;
                }
            }
        }

        private void LateUpdate()
        {
            if (phase == Phase.Inactive || ball == null) return;
            if (phase != Phase.Throwing) ball.SetVisible(true);
            UpdateHalo();
        }

        private void RotateBall(float dt)
        {
            if (ball != null && ballRotationDegreesPerSecond > 0)
                ball.transform.Rotate(Vector3.up, ballRotationDegreesPerSecond * dt, Space.World);
        }

        private Vector3 PointerWorld(Vector2 screen) => activityCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, ballDepth));

        private bool EnsureRigidbody()
        {
            if (ball == null) return false;
            if (rigidbody == null) rigidbody = ball.GetComponent<Rigidbody>();
            if (rigidbody == null) rigidbody = ball.gameObject.AddComponent<Rigidbody>();
            rigidbody.isKinematic = true;
            rigidbody.useGravity = false;
            rigidbody.detectCollisions = false;
            rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            return rigidbody != null;
        }

        private void SetVisualPosition(Vector3 desiredVisualPosition)
        {
            if (ball == null) return;
            Transform visual = ball.Visual;
            if (visual == null) { ball.transform.position = desiredVisualPosition; return; }
            ball.transform.position += desiredVisualPosition - visual.position;
        }

        private void CacheContactShadow()
        {
            foreach (var candidate in ball.GetComponentsInChildren<Renderer>(true))
                if (candidate.transform.name == "ContactShadow") { contactShadowRenderer = candidate; break; }
            originalShadowEnabled = contactShadowRenderer != null && contactShadowRenderer.enabled;
        }

        private void SetContactShadowVisible(bool value)
        {
            if (contactShadowRenderer != null) contactShadowRenderer.enabled = value;
        }

        private void CreateApprovedHalo()
        {
            if (haloRoot != null) return;
            haloCanvas = view.ActivityCanvas;
            var cursor = haloCanvas != null ? haloCanvas.transform.Find("PawCursor") : null;
            var glowSource = cursor != null ? cursor.Find("WarmGlow")?.GetComponent<Image>() : null;
            var ringSource = cursor != null ? cursor.Find("DwellTrack")?.GetComponent<Image>() : null;
            ringSprite = ringSource != null ? ringSource.sprite : CreateRingSprite();
            glowSprite = glowSource != null ? glowSource.sprite : CreateGlowSprite();

            haloRoot = new GameObject("BallActivityHalo", typeof(RectTransform)).GetComponent<RectTransform>();
            haloRoot.SetParent(haloCanvas.transform, false);
            haloRoot.SetAsFirstSibling();
            haloGroup = haloRoot.gameObject.AddComponent<CanvasGroup>();
            haloGroup.blocksRaycasts = false;
            haloGlow = CreateHaloImage("Glow", glowSprite, new Color(1, .75f, .28f, .38f));
            haloRing = CreateHaloImage("Ring", ringSprite, new Color(1, .86f, .42f, .9f));
            haloProgress = CreateHaloImage("Progress", ringSprite, new Color(1, .98f, .75f, 1));
            haloProgress.type = Image.Type.Filled;
            haloProgress.fillMethod = Image.FillMethod.Radial360;
            haloProgress.fillOrigin = (int)Image.Origin360.Top;
            haloProgress.fillClockwise = true;
            haloProgress.fillAmount = 0;
            haloOpacity = 0;
        }

        private Image CreateHaloImage(string name, Sprite sprite, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(haloRoot, false);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(.5f, .5f);
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            image.preserveAspect = true;
            return image;
        }

        private void SetHalo(bool value)
        {
            if (value) CreateApprovedHalo();
            haloOpacity = value ? 1 : 0;
        }

        private void UpdateHalo()
        {
            if (haloRoot == null || haloCanvas == null || ball == null) return;
            Vector3 screen = activityCamera.WorldToScreenPoint(ball.Visual != null ? ball.Visual.position : ball.transform.position);
            Camera canvasCamera = haloCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : haloCanvas.worldCamera;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(haloCanvas.transform as RectTransform, screen, canvasCamera, out var local))
                haloRoot.anchoredPosition = local;
            float radius = 92;
            if (ball.ProjectArea(activityCamera, haloCanvas.scaleFactor, out _, out var radii)) radius = Mathf.Max(58, radii.x);
            haloGlow.rectTransform.sizeDelta = Vector2.one * radius * 2.34f;
            haloRing.rectTransform.sizeDelta = Vector2.one * radius * 2.0f;
            haloProgress.rectTransform.sizeDelta = Vector2.one * radius * 1.94f;
            haloProgress.fillAmount = haloProgressValue;
            haloGroup.alpha = Mathf.MoveTowards(haloGroup.alpha, haloOpacity, Time.unscaledDeltaTime / .16f);
        }

        private Sprite CreateRingSprite()
        {
            ringTexture = new Texture2D(256, 256, TextureFormat.RGBA32, false) { name = "Ball activity halo ring", hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[256 * 256];
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
            {
                float radius = new Vector2((x - 127.5f) / 128f, (y - 127.5f) / 128f).magnitude;
                float distance = Mathf.Abs(radius - .86f);
                pixels[y * 256 + x] = new Color32(255, 255, 255, (byte)(Mathf.Exp(-Mathf.Pow(distance / .035f, 2)) * 255f));
            }
            ringTexture.SetPixels32(pixels); ringTexture.Apply(false, true);
            return Sprite.Create(ringTexture, new Rect(0, 0, 256, 256), Vector2.one * .5f, 256);
        }

        private Sprite CreateGlowSprite()
        {
            glowTexture = new Texture2D(256, 256, TextureFormat.RGBA32, false) { name = "Ball activity halo glow", hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[256 * 256];
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
            {
                float radius = new Vector2((x - 127.5f) / 128f, (y - 127.5f) / 128f).magnitude;
                pixels[y * 256 + x] = new Color32(255, 196, 55, (byte)(Mathf.Clamp01(Mathf.Exp(-Mathf.Pow(radius / .72f, 2)) * .36f) * 255f));
            }
            glowTexture.SetPixels32(pixels); glowTexture.Apply(false, true);
            return Sprite.Create(glowTexture, new Rect(0, 0, 256, 256), Vector2.one * .5f, 256);
        }

        private void DestroyHalo()
        {
            if (haloRoot != null) Destroy(haloRoot.gameObject);
            haloRoot = null; haloGroup = null; haloGlow = null; haloRing = null; haloProgress = null;
            if (ringTexture != null) Destroy(ringTexture);
            if (glowTexture != null) Destroy(glowTexture);
            ringTexture = null; glowTexture = null; ringSprite = null; glowSprite = null;
        }

        private void OnDisable()
        {
            ResetActivity();
            if (rigidbody != null) Destroy(rigidbody);
        }
    }
}
