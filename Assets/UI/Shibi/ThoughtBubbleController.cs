using System;
using UnityEngine;

namespace Petble.Communication
{
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasGroup))]
    [DefaultExecutionOrder(1000)]
    public sealed class ThoughtBubbleController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Canvas canvas;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Transform followTarget;
        [SerializeField] private RectTransform bubbleRect;
        [SerializeField] private UnityEngine.UI.Image pictogram;
        [SerializeField] private RectTransform[] thoughtDots = new RectTransform[3];
        [SerializeField] private Sprite defaultImage;
        [Header("Position and size")]
        [SerializeField] private Vector2 bubbleSize = new Vector2(340, 230);
        [SerializeField] private Vector2 screenOffset = new Vector2(110, 190);
        [SerializeField] private Vector3 worldOffset = new Vector3(0, 2, 0);
        [SerializeField, Min(0)] private float screenPadding = 24;
        [SerializeField, Min(80)] private float minimumScreenWidth = 220;
        [SerializeField, Range(.35f, .85f)] private float pictogramScale = .72f;
        [SerializeField] private Sprite compactPictogram;
        [SerializeField, Range(.45f, .55f)] private float compactPictogramScale = .5f;
        [SerializeField, Min(.01f)] private float positionSmoothTime = .18f;
        [Header("Presentation")]
        [SerializeField, Min(0)] private float displayDuration;
        [SerializeField, Min(.01f)] private float fadeInDuration = .32f;
        [SerializeField, Min(.01f)] private float fadeOutDuration = .25f;

        private CanvasGroup group;
        private RectTransform rootRect;
        private Vector2 velocity, lastCanvasSize;
        private bool requested, replacing, paused, snapNext = true, notifyWhenHidden, projectable;
        private Sprite pendingImage;
        private float remaining = -1;
        public event Action Hidden;
        public bool IsRequested => requested;
        public bool IsVisible => group != null && group.alpha > .001f && projectable;
        public float Opacity => group != null ? group.alpha : 0;
        public float RemainingDuration => remaining;
        public Sprite CurrentImage => pictogram != null ? pictogram.sprite : null;
        public RectTransform BubbleRect => bubbleRect;
        public Transform FollowTarget => followTarget;
        public Camera WorldCamera => worldCamera;
        public Rect SafeLocalRect { get; private set; }

        private void Awake() => CacheReferences();
        private void OnEnable()
        {
            CacheReferences();
            requested = replacing = notifyWhenHidden = false;
            snapNext = true;
            if (group != null) group.alpha = 0;
        }
        private void OnDisable()
        {
            bool wasActive = requested || (group != null && group.alpha > 0);
            requested = replacing = notifyWhenHidden = false;
            remaining = -1;
            if (group != null) group.alpha = 0;
            if (wasActive) Hidden?.Invoke();
        }
        private void OnValidate()
        {
            bubbleSize = new Vector2(Mathf.Max(80, bubbleSize.x), Mathf.Max(80, bubbleSize.y));
            positionSmoothTime = Mathf.Max(.01f, positionSmoothTime);
            snapNext = true;
        }
        private void CacheReferences()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (rootRect == null) rootRect = transform as RectTransform;
            if (canvas == null) canvas = GetComponentInParent<Canvas>();
            if (group != null) { group.interactable = false; group.blocksRaycasts = false; }
        }
        public void Configure(Canvas owner, Camera projectionCamera, Transform anchor)
        {
            canvas = owner; worldCamera = projectionCamera; followTarget = anchor;
            CacheReferences(); snapNext = true;
        }
        public void SetFollowTarget(Transform anchor) { followTarget = anchor; snapNext = true; }
        public void SetPaused(bool value) => paused = value;
        public bool Show(Sprite image = null, float duration = -1)
        {
            CacheReferences();
            Sprite resolved = image != null ? image : defaultImage;
            if (!isActiveAndEnabled || resolved == null || canvas == null || rootRect == null ||
                worldCamera == null || followTarget == null || pictogram == null || bubbleRect == null) return false;
            float seconds = duration < 0 ? displayDuration : duration;
            remaining = seconds > 0 ? seconds : -1;
            notifyWhenHidden = false;
            if (requested && group.alpha > .001f && pictogram.sprite != resolved)
            { pendingImage = resolved; replacing = true; }
            else
            { pictogram.sprite = resolved; pendingImage = null; replacing = false; }
            if (!requested) snapNext = true;
            requested = true;
            return true;
        }
        public bool ReplaceImage(Sprite image)
        {
            if (image == null || !requested) return false;
            float lifetime = remaining;
            bool success = Show(image, remaining > 0 ? remaining : 0);
            remaining = lifetime;
            return success;
        }
        public void Hide(bool immediately = false)
        {
            bool active = requested || replacing || (group != null && group.alpha > .001f);
            requested = replacing = false; pendingImage = null; remaining = -1;
            notifyWhenHidden = active;
            if (immediately && group != null)
            {
                group.alpha = 0; notifyWhenHidden = false;
                if (active) Hidden?.Invoke();
            }
        }
        private void LateUpdate()
        {
            if (group == null || (!requested && !replacing && group.alpha <= .001f && !notifyWhenHidden)) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            projectable = UpdateLayout(dt);
            if (requested && projectable && !paused && !replacing && group.alpha >= .999f && remaining > 0)
            {
                remaining -= Time.unscaledDeltaTime;
                if (remaining <= 0) Hide();
            }
            float target = requested && projectable && !replacing ? 1 : 0;
            float duration = target > group.alpha ? fadeInDuration : fadeOutDuration;
            group.alpha = projectable ? Mathf.MoveTowards(group.alpha, target, dt / Mathf.Max(.01f, duration)) : 0;
            if (replacing && group.alpha <= .001f)
            { pictogram.sprite = pendingImage; pendingImage = null; replacing = false; }
            if (!requested && group.alpha <= .001f && notifyWhenHidden)
            { notifyWhenHidden = false; Hidden?.Invoke(); }
        }
        private bool UpdateLayout(float dt)
        {
            if (canvas == null || rootRect == null || worldCamera == null || followTarget == null ||
                bubbleRect == null || pictogram == null || group == null) return false;
            Vector3 screen = worldCamera.WorldToScreenPoint(followTarget.position + worldOffset);
            if (screen.z <= worldCamera.nearClipPlane) return false;
            Rect safe = Screen.safeArea, cameraRect = worldCamera.pixelRect;
            safe = Rect.MinMaxRect(Mathf.Max(safe.xMin, cameraRect.xMin), Mathf.Max(safe.yMin, cameraRect.yMin),
                Mathf.Min(safe.xMax, cameraRect.xMax), Mathf.Min(safe.yMax, cameraRect.yMax));
            float factor = Mathf.Max(.001f, canvas.scaleFactor), margin = screenPadding * factor;
            if (safe.width <= margin * 2 + 1 || safe.height <= margin * 2 + 1) return false;
            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRect,
                new Vector2(safe.xMin + margin, safe.yMin + margin), uiCamera, out Vector2 min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRect,
                new Vector2(safe.xMax - margin, safe.yMax - margin), uiCamera, out Vector2 max);
            SafeLocalRect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRect, screen, uiCamera, out Vector2 anchor);
            float readabilityScale = Mathf.Max(1, minimumScreenWidth / (bubbleSize.x * factor));
            float fit = Mathf.Min(readabilityScale, Mathf.Min(SafeLocalRect.width / bubbleSize.x, SafeLocalRect.height / bubbleSize.y));
            Vector2 size = bubbleSize * fit;
            if (bubbleRect.sizeDelta != size) bubbleRect.sizeDelta = size;
            float imageScale = pictogram.sprite == compactPictogram ? compactPictogramScale : pictogramScale;
            float imageSize = Mathf.Min(size.x, size.y) * imageScale;
            pictogram.rectTransform.sizeDelta = new Vector2(imageSize, imageSize);
            Vector2 half = size * .5f;
            Vector2 desired = Clamp(anchor + screenOffset * fit, min + half, max - half);
            if (snapNext || lastCanvasSize != rootRect.rect.size)
            { bubbleRect.anchoredPosition = desired; velocity = Vector2.zero; snapNext = false; }
            else
                bubbleRect.anchoredPosition = Clamp(Vector2.SmoothDamp(bubbleRect.anchoredPosition, desired,
                    ref velocity, positionSmoothTime, Mathf.Infinity, dt), min + half, max - half);
            lastCanvasSize = rootRect.rect.size;
            Vector2 head = Clamp(anchor, min + Vector2.one * 6, max - Vector2.one * 6);
            Vector2 direction = head - bubbleRect.anchoredPosition;
            float ellipse = Mathf.Sqrt(direction.x * direction.x / (half.x * half.x) + direction.y * direction.y / (half.y * half.y));
            Vector2 connection = ellipse > .001f ? bubbleRect.anchoredPosition + direction / ellipse : head;
            float gap = Vector2.Distance(head, connection);
            for (int i = 0; i < thoughtDots.Length; i++)
            {
                if (thoughtDots[i] == null) continue;
                float diameter = (12 + i * 10) * fit;
                thoughtDots[i].sizeDelta = Vector2.one * diameter;
                Vector2 point = Vector2.Lerp(head, connection, (i + 1f) / (thoughtDots.Length + .4f));
                thoughtDots[i].anchoredPosition = Clamp(point, min + Vector2.one * diameter * .5f, max - Vector2.one * diameter * .5f);
                bool show = gap > 18 * fit;
                if (thoughtDots[i].gameObject.activeSelf != show) thoughtDots[i].gameObject.SetActive(show);
            }
            return true;
        }
        private static Vector2 Clamp(Vector2 value, Vector2 min, Vector2 max) =>
            new Vector2(Mathf.Clamp(value.x, min.x, max.x), Mathf.Clamp(value.y, min.y, max.y));
        [ContextMenu("Preview/Show configured image")]
        private void PreviewShow() { if (Application.isPlaying) Show(); }
        [ContextMenu("Preview/Hide")]
        private void PreviewHide() { if (Application.isPlaying) Hide(); }
    }
}
