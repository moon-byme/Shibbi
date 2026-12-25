$ErrorActionPreference = 'Stop'
$source = foreach ($file in 'Interaction/PointerInput','Activities/IDwellTarget','Interaction/DwellSelector') {
    (Get-Content "$PSScriptRoot/../Assets/$file.cs" -Raw) -replace '(?m)^using [^;]+;', ''
}
$carry = if ($source -match 'interface ICarriedDwellTarget') { ', ICarriedDwellTarget' } else { '' }
# Minimal engine boundary for deterministic input tests. No scene or rendering.
Add-Type -TypeDefinition @"
using System;
using UnityEngine;
using Petble.Interaction;
namespace UnityEngine {
    public class MonoBehaviour {}
    public class Camera {}
    public class Canvas { public float scaleFactor=1; }
    public class SerializeField : Attribute {}
    public class DisallowMultipleComponent : Attribute {}
    public class MinAttribute : Attribute { public MinAttribute(float min) {} }
    public static class Screen { public static int width,height; }
    public static class Time { public static float unscaledDeltaTime; public static double realtimeSinceStartupAsDouble; }
    public static class Mathf {
        public static float Clamp01(float f)=>Math.Clamp(f,0,1);
        public static float Max(float a,float b)=>Math.Max(a,b);
        public static bool Approximately(float a,float b)=>Math.Abs(a-b)<.000001f;
    }
    public struct Vector2 {
        public float x,y;
        public Vector2(float a,float b){x=a;y=b;}
        public static Vector2 Scale(Vector2 a,Vector2 b)=>new Vector2(a.x*b.x,a.y*b.y);
        public static Vector2 operator -(Vector2 a,Vector2 b)=>new Vector2(a.x-b.x,a.y-b.y);
    }
}
$($source -join "`n")
public class Probe : MonoBehaviour, IDwellTarget, IInteractionPointerSource $carry {
    public bool ballInside=true;
    public Vector2 CarriedScreenPosition => ballInside ? new Vector2(Screen.width/2f, Screen.height/2f) : new Vector2(0,0);
    public bool Available {get;set;}=true;
    public bool inside=true, valid=true;
    public double age;
    public bool ProjectArea(Camera camera,float scale,out Vector2 center,out Vector2 radii){
        center=new Vector2(Screen.width/2f,Screen.height/2f);
        radii=new Vector2(60,40);
        return Available;
    }
    public PointerSample ReadSample()=>new PointerSample(inside?new Vector2(.5f,.5f):new Vector2(0,0),
        Time.realtimeSinceStartupAsDouble-age,valid,PointerDataKind.SyntheticTest,"fixture");
    public void Run(int w,int h,int fps,float duration,string interruption){
        Screen.width=w; Screen.height=h;
        var selector=new DwellSelector();
        selector.Configure(this,this,new Camera(),new Canvas());
        selector.SetDwellSeconds(duration);
        var update=typeof(DwellSelector).GetMethod("Update",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        int count=0;
        float confirmed=0;
        selector.Selected+=(sample,seconds)=>{count++;confirmed=seconds;};
        void Tick(int frames,float delta=0){
            Time.unscaledDeltaTime=delta>0?delta:1f/fps;
            for(int i=0;i<frames;i++){Time.realtimeSinceStartupAsDouble+=Time.unscaledDeltaTime;update.Invoke(selector,null);}
        }
        void Require(bool ok,string stage){
            if(!ok)throw new Exception(w+"x"+h+" "+fps+" "+duration+" "+interruption+" "+stage);
        }
        selector.BeginSelection();
        Tick(3*fps);
        Require(count==0 && !selector.IsArmed,"initial latch");
        inside=false; Tick(1); inside=true; Tick(fps);
        Require(selector.Progress>0 && selector.Progress<1,"progress");
        switch(interruption){
            case "loss": valid=false;break;
            case "stale": age=1;break;
            case "future": age=-1;break;
            case "missing": Available=false;break;
            case "pause": selector.StopSelection("paused");Tick(3*fps);selector.BeginSelection();break;
            case "cancel": selector.StopSelection("cancelled");Tick(3*fps);Require(!selector.IsSelecting,"stop");selector.BeginSelection();break;
            case "stall": Tick(1,.3f);break;
            case "blocked":
                ballInside=false;Tick(3*fps);
                Require(count==0 && selector.Progress==0,"cursor alone");
                inside=false;ballInside=true;Tick(3*fps);
                Require(count==0 && selector.Progress==0,"ball alone");
                inside=true;Tick(5*fps);
                Require(count==1 && confirmed>=duration,"both inside");
                return;
        }
        Tick(1); valid=true;age=0;Available=true;Tick(3*fps);
        Require(count==0 && selector.Progress==0 && !selector.IsArmed,"held after interruption");
        inside=false;Tick(1);inside=true;Tick(5*fps);
        Require(count==1 && confirmed>=duration && confirmed<duration+1.1f/fps,"single receipt");
    }
}
"@
$count = 0
foreach ($size in @(@(800,600),@(1280,720),@(1920,1080),@(720,1280),@(2560,1440),@(3840,2160))) {
    foreach ($fps in 15,30,60,120) {
        foreach ($duration in 1.5,1.75,2) {
            $reasons = @('loss','stale','future','missing','pause','cancel','stall')
            if ($carry -and $duration -eq 1.5) { $reasons += 'blocked' }
            foreach ($reason in $reasons) {
                [Probe]::new().Run($size[0],$size[1],$fps,$duration,$reason)
                $count++
            }
        }
    }
}
Write-Output "PASS $count synthetic selector scenarios"
