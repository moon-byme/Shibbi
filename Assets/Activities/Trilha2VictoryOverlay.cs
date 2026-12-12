using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Petble.Activities
{
    /// <summary>One-shot residency victory presentation, kept inside the existing HUD canvas.</summary>
    public sealed class Trilha2VictoryOverlay : MonoBehaviour
    {
        private CanvasGroup group;
        private RectTransform banner;
        private readonly List<RectTransform> particles = new List<RectTransform>();
        private float time;
        private float duration;

        public void Initialize(Canvas canvas, TMP_FontAsset font, string title, string subtitle, Color accent)
        {
            transform.SetParent(canvas.transform, false);
            var root = (RectTransform)transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            // Warm wood/cream palette matches the room while retaining contrast
            // against the cool blue rug behind the overlay.
            var panel = CreateImage("AchievementBanner", root, new Color(.22f, .14f, .10f, .96f));
            banner = panel.rectTransform;
            banner.anchorMin = new Vector2(.5f, .5f);
            banner.anchorMax = new Vector2(.5f, .5f);
            banner.pivot = new Vector2(.5f, .5f);
            banner.sizeDelta = new Vector2(980f, 220f);

            var accentLine = CreateImage("AchievementAccent", banner, accent);
            accentLine.rectTransform.anchorMin = new Vector2(0f, 0f);
            accentLine.rectTransform.anchorMax = new Vector2(1f, 0f);
            accentLine.rectTransform.pivot = new Vector2(.5f, 0f);
            accentLine.rectTransform.sizeDelta = new Vector2(-22f, 8f);
            accentLine.rectTransform.anchoredPosition = new Vector2(0f, 12f);

            CreateText("AchievementTitle", banner, font, title, new Color(1f, .91f, .70f, 1f), 58f, new Vector2(0f, 12f), 78f);
            if (!string.IsNullOrWhiteSpace(subtitle))
                CreateText("AchievementSubtitle", banner, font, subtitle, accent, 26f, new Vector2(0f, -58f), 42f);

            for (int i = 0; i < 10; i++)
            {
                // Keep the procedural particles within the fallback font's
                // ASCII coverage; unsupported glyphs were producing Console
                // warnings after the victory overlay appeared.
                var particle = CreateText("AchievementParticle", root, font, i % 2 == 0 ? "+" : ".", i % 2 == 0 ? new Color(1f, .83f, .32f) : new Color(.70f, .90f, 1f), i % 2 == 0 ? 24f : 18f, Vector2.zero, 52f);
                particle.rectTransform.anchorMin = new Vector2(.5f, .76f);
                particle.rectTransform.anchorMax = new Vector2(.5f, .76f);
                particle.rectTransform.sizeDelta = new Vector2(52f, 52f);
                particles.Add(particle.rectTransform);
            }
            duration = 3.1f;
        }

        private void Update()
        {
            if (group == null) return;
            time += Time.unscaledDeltaTime;
            float fadeIn = Mathf.Clamp01(time / .28f);
            float fadeOut = Mathf.Clamp01((duration - time) / .55f);
            group.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Min(fadeIn, fadeOut));
            float enter = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / .85f));
            float overshoot = Mathf.Sin(Mathf.Clamp01(time / 1.05f) * Mathf.PI) * .06f;
            banner.localScale = Vector3.one * Mathf.Lerp(.22f, 1.0f + overshoot, enter);
            for (int i = 0; i < particles.Count; i++)
            {
                float angle = i / (float)particles.Count * Mathf.PI * 2f + time * (i % 2 == 0 ? .55f : -.42f);
                float radius = 345f + 16f * Mathf.Sin(time * 1.7f + i);
                particles[i].anchoredPosition = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * 120f);
                particles[i].localScale = Vector3.one * (.72f + .22f * Mathf.Sin(time * 2.2f + i));
            }
            if (time >= duration) Destroy(gameObject);
        }

        private static Image CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, TMP_FontAsset font, string value, Color color, float size, Vector2 position, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.color = color;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(0f, .5f);
            rect.anchorMax = new Vector2(1f, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(-26f, height);
            return text;
        }
    }
}
