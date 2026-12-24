using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Petble.Activities;
using Petble.Communication;
using Petble.Interaction;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
public static class ValidateFetchLayout
{
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;

 static async Task Until(Func<bool> condition)
 {double end=EditorApplication.timeSinceStartup+30;while(!condition()){if(EditorApplication.timeSinceStartup>end)throw new TimeoutException("layout condition");await Task.Delay(20);}}
 static bool Inside(RectTransform rect)
 {var corners=new Vector3[4];rect.GetWorldCorners(corners);return corners.Select(p=>RectTransformUtility.WorldToScreenPoint(null,p)).All(p=>Screen.safeArea.Contains(p));}
 static object Group()
 {
  var type=typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
  var instance=typeof(ScriptableSingleton<>).MakeGenericType(type).GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);
  return type.GetMethod("GetGroup").Invoke(instance,new[]{Enum.Parse(typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeGroupType"),"Standalone")});
 }
 public static Task<object> Rest() => Run(false);
 public static Task<object> Ball() => Run(true);
 static async Task<object> Run(bool ball)
 {
  string Folder = ball ? "Artifacts/BallInteraction" : "Artifacts/RestLayout";
  if(!Application.isPlaying)throw new Exception("Play Mode required");Directory.CreateDirectory(Folder);
  var gv=typeof(Editor).Assembly.GetType("UnityEditor.GameView");var window=EditorWindow.GetWindow(gv);
  var selected=gv.GetProperty("selectedSizeIndex",Flags);int previous=(int)selected.GetValue(window);
  var group=Group();int builtin=(int)group.GetType().GetMethod("GetBuiltinCount").Invoke(group,null);
  int custom=(int)group.GetType().GetMethod("GetCustomCount").Invoke(group,null);
  var rest=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();IDwellTarget target = ball ? (IDwellTarget)UnityEngine.Object.FindAnyObjectByType<BallInteractionTarget>() : UnityEngine.Object.FindAnyObjectByType<RestInteractionTarget>();
  var view=UnityEngine.Object.FindAnyObjectByType<RestInterfaceView>();var pose=UnityEngine.Object.FindAnyObjectByType<RestPoseController>();
  var needs=UnityEngine.Object.FindAnyObjectByType<PetNeedsController>();var canvas=view.GetComponent<Canvas>();
  var router=UnityEngine.Object.FindAnyObjectByType<PointerInputRouter>();router.SetSource(new LayoutPointer());
  var results=new List<object>();
  var failures=new List<string>();
  try
  {
   await Until(()=>pose.IsIdle&&rest.FreeSecondsRemaining<=0);
   if(rest.State==RestActivityState.AwaitingSelection)rest.Cancel();
   if (!(ball ? UnityEngine.Object.FindAnyObjectByType<BallActivity>().RequestForValidation() : rest.TryRequestRest())) throw new Exception("Invitation unavailable");
   await Until(()=>target.Available);
   Vector3? baseline = null;
   foreach(var dimensions in new[]{new Vector2Int(1920,1080),new Vector2Int(1280,720),new Vector2Int(800,600),new Vector2Int(720,1280),new Vector2Int(1920,1080)})
   {
    var sizeType=typeof(Editor).Assembly.GetType("UnityEditor.GameViewSize");var kind=typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeType");
    var ctor=sizeType.GetConstructor(Flags,null,new[]{kind,typeof(int),typeof(int),typeof(string)},null);
    int count=(int)group.GetType().GetMethod("GetCustomCount").Invoke(group,null);
    var size=ctor.Invoke(new[]{Enum.Parse(kind,"FixedResolution"),(object)dimensions.x,dimensions.y,"Scope QA "+dimensions});
    group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});selected.SetValue(window,builtin+count);window.Repaint();
    await Until(()=>Screen.width==dimensions.x&&Screen.height==dimensions.y);await Task.Delay(400);Canvas.ForceUpdateCanvases();
    var row=(RectTransform)view.transform.Find("ShibiPanel");var progress=(RectTransform)view.transform.Find("Progression");
    bool safe=Inside(row)&&Inside(progress)&&Inside(needs.ThoughtBubble.BubbleRect);
    bool original=Enumerable.Range(0,row.childCount).All(i=>row.GetChild(i).GetComponent<Outline>()==null);
    bool projected=target.ProjectArea(Camera.main,canvas.scaleFactor,out var center,out var radii);
    bool haloSafe=projected&&Screen.safeArea.Contains(center-radii)&&Screen.safeArea.Contains(center+radii);
    if (ball && dimensions.x == 1920)
    {
     Vector3 current = ((BallInteractionTarget)target).transform.position;
     if (baseline.HasValue && Vector3.Distance(current,baseline.Value) > .001f) failures.Add("position drift");
     baseline = current;
    }
    results.Add(new{width=Screen.width,height=Screen.height,safe,original,haloSafe,x=center.x,y=center.y,radius=radii.x});
    File.WriteAllText(Folder+"/layout.json",JsonConvert.SerializeObject(results,Formatting.Indented));
    ScreenCapture.CaptureScreenshot(Folder+"/Layout-"+dimensions.x+"x"+dimensions.y+".png");await Task.Delay(400);
    if (!safe || !original || !haloSafe) failures.Add(dimensions.ToString());
   }
   if(failures.Count > 0) throw new Exception("Unsafe layout: " + string.Join(", ", failures));
   return new{resolutions=results};
  }
  finally
  {
   selected.SetValue(window,previous);
   int count=(int)group.GetType().GetMethod("GetCustomCount").Invoke(group,null);
   for(int i=count-1;i>=custom;i--)group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{builtin+i});
   window.Repaint();router.SetSource(null);rest.Cancel();
  }
 }
 private sealed class LayoutPointer:IInteractionPointerSource
 {public PointerSample ReadSample()=>new PointerSample(new Vector2(.97f,.08f),Time.realtimeSinceStartupAsDouble,true,PointerDataKind.SyntheticTest,"layout-validation");}
}
