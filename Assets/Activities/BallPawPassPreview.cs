using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Petble.Interaction;

namespace Petble.Activities
{
    // Runtime-only visual prototype. It previews the proposed ball carry, launch
    // and Shibi response without changing BallActivity, scoring or the scene.
    [DisallowMultipleComponent]
    public sealed class BallPawPassPreview : MonoBehaviour
    {
        private const string PreviewScenePath = "Assets/Scenes/SampleScene.unity";
        private enum Phase { AwaitingGrab, Carrying, Launching, Receiving, Passing, Releasing, Finished }

        [SerializeField, Min(.2f)] private float grabDwellSeconds = 1f;
        [SerializeField, Min(.2f)] private float launchDwellSeconds = .75f;
        [SerializeField, Min(.2f)] private float launchSeconds = .7f;
        [SerializeField, Min(.2f)] private float receivingSeconds = .65f;
        [SerializeField, Min(.4f)] private float passingSeconds = 3.2f;
        [SerializeField, Min(.2f)] private float releaseSeconds = .7f;
        [SerializeField, Min(.1f)] private float handHeightOffset = 4.2f;
        [SerializeField, Min(.1f)] private float towardCameraOffset = 2.2f;
        [SerializeField, Min(.1f)] private float launchArcHeight = 2.1f;
        [SerializeField, Min(.1f)] private float passArcHeight = 1.4f;
        [SerializeField, Min(40f)] private float launchRadiusPixels = 180f;

        private BallInteractionTarget ball;
        private RestInterfaceView view;
        private PointerInputRouter pointer;
        private Animator animator;
        private Camera activityCamera;
        private Transform head, chest;
        private Transform leftShoulder, leftElbow, leftWrist, leftHand;
        private Transform rightShoulder, rightElbow, rightWrist, rightHand;
        private Transform[] drivenJoints;
        private Quaternion[] previousRotations;

        private Image haloGlow;
        private Image haloRing;
        private RectTransform haloRoot;
        private Canvas haloCanvas;
        private Texture2D ringTexture;
        private Sprite ringSprite;
        private Sprite glowSprite;
        private Vector3 originalBallPosition;
        private Quaternion originalBallRotation;
        private Vector3 originalBallScale;
        private bool originalBallVisible;
        private bool originalColliderEnabled;
        private Renderer contactShadowRenderer;
        private MaterialPropertyBlock contactShadowPropertyBlock;
        private string contactShadowColorProperty;
        private bool originalContactShadowVisible;
        private bool ownsTail;
        private bool poseApplied;
        private bool haloVisible;
        private float clock;
        private float grabClock;
        private float launchClock;
        private Vector3 launchStartPosition;
        private Phase phase;

        private static readonly int TailWag = Animator.StringToHash("TailWag");

        public bool IsRunning => phase != Phase.Finished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStartInSampleScene()
        {
            if (!Application.isEditor || SceneManager.GetActiveScene().path != PreviewScenePath) return;
            if (FindAnyObjectByType<BallPawPassPreview>() != null) return;

            var activity = FindAnyObjectByType<BallActivity>();
            if (activity != null && activity.IsActive) return;

            Create();
            Debug.Log("BALL_PAW_PASS_PREVIEW_AUTO_STARTED: SampleScene Play Mode preview is ready for review.");
        }

        public static BallPawPassPreview Create()
        {
            var preview = new GameObject("BallPawPassPreview").AddComponent<BallPawPassPreview>();
            preview.StartPreview();
            return preview;
        }

        private void StartPreview()
        {
            ball = FindAnyObjectByType<BallInteractionTarget>();
            view = FindAnyObjectByType<RestInterfaceView>();
            pointer = view != null ? view.Pointer : FindAnyObjectByType<PointerInputRouter>();
            var pose = FindAnyObjectByType<RestPoseController>();
            animator = pose != null ? pose.Animator : null;
            activityCamera = view != null ? view.ActivityCamera : Camera.main;
            if (activityCamera == null) activityCamera = Camera.main;

            if (ball == null || animator == null || activityCamera == null || pointer == null)
            {
                Debug.LogError("BALL_PAW_PASS_PREVIEW_UNAVAILABLE: missing ball, animator, camera or pointer.");
                phase = Phase.Finished;
                return;
            }

            ResolveJoints();
            if (head == null || chest == null || rightHand == null || leftHand == null)
            {
                Debug.LogError("BALL_PAW_PASS_PREVIEW_UNAVAILABLE: Shibi body or front paw bones were not found.");
                phase = Phase.Finished;
                return;
            }

            originalBallPosition = ball.transform.position;
            originalBallRotation = ball.transform.rotation;
            originalBallScale = ball.transform.localScale;
            originalBallVisible = ball.Available;
            var collider = ball.GetComponent<Collider>();
            originalColliderEnabled = collider != null && collider.enabled;
            CacheAndLightenContactShadow();

            ball.SetVisible(true);
            if (collider != null) collider.enabled = false;
            ownsTail = !animator.GetBool(TailWag);
            if (ownsTail) animator.SetBool(TailWag, true);
            CreateApprovedHalo();
            phase = Phase.AwaitingGrab;
            clock = grabClock = launchClock = 0;
            Debug.Log("BALL_PAW_PASS_PREVIEW_STARTED: halo, paw carry and Shibi animation prototype; production BallActivity is unchanged.");
        }

        private void Update()
        {
            if (phase == Phase.Finished) return;
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
            clock += dt;

            switch (phase)
            {
                case Phase.AwaitingGrab:
                    UpdateGrab(dt);
                    break;
                case Phase.Carrying:
                    UpdateCarry(dt);
                    break;
                case Phase.Launching:
                    if (clock >= launchSeconds) { phase = Phase.Receiving; clock = 0; }
                    break;
                case Phase.Receiving:
                    if (clock >= receivingSeconds) { phase = Phase.Passing; clock = 0; }
                    break;
                case Phase.Passing:
                    if (clock >= passingSeconds) { phase = Phase.Releasing; clock = 0; }
                    break;
                case Phase.Releasing:
                    if (clock >= releaseSeconds) { phase = Phase.Finished; RestorePreview(); }
                    break;
            }
        }

        private void UpdateGrab(float dt)
        {
            if (!ReadPointer(out var screen) || !IsInsideBall(screen))
            {
                grabClock = 0;
                return;
            }

            grabClock += dt;
            if (grabClock >= grabDwellSeconds)
            {
                phase = Phase.Carrying;
                clock = 0;
                grabClock = 0;
                if (contactShadowRenderer != null) contactShadowRenderer.enabled = false;
                Debug.Log("BALL_PAW_PASS_PREVIEW_CARRYING: the approved halo is now attached to the virtual paw and ball.");
            }
        }

        private void UpdateCarry(float dt)
        {
            if (!ReadPointer(out var screen))
            {
                launchClock = 0;
                return;
            }

            if (IsInsideLaunchTarget(screen)) launchClock += dt;
            else launchClock = 0;

            if (launchClock >= launchDwellSeconds)
            {
                launchStartPosition = ball.transform.position;
                phase = Phase.Launching;
                clock = launchClock = 0;
                Debug.Log("BALL_PAW_PASS_PREVIEW_LAUNCHING: launch confirmed by dwell over Shibi.");
            }
        }

        private void LateUpdate()
        {
            if (phase == Phase.Finished || ball == null) return;

            RestorePose();
            ApplyShibiPose();
            UpdateBallPose();
            UpdateHalo();
        }

        private void UpdateBallPose()
        {
            Vector3 right = BallAnchor(rightHand);
            Vector3 left = BallAnchor(leftHand);
            Vector3 receive = ReceiveAnchor();

            switch (phase)
            {
                case Phase.AwaitingGrab:
                    ball.transform.position = originalBallPosition;
                    break;
                case Phase.Carrying:
                    if (ReadPointer(out var screen))
                        ball.transform.position = PointerWorld(screen);
                    break;
                case Phase.Launching:
                    MoveAlongArc(launchStartPosition, receive, clock / Mathf.Max(.01f, launchSeconds), launchArcHeight);
                    break;
                case Phase.Receiving:
                    ball.transform.position = right;
                    break;
                case Phase.Passing:
                    float t = Mathf.Clamp01(clock / Mathf.Max(.01f, passingSeconds));
                    float position = t * 4f;
                    int segment = Mathf.Min(3, Mathf.FloorToInt(position));
                    float segmentT = Smooth01(position - segment);
                    Vector3 start = (segment & 1) == 0 ? right : left;
                    Vector3 end = (segment & 1) == 0 ? left : right;
                    ball.transform.position = Vector3.Lerp(start, end, segmentT) +
                        Vector3.up * (Mathf.Sin(segmentT * Mathf.PI) * passArcHeight);
                    break;
                case Phase.Releasing:
                    ball.transform.position = Vector3.Lerp(right, originalBallPosition,
                        Smooth01(clock / Mathf.Max(.01f, releaseSeconds)));
                    break;
            }

            if (phase != Phase.AwaitingGrab) ball.transform.rotation = originalBallRotation * Quaternion.Euler(0, clock * 70f, 0);
        }

        private void MoveAlongArc(Vector3 start, Vector3 end, float progress, float height)
        {
            float t = Smooth01(progress);
            ball.transform.position = Vector3.Lerp(start, end, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * height);
        }

        private Vector3 PointerWorld(Vector2 screen)
        {
            float depth = Vector3.Dot(originalBallPosition - activityCamera.transform.position, activityCamera.transform.forward);
            return activityCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, Mathf.Max(.1f, depth)));
        }

        private Vector3 BallAnchor(Transform hand)
        {
            Vector3 towardCamera = -activityCamera.transform.forward;
            return hand.position + Vector3.up * handHeightOffset + towardCamera * towardCameraOffset;
        }

        private Vector3 ReceiveAnchor()
        {
            Vector3 towardCamera = -activityCamera.transform.forward;
            return chest.position + Vector3.up * 1.8f + towardCamera * 5.2f;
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

        private bool IsInsideLaunchTarget(Vector2 screen)
        {
            Vector2 target = activityCamera.WorldToScreenPoint(head.position);
            Vector2 delta = screen - target;
            float radius = Mathf.Max(launchRadiusPixels, ball.VisualDiameter * 10f);
            return delta.sqrMagnitude <= radius * radius;
        }

        private void ApplyShibiPose()
        {
            float reaction = phase == Phase.Launching ? Smooth01(clock / Mathf.Max(.01f, launchSeconds)) :
                phase == Phase.Receiving ? 1f : phase == Phase.Passing || phase == Phase.Releasing ? .82f : 0;
            float leftWeight = phase == Phase.Passing
                ? Mathf.Clamp01(.5f + .5f * Mathf.Sin(clock / Mathf.Max(.01f, passingSeconds) * Mathf.PI * 4f))
                : phase == Phase.Receiving ? 1f : reaction;
            float rightWeight = phase == Phase.Passing ? 1f - leftWeight : reaction;

            Apply(chest, Quaternion.Euler(-14f * reaction, 0, 0));
            Apply(head, Quaternion.Euler(-18f * reaction, 0, 0));
            Apply(leftShoulder, Quaternion.Euler(-32f * leftWeight, 0, -18f * leftWeight));
            Apply(leftElbow, Quaternion.Euler(-30f * leftWeight, 0, 12f * leftWeight));
            Apply(leftWrist, Quaternion.Euler(-24f * leftWeight, 0, 0));
            Apply(leftHand, Quaternion.Euler(-18f * leftWeight, 0, 0));
            Apply(rightShoulder, Quaternion.Euler(-32f * rightWeight, 0, 18f * rightWeight));
            Apply(rightElbow, Quaternion.Euler(-30f * rightWeight, 0, -12f * rightWeight));
            Apply(rightWrist, Quaternion.Euler(-24f * rightWeight, 0, 0));
            Apply(rightHand, Quaternion.Euler(-18f * rightWeight, 0, 0));
        }

        private void Apply(Transform joint, Quaternion offset)
        {
            if (joint == null) return;
            for (int i = 0; i < drivenJoints.Length; i++)
                if (drivenJoints[i] == joint) previousRotations[i] = joint.localRotation;
            joint.localRotation *= offset;
            poseApplied = true;
        }

        private void RestorePose()
        {
            if (!poseApplied || drivenJoints == null) return;
            for (int i = 0; i < drivenJoints.Length; i++)
                if (drivenJoints[i] != null) drivenJoints[i].localRotation = previousRotations[i];
            poseApplied = false;
        }

        private void ResolveJoints()
        {
            foreach (var joint in animator.GetComponentsInChildren<Transform>(true))
            {
                switch (joint.name)
                {
                    case "head_jnt.40": head = joint; break;
                    case "chest_jnt.37": chest = joint; break;
                    case "L_shoulder_jnt.105": leftShoulder = joint; break;
                    case "L_elbow_jnt.106": leftElbow = joint; break;
                    case "L_wrist_jnt.107": leftWrist = joint; break;
                    case "L_hand_jnt.108": leftHand = joint; break;
                    case "R_shoulder_jnt.115": rightShoulder = joint; break;
                    case "R_elbow_jnt.116": rightElbow = joint; break;
                    case "R_wrist_jnt.117": rightWrist = joint; break;
                    case "R_hand_jnt.118": rightHand = joint; break;
                }
            }
            drivenJoints = new[] { chest, head, leftShoulder, leftElbow, leftWrist, leftHand,
                rightShoulder, rightElbow, rightWrist, rightHand };
            previousRotations = new Quaternion[drivenJoints.Length];
        }

        private void CreateApprovedHalo()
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
            ringSprite.name = "Ball preview approved halo ring";

            var glowTexture = new Texture2D(256, 256, TextureFormat.RGBA32, false)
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
            glowSprite.name = "Ball preview approved halo glow";

            haloCanvas = view.ActivityCanvas;
            haloRoot = new GameObject("BallPreviewApprovedHalo", typeof(RectTransform)).GetComponent<RectTransform>();
            haloRoot.SetParent(haloCanvas.transform, false);
            haloRoot.SetAsFirstSibling();
            haloGlow = new GameObject("Glow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            haloGlow.transform.SetParent(haloRoot, false);
            haloGlow.rectTransform.anchorMin = haloGlow.rectTransform.anchorMax = new Vector2(.5f, .5f);
            haloGlow.rectTransform.sizeDelta = Vector2.one * 120;
            haloGlow.sprite = glowSprite;
            haloGlow.raycastTarget = false;
            haloGlow.color = new Color(1, .75f, .28f, .52f);
            haloRing = new GameObject("Ring", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            haloRing.transform.SetParent(haloRoot, false);
            haloRing.rectTransform.anchorMin = haloRing.rectTransform.anchorMax = new Vector2(.5f, .5f);
            haloRing.rectTransform.sizeDelta = Vector2.one * 100;
            haloRing.sprite = ringSprite;
            haloRing.raycastTarget = false;
            haloRing.color = new Color(1, .86f, .42f, .95f);
            haloVisible = true;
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
            if (phase != Phase.Finished || ball == null) return;
            RestorePose();
            ball.transform.position = originalBallPosition;
            ball.transform.rotation = originalBallRotation;
            ball.transform.localScale = originalBallScale;
            ball.SetVisible(originalBallVisible);
            if (contactShadowRenderer != null)
            {
                contactShadowRenderer.SetPropertyBlock(null);
                contactShadowRenderer.enabled = originalContactShadowVisible;
            }
            var collider = ball.GetComponent<Collider>();
            if (collider != null) collider.enabled = originalColliderEnabled;
            if (ownsTail && animator != null) animator.SetBool(TailWag, false);
            if (haloRoot != null) Destroy(haloRoot.gameObject);
            if (ringSprite != null) Destroy(ringSprite);
            if (glowSprite != null) Destroy(glowSprite);
            if (ringTexture != null) Destroy(ringTexture);
            Debug.Log("BALL_PAW_PASS_PREVIEW_FINISHED: restored ball, halo, paw pose and tail ownership.");
            Destroy(gameObject);
        }

        private static float Smooth01(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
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
