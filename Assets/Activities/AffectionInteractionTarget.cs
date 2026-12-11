using UnityEngine;
using UnityEngine.UI;
using Petble.Interaction;

namespace Petble.Activities
{
    /// <summary>Residency affection target based on the validated Shibbi PR presentation.</summary>
    public sealed class AffectionInteractionTarget : MonoBehaviour, IDwellTarget
    {
        private Canvas canvas;
        private Camera projectionCamera;
        private Transform anchor;
        private Image glow;
        private Image halo;
        private Image hand;
        private Texture2D ringTexture;
        private Sprite ringSprite;
        private bool visible;
        private bool reactionActive;
        private float motionClock;
        private readonly Vector2 targetRadii = new Vector2(90f, 66f);
        private readonly Vector2 visualRadii = new Vector2(34f, 14f);
        private readonly Vector2 headOffset = new Vector2(8f, 28f);

        public bool Available => isActiveAndEnabled && visible && halo != null && halo.enabled;

        public void Configure(Canvas owner, Camera camera, Transform head, Sprite unusedHaloSprite)
        {
            canvas = owner;
            projectionCamera = camera;
            anchor = head;
            if (canvas == null || projectionCamera == null || anchor == null) return;

            ringSprite = CreateRing();
            glow = CreateRingImage("AffectionGlow", visualRadii * 2f, new Color(1f, .75f, .28f, .14f));
            halo = CreateRingImage("AffectionHalo", visualRadii * 2f, new Color(1f, .77f, .32f, .9f));
            glow.transform.SetAsFirstSibling();
            halo.transform.SetAsFirstSibling();

            var handSprite = Resources.Load<Sprite>("Affection/PettingHand");
            if (handSprite != null)
            {
                var handObject = new GameObject("AffectionPettingHand", typeof(RectTransform), typeof(Image));
                handObject.transform.SetParent(canvas.transform, false);
                hand = handObject.GetComponent<Image>();
                hand.sprite = handSprite;
                hand.preserveAspect = true;
                hand.raycastTarget = false;
                hand.rectTransform.sizeDelta = new Vector2(99f, 57f);
                hand.rectTransform.pivot = new Vector2(.9f, .5f);
                hand.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 18f);
                hand.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                hand.color = Color.white;
                hand.enabled = false;
                handObject.transform.SetAsLastSibling();
            }
            SetVisible(false);
        }

        public void SetVisible(bool value)
        {
            visible = value;
            reactionActive = false;
            if (glow != null) glow.enabled = value;
            if (halo != null) halo.enabled = value;
            if (hand != null) hand.enabled = false;
            if (value) motionClock = 0f;
        }

        public void BeginReaction()
        {
            visible = false;
            reactionActive = hand != null;
            motionClock = 0f;
            if (glow != null) glow.enabled = false;
            if (halo != null) halo.enabled = false;
            if (hand != null) hand.enabled = reactionActive;
        }

        private void LateUpdate()
        {
            if (reactionActive)
            {
                UpdateReactionHand();
                return;
            }
            if (!Available || !ProjectArea(projectionCamera, 1f, out Vector2 center, out _)) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, center, null, out Vector2 local);
            glow.rectTransform.anchoredPosition = halo.rectTransform.anchoredPosition = local;
            float breath = (1f - Mathf.Cos(motionClock * Mathf.PI * 2f / 3.2f)) * .5f;
            glow.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.3f, 1.13f, breath);
            halo.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.15f, 1.02f, breath);
        }

        private void UpdateReactionHand()
        {
            if (hand == null || anchor == null || projectionCamera == null || canvas == null) return;
            motionClock += Time.unscaledDeltaTime;
            Vector3 screen = projectionCamera.WorldToScreenPoint(anchor.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, screen, null, out Vector2 local);
            Vector2 contact = local + new Vector2(4f, 24f);
            float approach = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(motionClock / .45f));
            float stroke = Mathf.Sin(Mathf.Max(0f, motionClock - .45f) * Mathf.PI * 2f / 1.4f) * 7f * approach;
            hand.rectTransform.anchoredPosition = Vector2.Lerp(local + new Vector2(-92f, 34f), contact + Vector2.up * stroke, approach);
            hand.rectTransform.localScale = new Vector3(-1f, 1f, 1f) * (.94f + .06f * Mathf.Sin(motionClock * Mathf.PI * 1.4f));
            if (motionClock >= 1.7f)
            {
                reactionActive = false;
                hand.enabled = false;
            }
        }

        public bool ProjectArea(Camera camera, float scale, out Vector2 center, out Vector2 radii)
        {
            center = radii = Vector2.zero;
            if (!Available || anchor == null || camera == null) return false;
            Vector3 screen = camera.WorldToScreenPoint(anchor.position);
            if (screen.z <= camera.nearClipPlane || !camera.pixelRect.Contains(screen)) return false;
            radii = targetRadii * scale;
            center = (Vector2)screen + headOffset * scale;
            Rect safe = Screen.safeArea;
            center = new Vector2(Mathf.Clamp(center.x, safe.xMin + radii.x, safe.xMax - radii.x),
                Mathf.Clamp(center.y, safe.yMin + radii.y, safe.yMax - radii.y));
            return true;
        }

        private Image CreateRingImage(string name, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            var image = go.GetComponent<Image>();
            image.sprite = ringSprite;
            image.color = color;
            image.rectTransform.sizeDelta = size;
            image.raycastTarget = false;
            image.enabled = false;
            return image;
        }

        private Sprite CreateRing()
        {
            const int size = 256;
            ringTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Affection soft ring",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float radius = new Vector2((x - 127.5f) / 128f, (y - 127.5f) / 128f).magnitude;
                float distance = Mathf.Abs(radius - .86f);
                float alpha = Mathf.Exp(-Mathf.Pow(distance / .035f, 2f));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            ringTexture.SetPixels32(pixels);
            ringTexture.Apply(false, true);
            return Sprite.Create(ringTexture, new Rect(0f, 0f, size, size), Vector2.one * .5f);
        }

        private void OnDestroy()
        {
            if (glow != null) Destroy(glow.gameObject);
            if (halo != null) Destroy(halo.gameObject);
            if (hand != null) Destroy(hand.gameObject);
            if (ringSprite != null) Destroy(ringSprite);
            if (ringTexture != null) Destroy(ringTexture);
        }
    }
}
