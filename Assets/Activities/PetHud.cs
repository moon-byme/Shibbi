using System;
using Petble.Communication;
using UnityEngine;
using UnityEngine.UI;

namespace Petble.Activities
{
    internal sealed class PetHud
    {
        private static readonly string[] Ids={"rest","play","affection","give-paw","music"};
        private const float Spacing=108, RowWidth=540, RowHeight=123;
        private const float PictogramScale=1.16f;
        private readonly RectTransform canvas,root,restItem,playItem,affectionItem,pawItem,musicItem;
        private readonly GameObject[] pendingBadges=new GameObject[Ids.Length];
        private int dwellIndex=-1;
        private float dwellElapsed;
        private bool dwellLatched;
        private Rect safeArea;
        private Vector2 canvasSize;

        public PetHud(Canvas owner,RectTransform affection,RectTransform givePaw,RectTransform music,Sprite restIcon,Sprite playIcon)
        {
            canvas=(RectTransform)owner.transform;
            root=new GameObject("ShibiPanel",typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvas,false);
            root.anchorMin=root.anchorMax=root.pivot=Vector2.zero;
            root.sizeDelta=new Vector2(RowWidth,RowHeight);
            root.SetAsFirstSibling();
            pawItem=givePaw;

            var items=new[]{CopyItem(affection,restIcon),CopyItem(music,playIcon),affection,givePaw,music};
            restItem=items[0];
            playItem=items[1];affectionItem=items[2];musicItem=items[4];
            for(int i=0;i<items.Length;i++)
            {
                var item=items[i];
                item.name="Activity-"+Ids[i];
                item.SetParent(root,false);
                item.anchorMin=item.anchorMax=Vector2.zero;
                item.anchoredPosition=new Vector2(54+i*Spacing,58);
                var pictogram=item.Find("Icon").GetComponent<Image>();
                pictogram.rectTransform.sizeDelta*=PictogramScale;
                pictogram.preserveAspect=true;
                pendingBadges[i]=item.Find("Pending").gameObject;
                item.gameObject.SetActive(true);
            }

            Layout();
        }

        public void RefreshBadges(ProgressionModel progress)
        {
            for(int i=0;i<Ids.Length;i++)
                pendingBadges[i].SetActive(progress==null||!progress.IsCompleted(Ids[i]));
        }

        private static RectTransform CopyItem(RectTransform original,Sprite icon)
        {
            var copy=UnityEngine.Object.Instantiate(original);
            var image=copy.Find("Icon").GetComponent<Image>();
            image.sprite=icon;
            return copy;
        }

        public void Layout()
        {
            var safe=Screen.safeArea;
            if(safe==safeArea&&canvas.rect.size==canvasSize)return;
            safeArea=safe;
            canvasSize=canvas.rect.size;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,safe.min,null,out var origin);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,safe.max,null,out var end);
            Vector2 usable=end-origin;
            float scale=Mathf.Min(.83f,Mathf.Min(usable.x*.46f/RowWidth,usable.y*.21f/RowHeight));
            root.localScale=Vector3.one*scale;
            root.anchoredPosition=origin-canvas.rect.min+Vector2.one*16;
        }

        public void HandleClick(Vector2 point,Action<PetNeedType> request)
        {
            int index=GetIndex(point);
            if(index>=0)request?.Invoke(ToNeed(index));
        }
        public void UpdateDwell(Vector2 point,float seconds,Action<PetNeedType> request)
        {
            int next=GetIndex(point);
            if(next!=dwellIndex){dwellIndex=next;dwellElapsed=0;dwellLatched=false;}
            if(next<0){dwellElapsed=0;dwellLatched=false;return;}
            dwellElapsed+=Time.unscaledDeltaTime;
            if(!dwellLatched&&dwellElapsed>=seconds)
            {
                dwellLatched=true;
                request?.Invoke(ToNeed(next));
            }
        }
        private int GetIndex(Vector2 point)
        {
            RectTransform[] items={restItem,playItem,affectionItem,pawItem,musicItem};
            int nearest=-1;float distance=float.PositiveInfinity;
            for(int i=0;i<items.Length;i++)
            {
                float current=Vector2.Distance(RectTransformUtility.WorldToScreenPoint(null,items[i].position),point);
                if(current<distance){distance=current;nearest=i;}
            }
            return distance<=90?nearest:-1;
        }
        private static PetNeedType ToNeed(int index)=>index switch { 0=>PetNeedType.Rest,1=>PetNeedType.Play,2=>PetNeedType.Affection,3=>PetNeedType.GivePaw,_=>PetNeedType.Music };
    }
}
