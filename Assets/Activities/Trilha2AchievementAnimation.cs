using UnityEngine;
using UnityEngine.UI;

namespace Petble.Activities
{
    /// <summary>
    /// Plays the Trilha 2 achievement animation on the existing progress Image.
    /// The effect is one-shot and never creates a second visible progress bar.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class Trilha2AchievementAnimation : MonoBehaviour
    {
        [SerializeField] private RuntimeAnimatorController achievementController;
        [SerializeField, Min(.01f)] private float frameRate = 24f;
        [SerializeField, Min(0f)] private float contractionSeconds = .18f;
        [SerializeField, Min(0f)] private float highlightSeconds = .5f;

        private Image image;
        private Animator animator;
        private Sprite baseSprite;
        private Color completedColor;
        private Sprite[] frames;
        private float elapsed;
        private bool playing;
        private bool usingAnimator;
        private Material colorKeyMaterial;

        public bool IsPlaying => playing;

        private void Awake()
        {
            image = GetComponent<Image>();
            animator = GetComponent<Animator>();
            frames = Resources.LoadAll<Sprite>("Trilha2/progression-achievement");
            if (achievementController == null)
                achievementController = Resources.Load<RuntimeAnimatorController>("Trilha2/ProgressionAchievement");
            var colorKeyShader = Shader.Find("UI/Trilha2AchievementColorKey");
            if (colorKeyShader != null)
            {
                colorKeyMaterial = new Material(colorKeyShader) { hideFlags = HideFlags.HideAndDontSave };
                image.material = colorKeyMaterial;
            }
        }

        private void OnDestroy()
        {
            if (colorKeyMaterial != null) Destroy(colorKeyMaterial);
        }

        public void PlayOnce(Sprite finalSprite, Color green)
        {
            if (playing || image == null)
                return;

            baseSprite = finalSprite;
            completedColor = green;
            elapsed = 0f;
            playing = true;
            usingAnimator = achievementController != null && frames != null && frames.Length > 0;

            if (usingAnimator)
            {
                if (animator == null)
                    animator = gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController = achievementController;
                animator.speed = 1f;
                animator.enabled = true;
                animator.Play("ProgressionAchievement", 0, 0f);
            }
            else if (frames != null && frames.Length > 0)
            {
                image.sprite = frames[0];
            }
        }

        public void ResetToBase(Sprite sprite, Color color)
        {
            playing = false;
            usingAnimator = false;
            if (animator != null)
                animator.enabled = false;
            if (image != null)
            {
                image.sprite = sprite;
                image.color = color;
                image.rectTransform.localScale = Vector3.one;
            }
        }

        private void Update()
        {
            if (!playing || image == null)
                return;

            elapsed += Time.unscaledDeltaTime;
            float frameDuration = frames != null && frames.Length > 0 ? frames.Length / frameRate : 1.5f;
            float totalDuration = frameDuration + contractionSeconds + highlightSeconds;

            if (!usingAnimator && frames != null && frames.Length > 0)
            {
                int frame = Mathf.Min(frames.Length - 1, Mathf.FloorToInt(elapsed * frameRate));
                image.sprite = frames[frame];
            }

            float contractionStart = frameDuration;
            float contractionEnd = contractionStart + contractionSeconds;
            float highlightEnd = contractionEnd + highlightSeconds;
            float scale = 1f;
            if (elapsed >= contractionStart && elapsed < contractionEnd && contractionSeconds > 0f)
            {
                float t = Mathf.SmoothStep(0f, 1f, (elapsed - contractionStart) / contractionSeconds);
                scale = Mathf.Lerp(1f, .94f, t < .5f ? t * 2f : (1f - t) * 2f);
            }
            image.rectTransform.localScale = Vector3.one * scale;

            float highlight = elapsed < frameDuration ? Mathf.Clamp01(elapsed / .22f) : 1f;
            if (elapsed > highlightEnd - .22f)
                highlight *= 1f - Mathf.Clamp01((elapsed - (highlightEnd - .22f)) / .22f);
            image.color = Color.Lerp(completedColor, Color.white, Mathf.SmoothStep(0f, 1f, highlight));

            if (elapsed < totalDuration)
                return;

            playing = false;
            usingAnimator = false;
            if (animator != null)
                animator.enabled = false;
            image.sprite = baseSprite;
            image.color = completedColor;
            image.rectTransform.localScale = Vector3.one;
        }
    }
}
