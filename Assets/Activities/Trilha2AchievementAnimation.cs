using System;
using UnityEngine;
using UnityEngine.UI;

namespace Petble.Activities
{
    /// <summary>Procedural one-shot celebration on the existing progress bar.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class Trilha2AchievementAnimation : MonoBehaviour
    {
        [SerializeField, Min(.2f)] private float sweepSeconds = 1.35f;
        [SerializeField, Min(0f)] private float contractionSeconds = .18f;
        [SerializeField, Min(0f)] private float highlightSeconds = .5f;
        private Image image;
        private Outline outline;
        private RectMask2D beamMask;
        private Image beamA;
        private Image beamB;
        private Sprite baseSprite;
        private Color completedColor;
        private float elapsed;
        private bool playing;

        public bool IsPlaying => playing;
        public event Action Completed;

        private void Awake()
        {
            image = GetComponent<Image>();
            // Clear a stale material left by the removed sprite-sheet shader during a hot reload.
            if (image != null && image.material != null && image.material.shader == null)
                image.material = null;
        }

        public void PlayOnce(Sprite finalSprite, Color green)
        {
            if (playing || image == null) return;
            baseSprite = finalSprite;
            completedColor = green;
            elapsed = 0f;
            playing = true;
            image.sprite = finalSprite;
            image.color = green;
            CreateBeams();
            outline = image.gameObject.GetComponent<Outline>() ?? image.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.white;
            outline.effectDistance = new Vector2(2f, 2f);
            outline.enabled = false;
        }

        public void ResetToBase(Sprite sprite, Color color)
        {
            playing = false;
            if (beamA != null) Destroy(beamA.gameObject);
            if (beamB != null) Destroy(beamB.gameObject);
            beamA = beamB = null;
            if (beamMask != null) Destroy(beamMask);
            beamMask = null;
            if (outline != null) outline.enabled = false;
            if (image != null)
            {
                if (image.material != null && image.material.shader == null)
                    image.material = null;
                image.sprite = sprite;
                image.color = color;
                image.rectTransform.localScale = Vector3.one;
            }
        }

        private void CreateBeams()
        {
            beamMask = image.gameObject.GetComponent<RectMask2D>() ?? image.gameObject.AddComponent<RectMask2D>();
            beamA = CreateBeam("AchievementBeamA", 10f);
            beamB = CreateBeam("AchievementBeamB", -10f);
        }

        private Image CreateBeam(string name, float angle)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(image.transform, false);
            var beam = go.GetComponent<Image>();
            beam.color = new Color(1f, 1f, 1f, .92f);
            beam.raycastTarget = false;
            var rect = beam.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(13f, Mathf.Max(4f, image.rectTransform.rect.height * .72f));
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
            return beam;
        }

        private void Update()
        {
            if (!playing || image == null) return;
            elapsed += Time.unscaledDeltaTime;
            float sweepEnd = sweepSeconds;
            float contractionEnd = sweepEnd + contractionSeconds;
            float highlightEnd = contractionEnd + highlightSeconds;
            float width = image.rectTransform.rect.width;
            float progress = Mathf.Clamp01(elapsed / sweepEnd);
            if (beamA != null) beamA.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-width * .58f, width * .58f, progress), 0f);
            if (beamB != null) beamB.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-width * .7f, width * .7f, progress), 0f);

            float scale = 1f;
            if (elapsed >= sweepEnd && elapsed < contractionEnd && contractionSeconds > 0f)
            {
                float t = Mathf.SmoothStep(0f, 1f, (elapsed - sweepEnd) / contractionSeconds);
                scale = Mathf.Lerp(1f, .94f, t < .5f ? t * 2f : (1f - t) * 2f);
            }
            image.rectTransform.localScale = Vector3.one * scale;
            if (outline != null)
            {
                outline.enabled = elapsed >= contractionEnd && elapsed < highlightEnd;
                if (outline.enabled)
                {
                    float glow = Mathf.Lerp(1f, .25f, Mathf.Clamp01((elapsed - (highlightEnd - .18f)) / .18f));
                    outline.effectColor = new Color(1f, 1f, 1f, glow);
                }
            }

            if (elapsed < highlightEnd) return;
            ResetToBase(baseSprite, completedColor);
            Completed?.Invoke();
        }
    }
}
