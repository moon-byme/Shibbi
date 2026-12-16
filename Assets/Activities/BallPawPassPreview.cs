using UnityEngine;
using UnityEngine.UI;
using Petble.Interaction;

namespace Petble.Activities
{
    // Runtime-only visual prototype for the first ball interaction step.
    [DisallowMultipleComponent]
    public sealed class BallPawPassPreview : MonoBehaviour
    {
        private enum Phase { AwaitingGrab, Carrying, Finished }

        [SerializeField, Min(.2f)] private float grabDwellSeconds = 1f;
        [SerializeField] private Vector2 safeAreaMinNormalized = new Vector2(.18f, .10f);
        [SerializeField] private Vector2 safeAreaMaxNormalized = new Vector2(.82f, .48f);
        [SerializeField] private Vector2 initialBallScreenNormalized = new Vector2(.68f, .28f);
        [SerializeField, Min(0)] private float ballRotationDegreesPerSecond = 72f;

        private BallInteractionTarget ball;
        private BallActivity activity;
        private RestInterfaceView view;
        private PointerInputRouter pointer;
        private Animator animator;
        private Camera activityCamera;

        private Image haloGlow;
        private Image haloRing;
        private RectTransform haloRoot;
        private Canvas haloCanvas;
        private Texture2D ringTexture;
        private Texture2D glowTexture;
        private Sprite ringSprite;
        private Sprite glowSprite;

        private Renderer contactShadowRenderer;
        private MaterialPropertyBlock contactShadowPropertyBlock;
        private string contactShadowColorProperty;
        private bool originalContactShadowVisible;
        private Vector3 originalBallPosition;
        private Quaternion originalBallRotation;
        private Vector3 originalBallScale;
        private bool originalBallVisible;
        private bool originalColliderEnabled;
        private bool ownsTail;
        private bool haloVisible;
        private Vector3 carryPosition;
        private float ballDepth;
        private float grabClock;
        private Phase phase;

        private static readonly int TailWag = Animator.StringToHash("TailWag");

        public bool IsRunning => phase != Phase.Finished;

        public static BallPawPassPreview Create()
        {
            var preview = new GameObject("BallPawPassPreview").AddComponent<BallPawPassPreview>();
            preview.StartPreview();
            return preview;
        }

        private void StartPreview()
        {
            ball = FindAnyObjectByType<BallInteractionTarget>();
            activity = FindAnyObjectByType<BallActivity>();
            view = FindAnyObjectByType<RestInterfaceView>();
            pointer = view != null ? view.Pointer : FindAnyObjectByType<PointerInputRouter>();
            var pose = FindAnyObjectByType<RestPoseController>();
            animator = pose != null ? pose.Animator : null;
            activityCamera = view != null ? view.ActivityCamera : Camera.main;
            if (activityCamera == null) activityCamera = Camera.main;

            if (ball == null || animator == null || activityCamera == null || pointer == null)
            {
                Debug.LogError("BALL_PAW_PASS_PREVIEW_UNAVAILABLE: missing ball, Shibi, camera, pointer or right paw.");
                phase = Phase.Finished;
                return;
            }

            originalBallPosition = ball.transform.position;
            originalBallRotation = ball.transform.rotation;
            originalBallScale = ball.transform.localScale;
            originalBallVisible = ball.Available;
            var collider = ball.GetComponent<Collider>();
            originalColliderEnabled = collider != null && collider.enabled;
            ballDepth = Mathf.Max(.1f, Vector3.Dot(originalBallPosition - activityCamera.transform.position,
                activityCamera.transform.forward));
            CacheAndLightenContactShadow();

            ball.SetVisible(true);
            DisableBallCollider();
            carryPosition = PointerWorld(initialBallScreenNormalized * new Vector2(Screen.width, Screen.height));
            ball.transform.position = carryPosition;
            CreateApprovedHalo();
            phase = Phase.AwaitingGrab;
            grabClock = 0;
            Debug.Log("BALL_PAW_PASS_PREVIEW_STARTED: ball visible; halo and capture wait for BallActivity.");
        }

        private void Update()
        {
            if (phase == Phase.Finished) return;
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
            if (!IsBallActivityActive())
            {
                if (phase == Phase.Carrying) ResetAfterActivity();
                else { grabClock = 0; SetHaloVisible(false); }
                return;
            }

            if (phase == Phase.AwaitingGrab) UpdateGrab(dt);
            else if (phase == Phase.Carrying && activity.State != BallActivityState.Paused) UpdateCarry();
        }

        private void UpdateGrab(float dt)
        {
            if (!ReadPointer(out var screen) || !IsInsideBall(screen))
            {
                grabClock = 0;
                SetHaloVisible(false);
                return;
            }

            RotateBall(dt);
            SetHaloVisible(true);
            grabClock += dt;
            if (grabClock < grabDwellSeconds) return;

            phase = Phase.Carrying;
            grabClock = 0;
            SetContactShadowVisible(false);
            ownsTail = !animator.GetBool(TailWag);
            if (ownsTail) animator.SetBool(TailWag, true);
            Debug.Log("BALL_PAW_PASS_PREVIEW_GRABBED: ball attached to the virtual paw and TailWag enabled.");
        }

        private void UpdateCarry()
        {
            if (ReadPointer(out var screen))
                carryPosition = PointerWorld(ClampToSafeArea(screen));
            ball.transform.position = carryPosition;
            RotateBall(Mathf.Min(.1f, Time.unscaledDeltaTime));
        }

        private void RotateBall(float dt)
        {
            if (ball != null && ballRotationDegreesPerSecond > 0)
                ball.transform.Rotate(Vector3.up, ballRotationDegreesPerSecond * dt, Space.World);
        }

        private bool IsBallActivityActive()
        {
            if (activity == null) activity = FindAnyObjectByType<BallActivity>();
            return activity != null && activity.IsActive;
        }

        private void ResetAfterActivity()
        {
            phase = Phase.AwaitingGrab;
            grabClock = 0;
            carryPosition = PointerWorld(initialBallScreenNormalized * new Vector2(Screen.width, Screen.height));
            ball.transform.position = carryPosition;
            SetContactShadowVisible(true);
            SetHaloVisible(false);
            if (ownsTail && animator != null) animator.SetBool(TailWag, false);
            ownsTail = false;
        }

        private void LateUpdate()
        {
            if (phase == Phase.Finished || ball == null) return;
            EnsureBallVisible();
            UpdateHalo();
        }

        private void EnsureBallVisible()
        {
            if (ball.Available) return;
            ball.SetVisible(true);
            DisableBallCollider();
            if (phase == Phase.Carrying) SetContactShadowVisible(false);
        }

        private void DisableBallCollider()
        {
            var collider = ball != null ? ball.GetComponent<Collider>() : null;
            if (collider != null) collider.enabled = false;
        }

        private Vector3 PointerWorld(Vector2 screen)
        {
            return activityCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, ballDepth));
        }

        private Vector2 ClampToSafeArea(Vector2 screen)
        {
            Rect safe = Screen.safeArea;
            Vector2 min = new Vector2(
                Mathf.Lerp(safe.xMin, safe.xMax, Mathf.Clamp01(safeAreaMinNormalized.x)),
                Mathf.Lerp(safe.yMin, safe.yMax, Mathf.Clamp01(safeAreaMinNormalized.y)));
            Vector2 max = new Vector2(
                Mathf.Lerp(safe.xMin, safe.xMax, Mathf.Clamp01(safeAreaMaxNormalized.x)),
                Mathf.Lerp(safe.yMin, safe.yMax, Mathf.Clamp01(safeAreaMaxNormalized.y)));
            float margin = Mathf.Max(90, ball.VisualDiameter * 10f);
            min += Vector2.one * margin;
            max -= Vector2.one * margin;
            return new Vector2(Mathf.Clamp(screen.x, min.x, max.x), Mathf.Clamp(screen.y, min.y, max.y));
        }

        private bool ReadPointer(out Vector2 screen)
        {
            screen = Vector2.zero;
            PointerSample sample = pointer != null ? pointer.ReadSample() : default;
            if (!sample.IsFresh(Time.realtimeSinceStartupAsDouble)) return false;
            screen = Vector2.Scale(sample.Position, new Vector2(Screen.width, Screen.height));
            return true;
        }

        private bool IsInsideBall(Vector2 screen)
        {
            if (view == null || !ball.ProjectArea(activityCamera, view.ActivityCanvas.scaleFactor, out var center, out var radii)) return false;
            Vector2 delta = screen - center;
            return delta.x * delta.x / (radii.x * radii.x) + delta.y * delta.y / (radii.y * radii.y) <= 1;
        }

        private void CacheAndLightenContactShadow()
        {
            foreach (var candidate in ball.GetComponentsInChildren<Renderer>(true))
            {
                if (candidate.transform.name == "ContactShadow")
                {
                    contactShadowRenderer = candidate;
                    break;
                }
            }

            if (contactShadowRenderer == null) return;
            originalContactShadowVisible = contactShadowRenderer.enabled;
            var material = contactShadowRenderer.sharedMaterial;
            if (material == null) return;
            if (material.HasProperty("_Color")) contactShadowColorProperty = "_Color";
            else if (material.HasProperty("_BaseColor")) contactShadowColorProperty = "_BaseColor";
            if (contactShadowColorProperty == null) return;

            contactShadowPropertyBlock = new MaterialPropertyBlock();
            contactShadowRenderer.GetPropertyBlock(contactShadowPropertyBlock);
            Color color = material.GetColor(contactShadowColorProperty);
            Color lighter = Color.Lerp(color, Color.white, .28f);
            lighter.a = color.a;
            contactShadowPropertyBlock.SetColor(contactShadowColorProperty, lighter);
            contactShadowRenderer.SetPropertyBlock(contactShadowPropertyBlock);
        }

        private void SetContactShadowVisible(bool value)
        {
            if (contactShadowRenderer != null) contactShadowRenderer.enabled = value;
        }

        private void CreateApprovedHalo()
        {
            haloCanvas = view.ActivityCanvas;
            var cursor = haloCanvas != null ? haloCanvas.transform.Find("PawCursor") : null;
            var glowSource = cursor != null ? cursor.Find("WarmGlow")?.GetComponent<Image>() : null;
            var ringSource = cursor != null ? cursor.Find("DwellTrack")?.GetComponent<Image>() : null;

            if (ringSource != null && ringSource.sprite != null)
                ringSprite = ringSource.sprite;
            else
            {
                ringTexture = new Texture2D(256, 256, TextureFormat.RGBA32, false)
                    { name = "Ball preview approved halo", hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
                var pixels = new Color32[256 * 256];
                for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float radius = new Vector2((x - 127.5f) / 128f, (y - 127.5f) / 128f).magnitude;
                    float distance = Mathf.Abs(radius - .86f);
                    byte alpha = (byte)(Mathf.Exp(-Mathf.Pow(distance / .035f, 2)) * 255f);
                    pixels[y * 256 + x] = new Color32(255, 255, 255, alpha);
                }
                ringTexture.SetPixels32(pixels);
                ringTexture.Apply(false, true);
                ringSprite = Sprite.Create(ringTexture, new Rect(0, 0, 256, 256), Vector2.one * .5f, 256);
            }

            if (glowSource != null && glowSource.sprite != null)
                glowSprite = glowSource.sprite;
            else
            {
                glowTexture = new Texture2D(256, 256, TextureFormat.RGBA32, false)
                    { name = "Ball preview approved halo glow", hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
                var glowPixels = new Color32[256 * 256];
                for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float radius = new Vector2((x - 127.5f) / 128f, (y - 127.5f) / 128f).magnitude;
                    byte alpha = (byte)(Mathf.Clamp01(Mathf.Exp(-Mathf.Pow(radius / .72f, 2)) * .36f) * 255f);
                    glowPixels[y * 256 + x] = new Color32(255, 196, 55, alpha);
                }
                glowTexture.SetPixels32(glowPixels);
                glowTexture.Apply(false, true);
                glowSprite = Sprite.Create(glowTexture, new Rect(0, 0, 256, 256), Vector2.one * .5f, 256);
            }

            haloRoot = new GameObject("BallPreviewApprovedHalo", typeof(RectTransform)).GetComponent<RectTransform>();
            haloRoot.SetParent(haloCanvas.transform, false);
            haloRoot.SetAsFirstSibling();
            haloGlow = CreateHaloImage("Glow", glowSprite, new Vector3(1, .75f, .28f));
            haloGlow.rectTransform.sizeDelta = Vector2.one * 120;
            haloRing = CreateHaloImage("Ring", ringSprite, new Vector3(1, .86f, .42f));
            haloRing.rectTransform.sizeDelta = Vector2.one * 100;
            SetHaloVisible(false);
        }

        private Image CreateHaloImage(string name, Sprite sprite, Vector3 color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(haloRoot, false);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(.5f, .5f);
            image.sprite = sprite;
            image.raycastTarget = false;
            image.color = new Color(color.x, color.y, color.z, .5f);
            return image;
        }

        private void SetHaloVisible(bool value)
        {
            haloVisible = value;
            if (haloRing != null) haloRing.enabled = value;
            if (haloGlow != null) haloGlow.enabled = value;
        }

        private void UpdateHalo()
        {
            if (!haloVisible || haloRing == null || haloGlow == null) return;
            Vector3 screen = activityCamera.WorldToScreenPoint(ball.transform.position);
            Camera canvasCamera = haloCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : haloCanvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(haloCanvas.transform as RectTransform, screen, canvasCamera, out var local)) return;
            haloRoot.anchoredPosition = local;
            float radius = 92;
            if (view != null && ball.ProjectArea(activityCamera, haloCanvas.scaleFactor, out _, out var radii)) radius = Mathf.Max(58, radii.x);
            float progress = phase == Phase.AwaitingGrab ? Mathf.Clamp01(grabClock / Mathf.Max(.01f, grabDwellSeconds)) : 1f;
            haloGlow.rectTransform.sizeDelta = Vector2.one * radius * 2.34f;
            haloRing.rectTransform.sizeDelta = Vector2.one * radius * 2.0f;
            haloRing.color = new Color(1, .86f, .42f, Mathf.Lerp(.62f, .98f, progress));
            haloGlow.color = new Color(1, .75f, .28f, Mathf.Lerp(.18f, .56f, progress));
        }

        private void RestorePreview()
        {
            if (ball != null)
            {
                ball.transform.position = originalBallPosition;
                ball.transform.rotation = originalBallRotation;
                ball.transform.localScale = originalBallScale;
                ball.SetVisible(originalBallVisible);
                var collider = ball.GetComponent<Collider>();
                if (collider != null) collider.enabled = originalColliderEnabled;
            }
            SetContactShadowVisible(originalContactShadowVisible);
            if (contactShadowRenderer != null) contactShadowRenderer.SetPropertyBlock(null);
            if (ownsTail && animator != null) animator.SetBool(TailWag, false);
            if (haloRoot != null) Destroy(haloRoot.gameObject);
            if (ringTexture != null) Destroy(ringTexture);
            if (glowTexture != null) Destroy(glowTexture);
            if (glowSprite != null && glowSprite.texture != null && glowSprite.texture.hideFlags == HideFlags.HideAndDontSave) Destroy(glowSprite);
            if (ringSprite != null && ringSprite.texture != null && ringSprite.texture.hideFlags == HideFlags.HideAndDontSave) Destroy(ringSprite);
            Debug.Log("BALL_PAW_PASS_PREVIEW_FINISHED: restored ball, halo and TailWag ownership.");
            Destroy(gameObject);
        }

        private void OnDisable()
        {
            if (phase != Phase.Finished)
            {
                phase = Phase.Finished;
                RestorePreview();
            }
        }
    }
}
