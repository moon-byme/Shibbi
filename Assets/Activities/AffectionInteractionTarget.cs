using UnityEngine;
using UnityEngine.UI;
using Petble.Interaction;

namespace Petble.Activities
{
    /// <summary>Wide, head-centered dwell target used by the residency affection activity.</summary>
    public sealed class AffectionInteractionTarget : MonoBehaviour, IDwellTarget
    {
        private Canvas canvas;
        private Camera projectionCamera;
        private Transform anchor;
        private Image halo;
        private Image hand;
        private bool visible;
        private float motionClock;
        private readonly Vector2 targetRadii = new Vector2(112, 78);

        public bool Available => isActiveAndEnabled && visible && halo != null && halo.enabled;

        public void Configure(Canvas owner, Camera camera, Transform head, Sprite haloSprite)
        {
            canvas = owner;
            projectionCamera = camera;
            anchor = head;
            if (canvas == null || haloSprite == null) return;
            var go = new GameObject("AffectionHeadHalo", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            halo = go.GetComponent<Image>();
            halo.sprite = haloSprite;
            halo.preserveAspect = true;
            halo.raycastTarget = false;
            halo.color = new Color(1f, .76f, .32f, .85f);
            halo.rectTransform.sizeDelta = targetRadii * 2f;
            halo.enabled = false;
            go.transform.SetAsFirstSibling();

            var handSprite = Resources.Load<Sprite>("GivePaw/OpenPalm");
            if (handSprite != null)
            {
                var handObject = new GameObject("AffectionOpenPalm", typeof(RectTransform), typeof(Image));
                handObject.transform.SetParent(canvas.transform, false);
                hand = handObject.GetComponent<Image>();
                hand.sprite = handSprite;
                hand.preserveAspect = true;
                hand.raycastTarget = false;
                hand.rectTransform.sizeDelta = new Vector2(99f, 57f);
                hand.color = new Color(1f, 1f, 1f, .9f);
                hand.enabled = false;
                handObject.transform.SetAsLastSibling();
            }
        }

        public void SetVisible(bool value)
        {
            visible = value;
            if (halo != null) halo.enabled = value;
            if (hand != null) hand.enabled = value;
            if (value) motionClock = 0f;
        }

        private void LateUpdate()
        {
            if (!Available || anchor == null || projectionCamera == null || canvas == null) return;
            Vector3 screen = projectionCamera.WorldToScreenPoint(anchor.position + Vector3.up * .25f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas.transform as RectTransform, screen, null, out Vector2 local);
            halo.rectTransform.anchoredPosition = local;
            if (hand != null)
            {
                motionClock += Time.unscaledDeltaTime;
                float approach = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(motionClock * .72f, 1f));
                hand.rectTransform.anchoredPosition = local + new Vector2(-74f + approach * 18f, -24f + approach * 10f);
                float pulse = .86f + .08f * Mathf.Sin(motionClock * Mathf.PI * 1.44f);
                hand.rectTransform.localScale = Vector3.one * pulse;
            }
        }

        public bool ProjectArea(Camera camera, float scale, out Vector2 center, out Vector2 radii)
        {
            center = radii = Vector2.zero;
            if (!Available || anchor == null || camera == null) return false;
            Vector3 screen = camera.WorldToScreenPoint(anchor.position + Vector3.up * .25f);
            if (screen.z <= camera.nearClipPlane) return false;
            center = screen;
            radii = targetRadii * scale;
            Rect safe = Screen.safeArea;
            return center.x - radii.x >= safe.xMin && center.x + radii.x <= safe.xMax &&
                center.y - radii.y >= safe.yMin && center.y + radii.y <= safe.yMax &&
                camera.pixelRect.Contains(center);
        }

        private void OnDestroy()
        {
            if (halo != null) Destroy(halo.gameObject);
            if (hand != null) Destroy(hand.gameObject);
        }
    }
}
