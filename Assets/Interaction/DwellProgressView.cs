using UnityEngine;
using UnityEngine.UI;
namespace Petble.Interaction
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1100)]
    public sealed class DwellProgressView : MonoBehaviour
    {
        [SerializeField] private BallInteractionTarget target;
        [SerializeField] private DwellSelector selector;
        [SerializeField] private Camera projectionCamera;
        [SerializeField] private Canvas canvas;
        [SerializeField] private RectTransform ring;
        [SerializeField] private Image fill;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Color progressColor=new Color(.16f,.60f,.67f);
        [SerializeField] private Color successColor=new Color(1,.77f,.29f);
        private RectTransform canvasRect;
        private bool presented,paused;
        private float successRemaining;
        public void Configure(BallInteractionTarget ball,DwellSelector dwell,Camera camera,Canvas owner,RectTransform circle,Image progress,CanvasGroup opacity)
        {target=ball;selector=dwell;projectionCamera=camera;canvas=owner;ring=circle;fill=progress;group=opacity;canvasRect=owner.transform as RectTransform;}
        public void SetColors(Color progressValue,Color successValue){progressColor=progressValue;successColor=successValue;}
        public void SetPresented(bool value){presented=value;if(!value)successRemaining=0;}
        public void SetPaused(bool value)=>paused=value;
        public void ShowSuccess(){presented=false;successRemaining=.65f;}
        private void Awake()
        { if(canvas!=null)canvasRect=canvas.transform as RectTransform;if(group!=null){group.alpha=0;group.blocksRaycasts=false;group.interactable=false;} }
        private void LateUpdate()
        {
            if(group==null || ring==null || fill==null || canvas==null || canvasRect==null || target==null)return;
            bool projected=target.Project(projectionCamera,canvas.scaleFactor,out Vector2 center,out float radius);
            bool show=!paused && projected && (presented || successRemaining>0);
            group.alpha=Mathf.MoveTowards(group.alpha,show?1:0,Time.unscaledDeltaTime/.16f);
            if(!paused && successRemaining>0)successRemaining=Mathf.Max(0,successRemaining-Time.unscaledDeltaTime);
            if(!projected)return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,center,null,out Vector2 local);
            ring.anchoredPosition=local;ring.sizeDelta=Vector2.one*radius*2/Mathf.Max(.001f,canvas.scaleFactor);
            fill.fillAmount=successRemaining>0?1:selector!=null?selector.Progress:0;
            fill.color=successRemaining>0?successColor:progressColor;
        }
        private void OnDisable(){if(group!=null)group.alpha=0;}
    }
}
