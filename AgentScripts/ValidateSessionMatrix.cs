using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Petble.Activities;
using Petble.Communication;
using Petble.Interaction;
using UnityEngine;
using UnityEditor;

public static class ValidateSessionMatrix
{
    const string Root = "Artifacts/SessionMatrix/";
    static readonly string[] Names = { "rest", "give-paw", "affection", "play" };
    static readonly Vector2 Outside = new Vector2(.96f,.85f);
    sealed class Input : IInteractionPointerSource
    {
        public Vector2 point = Outside;
        public bool valid = true;
        public PointerSample ReadSample() => new PointerSample(point,Time.realtimeSinceStartupAsDouble,
            valid,PointerDataKind.SyntheticTest,"session-matrix");
    }
    static T Find<T>() where T:UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>();
    static void Require(bool ok,string stage)
    {
        if(!ok) throw new Exception(stage);
    }
    static async Task Wait(Func<bool> ready,string stage,double timeout=15)
    {
        double end=EditorApplication.timeSinceStartup+timeout;
        while(!ready())
        {
            Require(EditorApplication.timeSinceStartup<end,"Timeout: "+stage);
            EditorApplication.QueuePlayerLoopUpdate();
            await Task.Delay(16);
        }
    }
    static Vector2 Normalize(Vector2 p) => new Vector2(p.x/Screen.width,p.y/Screen.height);
    public static Task<string> Run() => Exercise(false,false);
    public static Task<string> Interruptions() => Exercise(true,false);
    public static Task<string> Automatic() => Exercise(false,true);

    static async Task<string> Exercise(bool interrupt,bool automatic)
    {
        Require(Application.isPlaying,"Play Mode required");
        var session=Find<RestActivityController>();
        var router=Find<PointerInputRouter>();
        var pose=Find<RestPoseController>();
        var needs=Find<PetNeedsController>();
        var model=Find<ProgressionController>().Model;
        var view=Find<RestInterfaceView>();
        var canvas=view.GetComponent<Canvas>();
        var paw=Find<GivePawActivity>();
        var pet=Find<AffectionActivity>();
        var ball=Find<BallActivity>();
        var carry=Find<BallPawPassPreview>();
        IDwellTarget[] targets={Find<RestInteractionTarget>(),paw,pet,Find<BallInteractionTarget>()};
        var log=session.EventLog;
        var selector=session.Selector;
        var input=new Input();
        var pairs=new HashSet<string>();
        var rows=new List<object>();
        var folder=Root+(interrupt?"interruptions/":automatic?"automatic/":"flow/")+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"/";
        Directory.CreateDirectory(folder);
        void Save(string status)
        {
            File.WriteAllText(folder+"events.json",log.ToJson());
            File.WriteAllText(folder+"report.json",JsonConvert.SerializeObject(new{status,rows,pairs,total=model.Total},Formatting.Indented));
        }
        bool Idle()=>pose.IsIdle && !paw.IsActive && !pet.IsActive && !ball.IsActive && !needs.ActiveNeed.HasValue;
        Require(model.Total==0,"Start a fresh session");
        router.SetSource(input);
        try
        {
            if(!automatic){if(paw.IsActive) paw.Cancel(); else session.Cancel();}
            var order=interrupt?"0123012301230123":automatic?"01230":"01230123311322002103";
            var seen=new HashSet<string>();
            for(int i=0;i<order.Length;i++)
            {
                int k=order[i]-'0';
                string id=Names[k], prefix=i.ToString("D2")+"-"+id;
                var target=targets[k];
                int before=model.Total, start=log.Records.Count;
                var icon=(RectTransform)view.transform.Find("ShibiPanel/Activity-"+id);
                var menu=icon.GetComponent<DwellSelector>();
                input.point=Outside;
                if(automatic)
                {
                    if(i==0)start=0;
                    await Wait(()=>target.Available&&selector.IsSelecting,prefix+" automatic invitation",25);
                }
                else
                {
                    await Task.Delay(400);
                    await Wait(()=>Idle()&&menu.IsArmed&&menu.IsSelecting,prefix+" menu");
                    await Wait(()=>{
                        if(target.Available&&selector.IsSelecting)return true;
                        input.point=menu.IsArmed ? Normalize(RectTransformUtility.WorldToScreenPoint(null,icon.TransformPoint(icon.rect.center))) : Outside;
                        return false;
                    },prefix+" invite");
                }
                input.point=Outside;
                var request=log.Records.Skip(start).First(e=>e.activityId==id&&e.eventName=="request_presented");
                Require(request.requestOrigin==(automatic?"automatic":"child_initiated")&&needs.IsThoughtBubbleRequired==automatic,prefix+" origin");
                Require(needs.ThoughtBubble.IsVisible==automatic,prefix+" balloon visibility");
                if(automatic&&i>0)
                    Require(request.monotonicSeconds-log.Records.Last(e=>e.eventName=="activity_ended").monotonicSeconds>=7,prefix+" interval");
                int Count(string name)=>log.Records.Count(e=>e.attemptId==request.attemptId&&e.eventName==name);
                void Shot(string phase)
                {
                    string file=prefix+"-"+phase+".png";
                    ScreenCapture.CaptureScreenshot(folder+file);
                    rows.Add(new{file,request.attemptId,frame=Time.frameCount,seconds=Time.realtimeSinceStartupAsDouble,total=model.Total});
                }
                Shot("invite");
                await Wait(()=>selector.IsArmed,prefix+" armed");
                if(interrupt)
                {
                    await Task.Delay(2200);
                    Require(selector.Progress==0&&Count("selection_completed")==0&&model.Total==before,prefix+" no response");
                }
                Vector2 Point(IDwellTarget t)
                {
                    Require(t.ProjectArea(Camera.main,canvas.scaleFactor,out var center,out _),prefix+" projection");
                    Require(Screen.safeArea.Contains(center),prefix+" offscreen");
                    return Normalize(center);
                }
                bool Aim(IDwellTarget t,bool done)
                {
                    if(done)return true;
                    input.point=selector.IsArmed ? Point(t) : Outside;
                    return false;
                }
                await Wait(()=>Aim(target,selector.Progress>.22f),prefix+" progress");
                Shot("progress");
                Require(model.Total==before,prefix+" early reward");
                if(interrupt)
                {
                    if(i>=12)
                    {
                        session.enabled=false;
                        await Task.Delay(2200);
                        Require(Idle()&&!selector.IsSelecting&&!menu.IsSelecting&&model.Total==before&&Count("reward_granted")==0,prefix+" stop");
                        Shot("stop");
                        session.enabled=true;
                        session.Cancel();
                        Save("running");
                        continue;
                    }
                    if(i<4) input.valid=false;
                    else if(i<8){if(k==1) paw.SetPaused(true); else session.Pause();}
                    else input.point=Outside;
                    await Wait(()=>selector.Progress==0,prefix+" reset");
                    input.valid=true;
                    if(i>=4&&i<8){if(k==1)paw.SetPaused(false);else session.Resume();}
                    await Task.Delay(400);
                    Require(selector.Progress==0&&Count("selection_completed")==0,prefix+" rearm");
                    input.point=Outside;
                    if(k==1)paw.Cancel();else session.Cancel();
                    await Wait(Idle,prefix+" cancel");
                    Require(model.Total==before&&Count("reward_granted")==0,prefix+" cancellation credit");
                    Shot("cancel");
                    Save("running");
                    continue;
                }
                await Wait(()=>Aim(target,Count("selection_completed")>0),prefix+" confirmation");
                input.point=Outside;
                Shot("confirmed");
                if(k==3)
                {
                    await Wait(()=>carry.IsCarrying&&selector.IsArmed,prefix+" carry");
                    Shot("carry");
                    await Wait(()=>Aim(carry,Count("ball_launched")==1),prefix+" launch");
                    input.point=Outside;
                    Shot("launch");
                    await Wait(()=>Count("ball_caught")==1,prefix+" catch");
                    Shot("return");
                }
                await Wait(()=>Count("reward_granted")>0,prefix+" reward");
                Shot("reward");
                int expected=seen.Add(id)?5:1;
                Require(model.Total==before+expected&&model.Level==0,prefix+" balance or level");
                if(!automatic&&expected==5)
                {
                    if(k==1)paw.SetPaused(true);else session.Pause();
                    await Task.Delay(500);
                    Require(model.Total==before+expected&&Count("reward_granted")==1,prefix+" paused reward");
                    if(k==1)paw.SetPaused(false);else session.Resume();
                }
                await Wait(()=>Count("activity_ended")>0&&Idle(),prefix+" idle",50);
                await Wait(()=>Count("reward_token_arrived")>=expected,prefix+" tokens");
                var events=log.Records.Where(e=>e.attemptId==request.attemptId).Select(e=>e.eventName).ToList();
                int last=-1;
                foreach(string name in new[]{"request_presented","selection_completed","activity_completed","reward_granted","activity_ended","free_interval_started"})
                {
                    Require(Count(name)==1&&events.IndexOf(name)>last,prefix+" "+name);
                    last=events.IndexOf(name);
                }
                Require(Count("reward_token_arrived")==expected&&!icon.Find("Pending").gameObject.activeSelf&&
                    view.transform.Find("ShibiPanel/Activity-music/Pending").gameObject.activeSelf,prefix+" HUD");
                if(i>0)pairs.Add(Names[order[i-1]-'0']+" -> "+id);
                Shot("idle");
                Save("running");
            }
            Require(log.DroppedRecords==0,"incomplete event history");
            if(automatic)Require(pairs.Count==4&&model.Total==21,"automatic cycle");
            else if(!interrupt) Require(pairs.Count==16&&model.Total==36,"transition matrix");
            await Task.Delay(500);
            Require(Directory.GetFiles(folder,"*.png").Length==rows.Count,"missing screenshots");
            Save("passed");
            return folder;
        }
        catch(Exception ex){Save(ex.Message);throw;}
        finally
        {
            if(!session.enabled)session.enabled=true;
            router.SetSource(null);
            if(paw.IsActive)paw.Cancel();else if(!Idle())session.Cancel();
        }
    }
}
