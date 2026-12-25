using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Petble.Activities;
using Petble.Communication;
using Petble.Interaction;
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

public static class ValidateAffectionActivity
{
    private const string Folder="Artifacts/Affection";
    private static readonly List<object> checks=new List<object>();
    private sealed class Pointer:IInteractionPointerSource
    {
        public Vector2 position=new Vector2(.97f,.08f);public bool valid=true;
        public PointerSample ReadSample()=>new PointerSample(position,Time.realtimeSinceStartupAsDouble,valid,PointerDataKind.SyntheticTest,"affection-validation");
    }
    private static void Check(bool ok,string description,object data=null)
    {
        checks.Add(new{passed=ok,description,data});
        File.WriteAllText(Folder+"/activities.json",JsonConvert.SerializeObject(checks,Formatting.Indented));
        if(!ok)throw new Exception(description);
    }
    private static T Find<T>()where T:UnityEngine.Object=>UnityEngine.Object.FindAnyObjectByType<T>();
    private static async Task Until(Func<bool> condition,string reason,float timeout=30)
    {
        double end=EditorApplication.timeSinceStartup+timeout;
        while(!condition()){if(EditorApplication.timeSinceStartup>end)throw new TimeoutException(reason);EditorApplication.QueuePlayerLoopUpdate();await Task.Delay(16);}
    }
    private static async Task Delay(float seconds)
    {float start=Time.unscaledTime;await Until(()=>Time.unscaledTime-start>=seconds,"delay",seconds+15);}
    private static Vector2 Outside=>new Vector2(.97f,.08f);
    private static Vector2 IconCenter(Transform icon)
    {var rt=(RectTransform)icon;Vector2 p=RectTransformUtility.WorldToScreenPoint(null,rt.TransformPoint(rt.rect.center));return new Vector2(p.x/Screen.width,p.y/Screen.height);}
    private static Vector2 Target(AffectionActivity affection,Canvas canvas)
    {if(!affection.ProjectArea(Camera.main,canvas.scaleFactor,out var c,out _))throw new Exception("No projected halo");return new Vector2(c.x/Screen.width,c.y/Screen.height);}
    private static Task RequestIcon(Pointer input,DwellSelector menu,Transform icon,Func<bool> requested,string label)
        =>Until(()=>{if(requested())return true;input.position=menu.IsSelecting&&menu.IsArmed?IconCenter(icon):Outside;return false;},label);
    private static async Task Capture(string name)
    {
        string path=Folder+"/"+name+".png";
        if(File.Exists(path))File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);await Until(()=>File.Exists(path)&&new FileInfo(path).Length>0,"capture");
    }
    public static async Task<object> Activities()
    {
        if(!Application.isPlaying)throw new Exception("Play Mode required");
        Directory.CreateDirectory(Folder);checks.Clear();File.WriteAllText(Folder+"/status.txt","RUNNING");
        var rest=Find<RestActivityController>();var affection=Find<AffectionActivity>();var paw=Find<GivePawActivity>();
        var router=Find<PointerInputRouter>();var input=new Pointer();router.SetSource(input);
        var view=Find<RestInterfaceView>();var pose=Find<RestPoseController>();var needs=Find<PetNeedsController>();
        var progress=Find<ProgressionController>();var canvas=view.GetComponent<Canvas>();
        var original=(ActivityCatalog)new SerializedObject(progress).FindProperty("catalog").objectReferenceValue;
        var testCatalog=UnityEngine.Object.Instantiate(original);testCatalog.activities.Single(a=>a.id=="affection").implemented=true;
        progress.Configure(testCatalog);progress.ResetSession();
        var row=view.transform.Find("ShibiPanel");var icon=row.Find("Activity-affection");var menu=icon.GetComponent<DwellSelector>();
        var tail=pose.Animator.GetLayerIndex("Tail");float originalTailWeight=pose.Animator.GetLayerWeight(tail);
        try
        {
            if(paw.IsActive)paw.Cancel();if(affection.IsActive)affection.Cancel();rest.Cancel();
            await Until(()=>pose.IsIdle&&!paw.IsActive&&!affection.IsActive,"initial stable Idle");
            input.position=Outside;await Delay(.35f);await Until(()=>menu.IsArmed,"initial menu rearm");
            int frame=Time.frameCount;await Delay(.2f);Check(Time.frameCount>frame+2,"Real Play Mode frames advance");
            Check(affection.IsReady&&rest.Selector.DwellSeconds==2f&&view.MenuDwellSeconds==1.75f,"Affection assets ready; independent dwell defaults 1.75 / 2 seconds");
            input.position=IconCenter(icon);await Until(()=>menu.Progress>.2f,"partial icon");
            var cursorProgress=(Image)new SerializedObject(view).FindProperty("cursorProgress").objectReferenceValue;
            await Delay(.05f);Check(cursorProgress.fillAmount>0&&cursorProgress.fillAmount<1,"Paw cursor ring fills continuously while dwelling on heart");
            input.position=Outside;await Delay(.15f);Check(menu.Progress==0&&!affection.IsActive,"Leaving heart resets dwell without request or reward");
            double start=Time.realtimeSinceStartupAsDouble;
            Action<PointerSample> entered=_=>start=Time.realtimeSinceStartupAsDouble;menu.Entered+=entered;
            try{await RequestIcon(input,menu,icon,()=>affection.IsActive,"heart invitation");}
            finally{menu.Entered-=entered;}
            double iconSeconds=Time.realtimeSinceStartupAsDouble-start;
            Check(iconSeconds>=1.75&&iconSeconds<2.3,"Heart requests without click after 1.75 seconds",new{iconSeconds});
            Check(needs.ActiveNeed==PetNeedType.Affection&&progress.Model.Total==0,"Affection invitation opens from free Idle without reward");
            var invitation=rest.EventLog.Records.Last(e=>e.activityId=="affection"&&e.eventName=="request_presented");
            foreach(string id in new[]{"rest","give-paw","affection"})
            {
                input.position=IconCenter(row.Find("Activity-"+id));await Delay(2.1f);
                Check(needs.ActiveNeed==PetNeedType.Affection&&affection.FollowsPointer&&progress.Model.Total==0&&
                    rest.EventLog.Records.Last(e=>e.eventName=="request_presented").attemptId==invitation.attemptId,
                    "Affection balloon locks icon "+id+" without a new attempt");
            }
            input.position=Outside;await Until(()=>affection.Available&&rest.Selector.IsArmed,"halo armed");
            Check(!needs.ThoughtBubble.IsRequested&&!needs.ThoughtBubble.IsVisible,"Manual Affection skips the bubble");
            await Capture("Invitation");
            affection.ProjectArea(Camera.main,canvas.scaleFactor,out var center,out var radii);
            var head=pose.Animator.GetComponentsInChildren<Transform>().Single(t=>t.name=="head_jnt.40");
            var projected=Camera.main.WorldToScreenPoint(head.position);
            Check(Vector2.Distance(center,projected)<100*canvas.scaleFactor&&radii.x>=85*canvas.scaleFactor,"Broad halo placed by head",new{center=new[]{center.x,center.y},radii=new[]{radii.x,radii.y}});
            var halo=view.transform.Find("AffectionHalo").GetComponent<Image>();float lo=10,hi=0,minAlpha=1;
            double end=Time.realtimeSinceStartupAsDouble+3.4;
            while(Time.realtimeSinceStartupAsDouble<end){lo=Mathf.Min(lo,halo.transform.localScale.x);hi=Mathf.Max(hi,halo.transform.localScale.x);minAlpha=Mathf.Min(minAlpha,halo.color.a);await Task.Delay(20);}
            affection.ProjectArea(Camera.main,canvas.scaleFactor,out _,out var after);
            Check(hi-lo>.1f&&minAlpha>.8f&&radii==after,"Halo contracts smoothly, stays visible, and keeps fixed hit area",new{lo,hi,minAlpha});
            input.position=Target(affection,canvas);await Until(()=>rest.Selector.Progress>.2f,"partial halo");
            await Capture("DwellProgress");input.position=Outside;await Delay(.15f);
            Check(rest.Selector.Progress==0&&progress.Model.Total==0,"Leaving halo cancels progress without reward");
            input.position=Target(affection,canvas);await Until(()=>rest.Selector.Progress>.15f,"input loss dwell");
            input.valid=false;await Delay(.15f);Check(rest.Selector.Progress==0&&!rest.Selector.IsArmed,"Input loss resets and disarms halo");
            input.valid=true;await Delay(.3f);Check(rest.Selector.Progress==0,"Restored input inside requires rearm");
            input.position=Outside;await Until(()=>rest.Selector.IsArmed,"rearm");input.position=Target(affection,canvas);
            await Until(()=>rest.Selector.Progress>.15f,"pause dwell");rest.Pause();await Delay(.2f);
            Check(affection.IsPaused&&rest.Selector.Progress==0,"Shared Pause routes to Affection and resets dwell");rest.Resume();await Delay(.3f);
            Check(rest.Selector.Progress==0,"Resume inside halo requires valid exit");
            input.position=Outside;await Until(()=>rest.Selector.IsArmed,"rearm after pause");input.position=Target(affection,canvas);
            await Until(()=>!affection.FollowsPointer,"reaction begins");
            Check(progress.Model.Total==0,"Selection starts reaction before awarding");
            var selected=rest.EventLog.Records.Last(e=>e.activityId=="affection"&&e.eventName=="selection_completed");
            Check(selected.selectionSeconds>=2f&&selected.selectionSeconds<2.3f,"Halo confirms after 2 seconds",new{selected.selectionSeconds});
            rest.Pause();float normalized=pose.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            await Delay(.4f);Check(progress.Model.Total==0&&pose.Animator.speed==0,"Pause freezes reaction and postpones reward");rest.Resume();
            input.position=IconCenter(row.Find("Activity-give-paw"));
            await Until(()=>progress.Model.Total==5,"first reward");await Delay(.15f);
            Check(view.ActiveTokens==5&&!paw.IsActive,"First Affection awards five tokens without overlapping body activity");
            Check(pose.Animator.GetBool("TailWag")&&pose.Animator.GetLayerWeight(tail)==1,"Full tail layer accompanies affection reaction");
            var reaction=Resources.Load<AffectionReactionPose>("Affection/ReactionPose");
            var joints=pose.Animator.GetComponentsInChildren<Transform>();
            await Awaitable.EndOfFrameAsync();
            float difference=Quaternion.Angle(head.localRotation,reaction.headBones.Single(b=>b.jointName==head.name).localRotation);
            Check(reaction.responseClip!=null&&reaction.responseClip.length==4.75f&&difference>5,
                "Authored sequence replaces the previous stronger static head pose",new{difference});
            var hand=view.transform.Find("AffectionOpenPalm").GetComponent<Image>();
            var cuff=view.transform.Find("AffectionSleeveHem").GetComponent<Image>();
            var rect=hand.rectTransform.rect;
            Vector3 fingers=hand.rectTransform.TransformPoint(new Vector3(rect.xMin+rect.width*.93f,rect.yMin+rect.height*.57f,0));
            Vector3 wrist=hand.rectTransform.TransformPoint(new Vector3(rect.xMin+rect.width*.19f,rect.yMin+rect.height*.47f,0));
            Check(hand.sprite==Resources.Load<Sprite>("Affection/PettingHand")&&hand.rectTransform.TransformVector(Vector3.up).y>0&&
                fingers.x<wrist.x&&fingers.y<wrist.y&&cuff.rectTransform.anchoredPosition.x>hand.rectTransform.anchoredPosition.x,
                "Dorsal surface stays upright, fingers point down, and sleeve stays right");
            var originalHand=view.transform.Find("GivePawOpenPalm").GetComponent<Image>();
            Check(originalHand.sprite==Resources.Load<Sprite>("GivePaw/OpenPalm")&&Quaternion.Angle(originalHand.transform.localRotation,Quaternion.identity)<.01f&&originalHand.transform.localScale==Vector3.one,
                "GivePaw hand keeps its original orientation");
            Check(!icon.Find("Pending").gameObject.activeSelf,"Affection exclamation removed after first completion");
            Check(!progress.Complete("affection",selected.attemptId),"Duplicate completion receipt rejected");
            await Capture("ReactionAndRewards");input.position=Outside;
            await Until(()=>!affection.IsActive,"reaction ends");
            Check(pose.IsIdle&&!pose.Animator.GetBool("TailWag")&&Mathf.Approximately(originalTailWeight,pose.Animator.GetLayerWeight(tail)),"Stable Idle restores original tail state and layer weight");
            Check(rest.FreeSecondsRemaining>6.7f,"Seven second interval starts after visual response ends at Idle");
            rest.Pause();float remaining=rest.FreeSecondsRemaining;await Delay(.5f);
            Check(Mathf.Abs(remaining-rest.FreeSecondsRemaining)<.02f,"Pause freezes automatic interval");rest.Resume();
            await Until(()=>menu.IsArmed,"manual icon ready during interval");input.position=IconCenter(icon);
            await RequestIcon(input,menu,icon,()=>affection.FollowsPointer,"manual repeat during cooldown");
            Check(rest.FreeSecondsRemaining>0,"Child can request Affection during automatic interval");
            input.position=Outside;await Until(()=>affection.Available&&rest.Selector.IsArmed,"repeat halo");
            rest.Cancel();Check(!affection.IsActive&&progress.Model.Total==5,"Cancelling pending Affection grants no reward");
            input.position=Outside;await Until(()=>menu.IsArmed,"repeat menu rearm");input.position=IconCenter(icon);
            await RequestIcon(input,menu,icon,()=>affection.FollowsPointer,"repeat invite");input.position=Outside;
            await Until(()=>affection.Available&&rest.Selector.IsArmed,"repeat ready");input.position=Target(affection,canvas);
            await Until(()=>{if(progress.Model.Total==6)return true;input.position=affection.FollowsPointer?(rest.Selector.IsArmed?Target(affection,canvas):Outside):Outside;return false;},"repeat credit");
            await Delay(.1f);Check(view.ActiveTokens==1,"Repeated Affection grants one animated paw");input.position=Outside;
            await Until(()=>!affection.IsActive&&view.DisplayedPaws==6,"repeat fully ends");
            // Exercise above-goal balance through real Affection attempts' shared progression rules.
            for(int i=0;i<20;i++)progress.Complete("affection","synthetic-extra-"+i);
            view.enabled=false;view.enabled=true;
            Check(progress.Model.Total==26&&progress.Model.Level==0,"Affection repeats above 25 remain uncapped with mandatory activities pending");
            progress.Complete("affection","synthetic-above-goal");await Until(()=>view.DisplayedPaws==27,"above goal arrival");
            Check(view.ArrivedTokens==1,"Reward beyond 25 still animates to indicator");
            await Capture("AboveGoal");
            // Force the common scheduler sequence using a genuine GivePaw completion next.
            input.position=Outside;var pawMenu=row.Find("Activity-give-paw").GetComponent<DwellSelector>();
            await Until(()=>pawMenu.IsArmed,"paw menu armed");input.position=IconCenter(row.Find("Activity-give-paw"));
            await RequestIcon(input,pawMenu,row.Find("Activity-give-paw"),()=>paw.IsActive,"paw invitation");input.position=Outside;
            await Until(()=>paw.Available&&rest.Selector.IsArmed,"paw ready");
            paw.ProjectArea(Camera.main,canvas.scaleFactor,out var pc,out _);input.position=new Vector2(pc.x/Screen.width,pc.y/Screen.height);
            await Until(()=>progress.Model.IsCompleted("give-paw"),"paw completes");input.position=Outside;
            await Until(()=>!paw.IsActive,"paw returns",30);
            var ended=rest.EventLog.Records.Last(e=>e.eventName=="activity_ended"&&e.activityId=="give-paw");
            await Until(()=>affection.FollowsPointer,"automatic Affection",15);
            var automatic=rest.EventLog.Records.Last(e=>e.eventName=="request_presented"&&e.activityId=="affection");
            double automaticSeconds=automatic.monotonicSeconds-ended.monotonicSeconds;
            // Event timestamps and frame-integrated cooldown differ by at most one 60 Hz frame.
            Check(automatic.requestOrigin=="automatic"&&automaticSeconds>=7-1f/60&&automaticSeconds<7.6,"Shibi requests Affection spontaneously after stable Idle plus seven seconds",new{automaticSeconds});
            affection.Cancel();
            Check(!progress.Complete("music","disabled-music")&&!progress.Complete("play","disabled-ball"),"Music and Ball stay unimplemented");
            File.WriteAllText(Folder+"/events.json",rest.EventLog.ToJson());
            File.WriteAllText(Folder+"/status.txt","PASS");
            return new{passed=checks.Count,iconSeconds,automaticSeconds};
        }
        finally
        {
            if(affection.IsActive)affection.Cancel();router.SetSource(null);
            progress.Configure(original);progress.ResetSession();UnityEngine.Object.Destroy(testCatalog);
        }
    }
}
