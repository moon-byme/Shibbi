using System;
using TMPro;
using Petble.Communication;
using Petble.Interaction;
using UnityEngine;

namespace Petble.Activities
{
    /// <summary>Small, accessible music activity used by the Trilha 2 prototype.</summary>
    [DisallowMultipleComponent]
    public sealed class MusicActivityController : MonoBehaviour
    {
        private enum State { Idle, Requesting, Completed }

        private PetNeedsController needs;
        private DwellSelector selector;
        private ProgressionController progression;
        private RestInterfaceView view;
        private RestActivityController rest;
        private InteractionEventLog eventLog;
        private MusicNoteTarget target;
        private string attemptId;
        private State state;

        internal void Configure(RestActivityController owner,PetNeedsController communication,DwellSelector dwell,
            ProgressionController rewards,RestInterfaceView ui,InteractionEventLog log)
        {
            rest=owner;needs=communication;selector=dwell;progression=rewards;view=ui;eventLog=log;
            if(target==null)CreateTarget();
            selector.Entered+=OnEntered;selector.Exited+=OnExited;selector.Selected+=OnSelected;
        }

        private void OnDestroy()
        {
            if(selector==null)return;
            selector.Entered-=OnEntered;selector.Exited-=OnExited;selector.Selected-=OnSelected;
        }

        internal bool TryRequest()
        {
            if(state!=State.Idle||rest==null||!rest.CanRequestOptionalActivity()||!selector.HasConfiguration||
                !needs.TryRequest(PetNeedType.Music,view.MusicPictogram))return false;
            selector.SetTarget(target);attemptId=Guid.NewGuid().ToString("N");state=State.Requesting;target.SetVisible(true);
            eventLog?.Record(attemptId,"music_request_presented",selector.CaptureSample(),activity:"music");
            return true;
        }

        private void Update()
        {
            if(state!=State.Requesting)return;
            if(needs.ActiveNeed!=PetNeedType.Music){Cancel("request_or_target_unavailable");return;}
            if(!selector.IsSelecting&&needs.ThoughtBubble.Opacity>=.99f)selector.BeginSelection();
        }

        private void OnEntered(PointerSample sample)
        { if(state==State.Requesting)eventLog?.Record(attemptId,"music_target_entered",sample,activity:"music"); }

        private void OnExited(PointerSample sample,float seconds,string reason)
        { if(state==State.Requesting)eventLog?.Record(attemptId,"music_target_exited",sample,seconds,reason,"music"); }

        private void OnSelected(PointerSample sample,float seconds)
        {
            if(state!=State.Requesting)return;
            selector.StopSelection("music_note_selected");needs.ClearNeed();target.SetVisible(false);
            if(progression.Complete("music",attemptId))
            {
                view.PlayActivitySuccess();
                eventLog?.Record(attemptId,"activity_completed",sample,seconds,activity:"music");
                eventLog?.Record(attemptId,"reward_granted",sample,0,"recreational","music");
            }
            state=State.Completed;selector.SetTarget(rest.InteractionTarget);rest.BeginFreeInterval("music",attemptId);state=State.Idle;
        }

        internal void Cancel(string reason="cancelled")
        {
            if(state==State.Idle)return;
            selector.StopSelection(reason);needs.ClearNeed();target?.SetVisible(false);
            eventLog?.Record(attemptId,"cancelled",selector.CaptureSample(),0,reason,"music");state=State.Idle;
        }

        private void CreateTarget()
        {
            var go=new GameObject("MusicNoteTarget",typeof(RectTransform),typeof(TextMeshProUGUI),typeof(MusicNoteTarget));
            go.transform.SetParent(view.ActivityCanvas.transform,false);
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
            rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=new Vector2(120,-20);rect.sizeDelta=new Vector2(180,180);
            var text=go.GetComponent<TextMeshProUGUI>();text.text="♪";text.fontSize=128;text.alignment=TextAlignmentOptions.Center;
            text.color=new Color(.92f,.76f,1f,1f);text.raycastTarget=false;
            target=go.GetComponent<MusicNoteTarget>();target.Configure(rect);target.SetVisible(false);
        }

        private sealed class MusicNoteTarget : MonoBehaviour,IDwellTarget
        {
            private RectTransform rect;
            public bool Available=>isActiveAndEnabled&&rect!=null;
            public void Configure(RectTransform value)=>rect=value;
            public void SetVisible(bool value)=>gameObject.SetActive(value);
            public bool ProjectArea(Camera camera,float scale,out Vector2 center,out Vector2 radii)
            {
                center=Vector2.zero;radii=Vector2.zero;
                if(!Available)return false;
                center=RectTransformUtility.WorldToScreenPoint(null,rect.position);
                radii=new Vector2(rect.rect.width,rect.rect.height)*.42f*scale;
                return radii.x>16&&radii.y>16;
            }
        }
    }
}
