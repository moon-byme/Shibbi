using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Petble.Communication;
using Petble.Interaction;
namespace Petble.Activities
{
    // Presentation only: awards are committed once by ProgressionModel, never by a token arrival.
    public sealed class RestInterfaceView : MonoBehaviour
    {
        [SerializeField] private Canvas canvas;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Transform head;
        [SerializeField] private PointerInputRouter pointer;
        [SerializeField] private DwellSelector selector;
        [SerializeField] private RestPoseController pose;
        [SerializeField] private ProgressionController progression;
        [SerializeField] private InteractionEventLog eventLog;
        [SerializeField] private RectTransform badge,cursor,cursorHalo,zzz;
        [SerializeField] private Image barFill,cursorProgress;
        [SerializeField] private TMP_Text counter,level;
        [SerializeField] private TMP_Text[] sleepLetters;
        [SerializeField,Min(.2f)] private float sleepEmissionInterval=.65f;
        [SerializeField,Min(.5f)] private float sleepLetterLifetime=3;
        [SerializeField] private Vector2 sleepHeadOffset=new Vector2(-25,105);
        [SerializeField] private Vector2 sleepTravel=new Vector2(125,165);
        private Vector2[] sleepStarts;
        private float sleepClock;
        private bool sleepRunning;
        public bool HasSleepSignals=>sleepLetters!=null&&sleepLetters.Length==8&&Array.TrueForAll(sleepLetters,l=>l!=null);
        public int EmittedSleepLetters {get;private set;}
        public bool SleepSignalsFinished {get;private set;}
        public float SleepSignalTime=>sleepClock;
        public int ActiveSleepLetters {get;private set;}
        [SerializeField] private RectTransform[] menuItems;
        [SerializeField] private Image[] tokenImages;
        [SerializeField,Min(.2f)] private float floatSeconds=.65f;
        [SerializeField,Min(.2f)] private float flightSeconds=1.15f;
        [SerializeField,Min(0)] private float tokenStagger=.16f;
        private readonly Queue<RewardGrant> queue=new Queue<RewardGrant>();
        private RewardGrant grant;
        private Vector2[] starts;
        private Mesh rewardPoseMesh;
        private SkinnedMeshRenderer rewardRenderer;
        private readonly List<Vector3> rewardVertices=new List<Vector3>();
        private Rect rewardBodyRect,rewardFaceRect;
        private readonly List<Vector2> rewardProjectedVertices=new List<Vector2>();
        private float clock,pulse,fill,visualTime;
        private int arrived,displayed;
        private bool animating,paused;
        private PetHud hud;
        private Func<bool> canRequestFromMenu;
        [SerializeField,Min(.2f)] private float menuDwellSeconds=1.75f;
        [SerializeField] private Color completedBarColor=new Color(.58f,.80f,.65f,1);
        private Color initialBarColor;
        private Sprite initialBarSprite,completedBarSprite;
        private Texture2D completedBarTexture;
        private bool hasInitialBarColor;
        public float MenuDwellSeconds { get=>menuDwellSeconds; set=>menuDwellSeconds=Mathf.Max(.2f,value); }
        internal Canvas ActivityCanvas => canvas;
        internal Camera ActivityCamera => worldCamera;
        internal PointerInputRouter Pointer => pointer;
        internal Animator PoseAnimator => pose != null ? pose.Animator : null;
        internal Sprite ActivityHalo => cursorHalo != null ? cursorHalo.GetComponent<Image>()?.sprite : null;
        internal GivePawActivity GivePaw { get; set; }
        internal AffectionActivity Affection { get; set; }
        public int DisplayedPaws=>displayed;
        public int ArrivedTokens {get;private set;}
        public int ActiveTokens=>animating?grant.Amount-arrived:0;
        public void Configure(Canvas owner,Camera camera,Transform anchor,PointerInputRouter input,DwellSelector dwell,RestPoseController rest,ProgressionController progress,InteractionEventLog log)
        {canvas=owner;worldCamera=camera;head=anchor;pointer=input;selector=dwell;pose=rest;progression=progress;eventLog=log;}
        internal void ConfigureHud(PetNeedsController needs,Action<PetNeedType> request,Func<bool> available)
        {
            canRequestFromMenu=available;
            if(hud!=null||canvas==null||menuItems==null)return;
            var affection=Array.Find(menuItems,item=>item!=null&&item.name=="Affection");
            var givePaw=Array.Find(menuItems,item=>item!=null&&item.name=="GivePaw");
            var music=Array.Find(menuItems,item=>item!=null&&item.name=="Music");
            if(affection==null||givePaw==null||music==null)return;
            hud=new PetHud(canvas,affection,givePaw,music,needs.RestPictogram,needs.PlayPictogram,pointer,worldCamera,request);
            hud.RefreshBadges(progression?.Model);
        }

        private void OnEnable()
        {
            if(progression!=null){progression.Awarded+=OnAward;progression.Reset+=ResetSessionDisplay;}
            ResetDisplay();
        }
        private void OnDisable()
        {
            if(progression!=null){progression.Awarded-=OnAward;progression.Reset-=ResetSessionDisplay;}
            hud?.UpdateInteraction(false,menuDwellSeconds);HideCustomCursor();pointer?.SetCustomCursorActive(false);queue.Clear();animating=false;StopSleepSignals();ReleaseRewardPoseMesh();
            if(tokenImages!=null)foreach(var item in tokenImages)if(item!=null)item.enabled=false;
            displayed=progression!=null&&progression.Model!=null?progression.Model.Total:0;
        }
        public void SetPaused(bool value)
        { paused=value;hud?.UpdateInteraction(false,menuDwellSeconds); }
        private void ResetSessionDisplay()
        {
            ResetDisplay();
        }

        private void ResetDisplay()
        {
            hud?.RefreshBadges(progression?.Model);hud?.UpdateInteraction(false,menuDwellSeconds);
            queue.Clear();animating=false;displayed=progression!=null&&progression.Model!=null?progression.Model.Total:0;fill=Mathf.Clamp01((float)displayed/ProgressionController.Goal);ArrivedTokens=0;
            if(tokenImages!=null)foreach(var item in tokenImages)if(item!=null)item.enabled=false;
            RefreshCounter();
        }
        private void OnAward(RewardGrant value)
        {
            hud?.RefreshBadges(progression.Model);
            queue.Enqueue(value);
        }
        private void RefreshCounter()
        {
            bool goalReached=displayed>=ProgressionController.Goal;
            if(counter!=null){counter.text=displayed+"/"+ProgressionController.Goal;counter.enabled=!goalReached;}
            if(barFill!=null)
            {
                if(!hasInitialBarColor){initialBarColor=barFill.color;initialBarSprite=barFill.sprite;hasInitialBarColor=true;}
                if(goalReached&&completedBarSprite==null)CreateCompletedBarSprite();
                barFill.sprite=goalReached&&completedBarSprite!=null?completedBarSprite:initialBarSprite;
                barFill.color=goalReached?completedBarColor:initialBarColor;
                if(goalReached)fill=barFill.fillAmount=1;
            }
            if(level!=null)level.text=(progression!=null&&progression.Model!=null?progression.Model.Level:0).ToString();
        }
        private void CreateCompletedBarSprite()
        {
            if(initialBarSprite==null)return;
            // Preserve the approved alpha silhouette; its golden RGB would tint green olive.
            // Read a temporary GPU copy so the asset/importer need not become readable or change.
            var source=initialBarSprite.texture;
            var temporary=RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;
            try
            {
                Graphics.Blit(source,temporary);RenderTexture.active=temporary;
                completedBarTexture=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false)
                    {name="Completed progress alpha",hideFlags=HideFlags.HideAndDontSave};
                completedBarTexture.ReadPixels(new Rect(0,0,source.width,source.height),0,0);
                var pixels=completedBarTexture.GetPixels32();
                for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(255,255,255,pixels[i].a);
                completedBarTexture.SetPixels32(pixels);completedBarTexture.Apply(false,true);
                var rect=initialBarSprite.rect;
                var pivot=Vector2.Scale(initialBarSprite.pivot,new Vector2(1/rect.width,1/rect.height));
                completedBarSprite=Sprite.Create(completedBarTexture,rect,pivot,initialBarSprite.pixelsPerUnit,
                    0,SpriteMeshType.FullRect,initialBarSprite.border);
                completedBarSprite.hideFlags=HideFlags.HideAndDontSave;
            }
            finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(temporary);}
        }
        private Vector2 Local(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform,screen,null,out var point);return point;
        }
        private Vector2 Clamp(Vector2 point,float padding)
        {
            Rect safe=Screen.safeArea;Vector2 low=Local(safe.min)+Vector2.one*padding,high=Local(safe.max)-Vector2.one*padding;
            return new Vector2(Mathf.Clamp(point.x,low.x,high.x),Mathf.Clamp(point.y,low.y,high.y));
        }
        private void LateUpdate()
        {
            if(canvas==null){pointer?.SetCustomCursorActive(false);return;}
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);if(!paused)visualTime+=dt;
            hud?.Layout();
            hud?.UpdateInteraction(!paused&&canRequestFromMenu!=null&&canRequestFromMenu(),menuDwellSeconds,
                prepareWhileBusy:!paused&&pose!=null&&pose.Ready);
            UpdateCursor(dt);
            UpdateSleepSignals(dt);
            if(paused)return;
            if(!animating&&queue.Count>0)BeginTokens(queue.Dequeue());
            if(animating)UpdateTokens(dt);
            pulse=Mathf.MoveTowards(pulse,0,dt*2);
            if(badge!=null)badge.localScale=Vector3.one*(1+.06f*Mathf.Sin(pulse*Mathf.PI));
            fill=Mathf.MoveTowards(fill,Mathf.Clamp01((float)displayed/ProgressionController.Goal),dt*.5f);
            if(barFill!=null)barFill.fillAmount=fill;
        }
        public void BeginSleepSignals()
        {
            StopSleepSignals();SleepSignalsFinished=false;EmittedSleepLetters=0;sleepClock=0;
            if(sleepLetters==null||sleepLetters.Length==0||head==null||worldCamera==null||canvas==null)return;
            sleepStarts=new Vector2[sleepLetters.Length];sleepRunning=true;
            if(zzz!=null)zzz.gameObject.SetActive(true);
        }
        public void StopSleepSignals()
        {
            sleepRunning=false;SleepSignalsFinished=false;ActiveSleepLetters=0;
            if(sleepLetters!=null)foreach(var letter in sleepLetters)if(letter!=null)letter.enabled=false;
        }
        private void UpdateSleepSignals(float dt)
        {
            if(!sleepRunning||paused)return;
            sleepClock+=dt;ActiveSleepLetters=0;
            for(int i=0;i<sleepLetters.Length;i++)
            {
                float age=sleepClock-i*sleepEmissionInterval;
                var letter=sleepLetters[i];if(letter==null||age<0)continue;
                if(i>=EmittedSleepLetters)
                {
                    Vector3 screen=worldCamera.WorldToScreenPoint(head.position);
                    // Keep the entire straight path inside the safe area.
                    Vector2 start=Local(screen)+sleepHeadOffset;
                    Vector2 end=Clamp(start+sleepTravel,55);
                    sleepStarts[i]=Clamp(end-sleepTravel,55);EmittedSleepLetters=i+1;
                }
                if(age>=sleepLetterLifetime){letter.enabled=false;continue;}
                float t=Mathf.Clamp01(age/sleepLetterLifetime);
                letter.enabled=true;ActiveSleepLetters++;
                letter.rectTransform.anchoredPosition=sleepStarts[i]+sleepTravel*t;
                letter.rectTransform.localScale=Vector3.one*Mathf.Lerp(.65f,1.25f,t);
                Color color=letter.color;
                color.a=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.18f))*(1-Mathf.SmoothStep(0,1,t));letter.color=color;
            }
            if(EmittedSleepLetters==sleepLetters.Length&&ActiveSleepLetters==0)
            {sleepRunning=false;SleepSignalsFinished=true;}
        }
        private void UpdateCursor(float dt)
        {
            if(pointer==null||cursor==null){pointer?.SetCustomCursorActive(false);return;}
            var sample=pointer.ReadSample();bool valid=sample.IsFresh(Time.realtimeSinceStartupAsDouble);
            bool show=Application.isFocused;
            bool pawHand=GivePaw!=null&&GivePaw.UsesHand;
            bool affectionHand=Affection!=null&&Affection.UsesHand;
            bool hand=pawHand||affectionHand;
            bool follows= pawHand?GivePaw.FollowsPointer:affectionHand&&Affection.FollowsPointer;
            bool cursorVisible=show&&valid&&(!hand||follows);
            cursor.gameObject.SetActive(cursorVisible);
            if(cursorHalo!=null)
                cursorHalo.gameObject.SetActive(cursorVisible&&!hand);
            var pawIcon=cursor.Find("Paw");
            if(pawIcon!=null)pawIcon.gameObject.SetActive(!hand);
            Vector2 screen=valid?Vector2.Scale(sample.Position,new Vector2(Screen.width,Screen.height)):Vector2.zero;
            bool handVisible=GivePaw!=null&&GivePaw.DrawPointer(valid,screen,show);
            handVisible|=Affection!=null&&Affection.DrawPointer(valid,screen,show);
            pointer.SetCustomCursorActive(cursorVisible||handVisible);
            // Keep progress derived from shared selectors even while the cursor is hidden on focus loss.
            if(cursorProgress!=null){cursorProgress.fillAmount=Mathf.Max(selector!=null?selector.Progress:0,hud!=null?hud.Progress:0);cursorProgress.enabled=cursorProgress.fillAmount>0;}
            if(!show||!valid)return;
            cursor.anchoredPosition=hand?Local(screen):Clamp(Local(screen),48);
            bool hover=(selector!=null&&selector.IsInside)||(hud!=null&&hud.IsInside);
            cursor.localScale=Vector3.Lerp(cursor.localScale,Vector3.one*(hover?1.07f:1),dt*10);
            if(cursorHalo!=null&&cursorHalo.gameObject.activeSelf)cursorHalo.localScale=Vector3.one*(hover?1.08f:1);
        }
        private void OnApplicationFocus(bool focused)
        {
            if(!focused)HideCustomCursor();
        }

        private void HideCustomCursor()
        {
            if(cursor!=null)cursor.gameObject.SetActive(false);
            GivePaw?.DrawPointer(false,Vector2.zero,false);
            Affection?.DrawPointer(false,Vector2.zero,false);
        }


        private Rect CurrentRewardBodyRect()
        {
            if(rewardRenderer==null&&pose!=null&&pose.Animator!=null)rewardRenderer=pose.Animator.GetComponentInChildren<SkinnedMeshRenderer>();
            if(rewardRenderer!=null)
            {
                if(rewardPoseMesh==null)rewardPoseMesh=new Mesh{name="RewardPoseSnapshot",hideFlags=HideFlags.HideAndDontSave};
                // Read the current deformed pose once per reward, compensating the imported Renderer scale.
                rewardRenderer.BakeMesh(rewardPoseMesh,true);rewardPoseMesh.GetVertices(rewardVertices);
                Vector2 min=new Vector2(float.PositiveInfinity,float.PositiveInfinity),max=-min;
                rewardProjectedVertices.Clear();
                foreach(var vertex in rewardVertices)
                {
                    Vector3 point=worldCamera.WorldToScreenPoint(rewardRenderer.transform.TransformPoint(vertex));
                    if(point.z<=0)continue;
                    Vector2 local=Local(point);rewardProjectedVertices.Add(local);
                    min=Vector2.Min(min,local);max=Vector2.Max(max,local);
                }
                if(!float.IsInfinity(min.x))
                {
                    Vector2 faceMin=new Vector2(float.PositiveInfinity,float.PositiveInfinity),faceMax=-faceMin;
                    foreach(var joint in head.GetComponentsInChildren<Transform>(true))
                    {Vector2 point=Local(worldCamera.WorldToScreenPoint(joint.position));faceMin=Vector2.Min(faceMin,point);faceMax=Vector2.Max(faceMax,point);}
                    rewardFaceRect=Rect.MinMaxRect(faceMin.x-12,faceMin.y-12,faceMax.x+12,faceMax.y+12);
                    return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
                }
            }
            Vector2 fallback=Local(worldCamera.WorldToScreenPoint(head.position));
            return new Rect(fallback-new Vector2(120,70),new Vector2(240,140));
        }
        private void ReleaseRewardPoseMesh()
        {
            if(rewardPoseMesh==null)return;
            if(Application.isPlaying)Destroy(rewardPoseMesh);else DestroyImmediate(rewardPoseMesh);
            rewardPoseMesh=null;
        }
        private void OnDestroy()
        {
            ReleaseRewardPoseMesh();
            if(completedBarSprite!=null)Destroy(completedBarSprite);
            if(completedBarTexture!=null)Destroy(completedBarTexture);
        }
        private void BeginTokens(RewardGrant value)
        {
            if(tokenImages.Length<value.Amount)
            {
                int previous=tokenImages.Length;
                Array.Resize(ref tokenImages,value.Amount);
                for(int i=previous;i<value.Amount;i++)
                {
                    tokenImages[i]=Instantiate(tokenImages[0],tokenImages[0].transform.parent);
                    tokenImages[i].name="RewardPaw"+(i+1);tokenImages[i].enabled=false;
                }
            }
            grant=value;clock=0;arrived=0;animating=true;starts=new Vector2[value.Amount];
            rewardBodyRect=CurrentRewardBodyRect();Vector2 origin=rewardBodyRect.center;
            Vector2 half=tokenImages[0].rectTransform.sizeDelta*.5f;
            const float distanceScale=.6f,gap=12;
            Vector2 radii=new Vector2(Mathf.Max(205*distanceScale,rewardBodyRect.width*.5f+half.x+gap),
                Mathf.Max(255*distanceScale,rewardBodyRect.height*.5f+half.y+gap+floatSeconds*22));
            float[] angles={53,130,193,317,255};
            for(int i=0;i<value.Amount;i++)
            {
                float angle=angles[i%angles.Length]*Mathf.Deg2Rad;
                Vector2 offset=new Vector2(Mathf.Cos(angle)*radii.x,Mathf.Sin(angle)*radii.y);
                for(int attempt=0;attempt<12;attempt++)
                {
                    Vector2 point=origin+offset;
                    Rect faceCheck=new Rect(point-half,half*2);
                    Vector2 coreHalf=half*.65f+Vector2.one*4;
                    Rect bodyCheck=new Rect(point-coreHalf,coreHalf*2+Vector2.up*(floatSeconds*22));
                    bool blocked=faceCheck.Overlaps(rewardFaceRect);
                    if(!blocked)foreach(var vertex in rewardProjectedVertices)if(bodyCheck.Contains(vertex)){blocked=true;break;}
                    if(!blocked)break;
                    offset*=1.06f;
                }
                starts[i]=origin+offset;
            }
            // Move the complete group at screen edges so clamping cannot merge two paws.
            Vector2 low=Local(Screen.safeArea.min)+Vector2.one*80,high=Local(Screen.safeArea.max)-Vector2.one*80;
            Vector2 groupMin=starts[0],groupMax=starts[0];
            foreach(var point in starts){groupMin=Vector2.Min(groupMin,point);groupMax=Vector2.Max(groupMax,point);}
            Vector2 shift=Vector2.Max(low-groupMin,Vector2.zero)+Vector2.Min(high-groupMax,Vector2.zero);
            for(int i=0;i<value.Amount;i++)
            {
                starts[i]+=shift;
                tokenImages[i].enabled=false;tokenImages[i].rectTransform.anchoredPosition=starts[i];
            }
        }
        private void UpdateTokens(float dt)
        {
            clock+=dt;
            Vector2 destination=Local(RectTransformUtility.WorldToScreenPoint(null,badge.position));
            for(int i=0;i<grant.Amount;i++)
            {
                var image=tokenImages[i];float age=clock-i*tokenStagger;
                if(age<0)continue;
                if(age>=floatSeconds+flightSeconds)
                {
                    if(image.enabled)
                    {
                        image.enabled=false;arrived++;ArrivedTokens++;displayed++;pulse=1;RefreshCounter();
                        eventLog?.Record(grant.CompletionId,"reward_token_arrived",pointer.ReadSample(),0,(i+1)+"/"+grant.Amount,grant.ActivityId);
                    }
                    continue;
                }
                image.enabled=true;float travel=Mathf.Clamp01((age-floatSeconds)/flightSeconds);
                Vector2 start=starts[i]+Vector2.up*(Mathf.Min(age,floatSeconds)*22);
                Vector2 control=(start+destination)*.5f+Vector2.up*90;
                float eased=travel*travel*(3-2*travel);
                image.rectTransform.anchoredPosition=(1-eased)*(1-eased)*start+2*(1-eased)*eased*control+eased*eased*destination;
                image.rectTransform.localScale=Vector3.one*Mathf.Lerp(1,.7f,travel);
                image.color=new Color(1,1,1,Mathf.Clamp01(age/.18f));
            }
            if(arrived>=grant.Amount){animating=false;RefreshCounter();}
        }
    }
}
