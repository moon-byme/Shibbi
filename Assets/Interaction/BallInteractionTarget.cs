using UnityEngine;
namespace Petble.Interaction
{
    [DisallowMultipleComponent]
    public sealed class BallInteractionTarget : MonoBehaviour, IDwellTarget
    {
        [SerializeField] private Transform visual;
        [SerializeField] private Renderer visualRenderer;
        [SerializeField] private Renderer contactShadowRenderer;
        [SerializeField, Min(.1f)] private float visualDiameter=7;
        [SerializeField, Min(.01f)] private float visualSourceDiameter=1;
        [SerializeField, Min(16)] private float interactionRadius=92;
        [SerializeField, Min(16)] private float minimumRadiusPixels=44;
        public bool Available => isActiveAndEnabled && visual!=null && visualRenderer!=null && visualRenderer.enabled;
        public bool ProjectArea(Camera camera,float scale,out Vector2 center,out Vector2 radii)
        { bool valid=Project(camera,scale,out center,out float radius);radii=Vector2.one*radius;return valid; }
        public float VisualDiameter => visualDiameter;
        public Transform Visual => visual;
        public void SetVisible(bool value)
        {
            if (visualRenderer != null) visualRenderer.enabled = value;
            if (contactShadowRenderer != null) contactShadowRenderer.enabled = value;
            var collider = GetComponent<Collider>();
            if (collider != null) collider.enabled = value;
        }
        public void Configure(Transform mesh, Renderer renderer) { visual=mesh; visualRenderer=renderer; ApplySize(); }
        public void SetContactShadowRenderer(Renderer renderer) { contactShadowRenderer=renderer; }
        public void SetVisualDiameter(float diameter) { visualDiameter=Mathf.Max(.1f,diameter);ApplySize(); }
        public void SetVisualSourceDiameter(float diameter) { visualSourceDiameter=Mathf.Max(.01f,diameter);ApplySize(); }
        private void OnValidate() => ApplySize();
        private void Awake() => ApplySize();
        private void ApplySize() { if(visual!=null)visual.localScale=Vector3.one*(visualDiameter/Mathf.Max(.01f,visualSourceDiameter)); }
        public bool Project(Camera camera,float canvasScale,out Vector2 center,out float radius)
        {
            center=Vector2.zero;radius=0;
            if(!isActiveAndEnabled || camera==null || visual==null || visualRenderer==null || !visualRenderer.enabled)return false;
            Vector3 point=camera.WorldToScreenPoint(visual.position);
            if(point.z<=camera.nearClipPlane)return false;
            center=point;
            radius=Mathf.Max(minimumRadiusPixels,interactionRadius*canvasScale);
            Rect safe=Screen.safeArea;
            // A complete interaction circle is required. A clipped target must not become an invisible hit zone.
            return center.x-radius>=safe.xMin && center.x+radius<=safe.xMax &&
                center.y-radius>=safe.yMin && center.y+radius<=safe.yMax && camera.pixelRect.Contains(center);
        }
    }
}
