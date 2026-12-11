using System;
using UnityEngine;
namespace Petble.Interaction
{
    [DisallowMultipleComponent]
    public sealed class DwellSelector : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour pointerSource;
        [SerializeField] private MonoBehaviour target;
        [SerializeField] private Camera projectionCamera;
        [SerializeField] private Canvas canvas;
        [SerializeField, Min(.2f)] private float dwellSeconds=1;
        private IInteractionPointerSource source;
        private bool active, armed, inside, completed;
        private float elapsed;
        public event Action<PointerSample> Entered;
        public event Action<PointerSample,float,string> Exited;
        public event Action<PointerSample,float> Selected;
        public bool HasConfiguration => target is IDwellTarget && projectionCamera!=null && canvas!=null && (source!=null || pointerSource is IInteractionPointerSource);
        public PointerSample CaptureSample()=>source!=null?source.ReadSample():default;
        public float Progress => Mathf.Clamp01(elapsed/Mathf.Max(.2f,dwellSeconds));
        public float DwellSeconds => dwellSeconds;
        public bool IsInside => inside;
        public bool IsArmed => armed;
        public bool IsSelecting => active;
        public MonoBehaviour CurrentTarget => target;
        public PointerSample LastSample {get;private set;}
        public void Configure(MonoBehaviour input,MonoBehaviour ball,Camera camera,Canvas owner)
        { pointerSource=input;target=ball;projectionCamera=camera;canvas=owner;source=input as IInteractionPointerSource; }
        public void SetTarget(MonoBehaviour value)
        { StopSelection("target_changed");target=value; }
        private void Awake() { if(source==null)source=pointerSource as IInteractionPointerSource; }
        public void SetPointerSource(IInteractionPointerSource input)
        { StopSelection("input_changed");source=input; }
        public void BeginSelection()
        { StopSelection("rearmed");active=true;armed=false;completed=false;elapsed=0; }
        public void StopSelection(string reason="stopped")
        {
            if(inside)Exited?.Invoke(LastSample,elapsed,reason);
            active=armed=inside=false;elapsed=0;
        }
        private void OnDisable() => StopSelection("disabled");
        private void Update()
        {
            if(!active || completed)return;
            if(source==null)source=pointerSource as IInteractionPointerSource;
            PointerSample sample=source!=null?source.ReadSample():default;
            LastSample=sample;
            bool valid=sample.IsFresh(Time.realtimeSinceStartupAsDouble) && Time.unscaledDeltaTime<=.2f &&
                target is IDwellTarget area && canvas!=null && area.ProjectArea(projectionCamera,canvas.scaleFactor,out _,out _);
            bool hit=false;
            if(valid && ((IDwellTarget)target).ProjectArea(projectionCamera,canvas.scaleFactor,out Vector2 center,out Vector2 radii))
            { Vector2 delta=Vector2.Scale(sample.Position,new Vector2(Screen.width,Screen.height))-center; hit=delta.x*delta.x/(radii.x*radii.x)+delta.y*delta.y/(radii.y*radii.y)<=1; }
            if(!valid)
            {
                if(inside)Exited?.Invoke(sample,elapsed,"input_invalid_or_target_unavailable");
                inside=false;armed=false;elapsed=0;return;
            }
            if(!hit)
            {
                if(inside)Exited?.Invoke(sample,elapsed,"pointer_left");
                inside=false;elapsed=0;armed=true;return;
            }
            if(!armed)return; // A valid exit is required after request, pause, reset or tracking loss.
            if(!inside) { inside=true;elapsed=0;Entered?.Invoke(sample);return; }
            elapsed+=Time.unscaledDeltaTime;
            if(elapsed<Mathf.Max(.2f,dwellSeconds))return;
            completed=true;active=false;inside=false;
            Selected?.Invoke(sample,elapsed); // Latch before callbacks prevents duplicate selection.
        }
    }
}
