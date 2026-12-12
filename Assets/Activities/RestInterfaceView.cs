using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Petble.Communication;
using Petble.Interaction;
namespace Petble.Activities
{
    // Presentation only: awards are committed once by ProgressionModel, never by a token arrival.
    // Trilha 2 keeps its achievement effect scoped to this existing HUD view.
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
        [SerializeField] private Sprite affectionPictogram;
        [SerializeField] private Trilha2AchievementAnimation achievementAnimation;
        [SerializeField] private Color completedBarColor=new Color(.58f,.80f,.65f,1);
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
        private readonly List<Image> activeTokenImages=new List<Image>();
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
        private bool achievementTriggered;
        private Color initialBarColor;
        private Sprite initialBarSprite;
        private bool hasInitialBarColor;
        private Trilha2FeedbackAudio feedbackAudio;
        private TMP_Text outcomeText;
        private GameObject outcomeOverlay;
        private bool outcomeShown;
        private bool pendingEnding;
        private CanvasGroup missedRequestGroup;
        private TMP_Text missedRequestLabel;
        private float missedRequestNoticeTime;
        private PetHud hud;
        private Action<PetNeedType> requestFromMenu;
        internal Canvas ActivityCanvas => canvas;
        internal Camera ActivityCamera => worldCamera;
        internal Transform ActivityHead => head;
        internal Sprite ActivityHalo => cursorHalo != null ? cursorHalo.GetComponent<Image>()?.sprite : null;
        internal Image DwellProgressImage => cursorProgress;
        internal Sprite AffectionPictogram { get; private set; }
        internal GivePawActivity GivePaw { get; set; }
        internal AffectionActivity Affection { get; set; }
        public int DisplayedPaws=>displayed;
        public int ArrivedTokens {get;private set;}
        public int ActiveTokens=>animating?grant.Amount-arrived:0;
        public bool HasOutcome=>outcomeShown;
        public void Configure(Canvas owner,Camera camera,Transform anchor,PointerInputRouter input,DwellSelector dwell,RestPoseController rest,ProgressionController progress,InteractionEventLog log)
        {canvas=owner;worldCamera=camera;head=anchor;pointer=input;selector=dwell;pose=rest;progression=progress;eventLog=log;}
        internal void ConfigureHud(PetNeedsController needs,Action<PetNeedType> request)
        {
            requestFromMenu=request;
            if(hud!=null||canvas==null||menuItems==null)return;
            var affection=Array.Find(menuItems,item=>item!=null&&item.name=="Affection");
            var givePaw=Array.Find(menuItems,item=>item!=null&&item.name=="GivePaw");
            if(affection==null||givePaw==null)return;
            AffectionPictogram=affectionPictogram??affection.Find("Icon")?.GetComponent<Image>()?.sprite;
            hud=new PetHud(canvas,affection,givePaw,needs.RestPictogram);
            hud.RefreshBadges(progression?.Model);
        }

        private void OnEnable()
        {
            if(progression!=null){progression.Awarded+=OnAward;progression.Reset+=ResetSessionDisplay;}
            ResetDisplay();
        }
        private void Awake()
        {
            feedbackAudio=GetComponent<Trilha2FeedbackAudio>()??gameObject.AddComponent<Trilha2FeedbackAudio>();
        }
        private void OnDisable()
        {
            if(progression!=null){progression.Awarded-=OnAward;progression.Reset-=ResetSessionDisplay;}
            HideCustomCursor();pointer?.SetCustomCursorActive(false);queue.Clear();animating=false;StopSleepSignals();ReleaseRewardPoseMesh();
            ClearTransientTokenImages();
            displayed=progression!=null&&progression.Model!=null?progression.Model.Total:0;
        }
        public void SetPaused(bool value)=>paused=value;
        private void ResetSessionDisplay()
        {
            ResetDisplay();
        }

        private void ResetDisplay()
        {
            hud?.RefreshBadges(progression?.Model);
            queue.Clear();animating=false;displayed=progression!=null&&progression.Model!=null?progression.Model.Total:0;fill=Mathf.Clamp01((float)displayed/ProgressionController.Goal);ArrivedTokens=0;
            achievementTriggered=false;
            outcomeShown=false;
            pendingEnding=false;
            if(outcomeText!=null){if(Application.isPlaying)Destroy(outcomeText.gameObject);else DestroyImmediate(outcomeText.gameObject);outcomeText=null;}
            if(outcomeOverlay!=null){if(Application.isPlaying)Destroy(outcomeOverlay);else DestroyImmediate(outcomeOverlay);outcomeOverlay=null;}
            if(missedRequestGroup!=null)missedRequestGroup.alpha=0;
            missedRequestNoticeTime=0;
            ClearTransientTokenImages();
            if(barFill!=null&&!hasInitialBarColor){initialBarColor=barFill.color;initialBarSprite=barFill.sprite;hasInitialBarColor=true;}
            achievementAnimation?.ResetToBase(initialBarSprite,initialBarColor);
            if(barFill!=null)
            {
                barFill.color=initialBarColor;
                barFill.fillAmount=fill;
            }
            RefreshCounter();
        }
        private void OnAward(RewardGrant value)
        {
            hud?.RefreshBadges(progression.Model);
            queue.Enqueue(value);
            if(progression.Model!=null&&progression.Model.AccessoryUnlocked&&progression.Model.Total>=ProgressionController.Goal)
            {
                pendingEnding=true;
                TryShowEnding();
            }
        }
        internal void PlayActivitySuccess()=>feedbackAudio?.Play(Trilha2FeedbackAudio.Cue.ActivitySuccess);
        internal void PlayTargetConfirmed()=>feedbackAudio?.Play(Trilha2FeedbackAudio.Cue.TargetConfirmed);
        internal void PlayFeedback(Trilha2FeedbackAudio.Cue cue)=>feedbackAudio?.Play(cue);
        internal void ShowMissedRequest(int missed,int limit)
        {
            if(canvas==null)return;
            if(missedRequestGroup==null)
            {
                var panel=new GameObject("MissedRequestNotice",typeof(RectTransform),typeof(Image),typeof(CanvasGroup));
                panel.transform.SetParent(canvas.transform,false);
                var panelRect=(RectTransform)panel.transform;
                panelRect.anchorMin=panelRect.anchorMax=new Vector2(.5f,1);
                panelRect.pivot=new Vector2(.5f,1);panelRect.anchoredPosition=new Vector2(0,-118);panelRect.sizeDelta=new Vector2(520,92);
                panel.GetComponent<Image>().color=new Color(.22f,.14f,.10f,.94f);
                missedRequestGroup=panel.GetComponent<CanvasGroup>();
                var textObject=new GameObject("MissedRequestLabel",typeof(RectTransform),typeof(TextMeshProUGUI));
                textObject.transform.SetParent(panel.transform,false);
                missedRequestLabel=textObject.GetComponent<TextMeshProUGUI>();
                missedRequestLabel.font=counter!=null?counter.font:null;missedRequestLabel.fontSize=24;missedRequestLabel.alignment=TextAlignmentOptions.Center;
                missedRequestLabel.color=new Color(1f,.88f,.62f,1f);missedRequestLabel.raycastTarget=false;
                var textRect=missedRequestLabel.rectTransform;textRect.anchorMin=Vector2.zero;textRect.anchorMax=Vector2.one;textRect.offsetMin=textRect.offsetMax=Vector2.zero;
            }
            missedRequestLabel.text=$"REQUEST MISSED\\n{Mathf.Max(0,limit-missed)} REMAINING";
            missedRequestNoticeTime=3f;missedRequestGroup.alpha=1;
        }
        internal void ShowSessionEnded(bool timedOut)
        {
            if(outcomeShown)return;
            outcomeShown=true;
            // A session ends after repeated unanswered requests, not because a
            // global play timer expired.
            if(timedOut)
                ShowOutcome("SESSION ENDED\nTRY AGAIN (R)",new Color(1f,.62f,.40f,1f),Trilha2FeedbackAudio.Cue.SessionEnded);
            else
                ShowOutcome("SESSION ENDED\n3 REQUESTS MISSED — PRESS R",new Color(1f,.88f,.62f,1f),Trilha2FeedbackAudio.Cue.SessionEnded);
        }
        private void ShowOutcome(string message,Color color,Trilha2FeedbackAudio.Cue cue)
        {
            feedbackAudio?.Play(cue);
            if(canvas==null)return;
            if(outcomeOverlay!=null)return;
            var go=new GameObject("Trilha2Outcome",typeof(RectTransform),typeof(Trilha2VictoryOverlay));
            outcomeOverlay=go;
            var overlay=go.GetComponent<Trilha2VictoryOverlay>();
            string[] lines=message.Split('\n');
            overlay.Initialize(canvas,counter!=null?counter.font:null,lines.Length>0?lines[0]:message,lines.Length>1?lines[1]:string.Empty,color);
        }
        private void RefreshCounter()
        {
            bool goalReached=displayed>=ProgressionController.Goal;
            if(counter!=null){counter.text=displayed+"/"+ProgressionController.Goal;counter.enabled=!goalReached;}
            if(barFill!=null&&goalReached)
            {
                fill=barFill.fillAmount=1f;
                barFill.color=new Color(.58f,.80f,.65f,1f);
                TryShowEnding();
            }
            if(level!=null)level.text=(progression!=null&&progression.Model!=null&&displayed>=progression.Model.Total?progression.Model.Level:0).ToString();
        }
        private void TryShowEnding()
        {
            if(!pendingEnding||outcomeShown)return;
            if(displayed<ProgressionController.Goal||animating||queue.Count>0)return;
            pendingEnding=false;outcomeShown=true;
            ShowOutcome("CONGRATULATIONS!\nLEVEL COMPLETE",new Color(1f,.80f,.36f,1f),Trilha2FeedbackAudio.Cue.Victory);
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
            if(missedRequestGroup!=null&&missedRequestNoticeTime>0)
            {
                missedRequestNoticeTime-=dt;
                missedRequestGroup.alpha=Mathf.Clamp01(Mathf.Min(1,missedRequestNoticeTime/.35f));
            }
            hud?.Layout();
            var mouse=Mouse.current;
            if(!paused&&Application.isFocused&&mouse!=null&&mouse.leftButton.wasPressedThisFrame)
                HandleActivityMenuClick(mouse.position.ReadValue());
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
            bool hand=GivePaw!=null&&GivePaw.UsesHand;
            bool affectionHand=Affection!=null&&Affection.UsesHand;
            bool cursorVisible=show&&valid&&(!hand||GivePaw.FollowsPointer)&&!affectionHand;
            cursor.gameObject.SetActive(cursorVisible);
            var pawIcon=cursor.Find("Paw");
            if(pawIcon!=null)pawIcon.gameObject.SetActive(!hand&&!affectionHand);
            Vector2 screen=valid?Vector2.Scale(sample.Position,new Vector2(Screen.width,Screen.height)):Vector2.zero;
            bool handVisible=GivePaw!=null&&GivePaw.DrawPointer(valid,screen,show);
            bool affectionVisible=Affection!=null&&Affection.DrawPointer(valid,screen,show);
            pointer.SetCustomCursorActive(cursorVisible||handVisible||affectionVisible);
            if(!show||!valid)return;
            cursor.anchoredPosition=hand?Local(screen):Clamp(Local(screen),48);
            bool hover=selector!=null&&selector.IsInside;
            cursor.localScale=Vector3.Lerp(cursor.localScale,Vector3.one*(hover?1.07f:1),dt*10);
            if(cursorHalo!=null)cursorHalo.localScale=Vector3.one*(hover?1.08f:1);
            if(cursorProgress!=null){cursorProgress.fillAmount=selector!=null?selector.Progress:0;cursorProgress.enabled=selector!=null&&selector.Progress>0;}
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

        internal void HandleActivityMenuClick(Vector2 point)
        {
            if(hud!=null&&hud.HandleClick(point,requestFromMenu))feedbackAudio?.Play(Trilha2FeedbackAudio.Cue.IconClick);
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
            ClearTransientTokenImages();
            ReleaseRewardPoseMesh();
        }
        private void ClearTransientTokenImages()
        {
            for(int i=tokenImages!=null?tokenImages.Length:0;i<activeTokenImages.Count;i++)
            {
                if(activeTokenImages[i]!=null)
                {
                    if(Application.isPlaying)Destroy(activeTokenImages[i].gameObject);else DestroyImmediate(activeTokenImages[i].gameObject);
                }
            }
            activeTokenImages.Clear();
            if(tokenImages!=null)foreach(var item in tokenImages)if(item!=null)item.enabled=false;
        }
        private bool PrepareTokenImages(int amount)
        {
            ClearTransientTokenImages();
            if(tokenImages==null||tokenImages.Length==0||tokenImages[0]==null)return false;
            for(int i=0;i<tokenImages.Length;i++)
                if(tokenImages[i]!=null)activeTokenImages.Add(tokenImages[i]);
            for(int i=activeTokenImages.Count;i<amount;i++)
            {
                var clone=Instantiate(activeTokenImages[0],activeTokenImages[0].transform.parent);
                clone.name=$"RewardToken_Runtime_{i+1}";
                clone.enabled=false;
                activeTokenImages.Add(clone);
            }
            return true;
        }
        private void BeginTokens(RewardGrant value)
        {
            // Synchronize the supplied completion sound with the paw tokens
            // becoming visible in the HUD.
            feedbackAudio?.Play(Trilha2FeedbackAudio.Cue.ActivitySuccess);
            grant=value;clock=0;arrived=0;starts=new Vector2[value.Amount];
            if(!PrepareTokenImages(value.Amount))
            {
                displayed+=value.Amount;ArrivedTokens+=value.Amount;RefreshCounter();return;
            }
            animating=true;
            rewardBodyRect=CurrentRewardBodyRect();Vector2 origin=rewardBodyRect.center;
            Vector2 half=activeTokenImages[0].rectTransform.sizeDelta*.5f;
            const float distanceScale=.6f,gap=12;
            Vector2 radii=new Vector2(Mathf.Max(205*distanceScale,rewardBodyRect.width*.5f+half.x+gap),
                Mathf.Max(255*distanceScale,rewardBodyRect.height*.5f+half.y+gap+floatSeconds*22));
            float[] angles={53,130,193,317};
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
                activeTokenImages[i].enabled=false;activeTokenImages[i].rectTransform.anchoredPosition=starts[i];
            }
        }
        private void UpdateTokens(float dt)
        {
            clock+=dt;
            Vector2 destination=Local(RectTransformUtility.WorldToScreenPoint(null,badge.position));
            for(int i=0;i<grant.Amount;i++)
            {
                var image=activeTokenImages[i];float age=clock-i*tokenStagger;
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
