using System;
using Petble.Communication;
using Petble.Interaction;
using UnityEngine;
using UnityEngine.UI;

namespace Petble.Activities
{
    internal sealed class PetHud
    {
        private static readonly string[] Ids={"rest","affection","give-paw","music","play"};
        private const float Spacing=134, RowWidth=652, RowHeight=123;
        private const float PictogramScale=1.16f;
        private readonly RectTransform canvas,root,restItem,pawItem;
        private readonly GameObject[] pendingBadges=new GameObject[Ids.Length];
        private Rect safeArea;
        private Vector2 canvasSize;
        private readonly DwellSelector[] selectors=new DwellSelector[4];
        public float Progress => Mathf.Max(selectors[0].Progress,Mathf.Max(selectors[1].Progress,Mathf.Max(selectors[2].Progress,selectors[3].Progress)));
        public bool IsInside => selectors[0].IsInside||selectors[1].IsInside||selectors[2].IsInside||selectors[3].IsInside;
        public void UpdateInteraction(bool available,float seconds,bool prepareWhileBusy=false)
        {
            foreach(var selector in selectors)
            {
                selector.SetDwellSeconds(seconds);
                if(!available)
                {
                    if(prepareWhileBusy)selector.SuspendSelection("menu_body_busy");
                    else selector.StopSelection("menu_unavailable");
                    continue;
                }
                if(!selector.IsSelecting)selector.ResumeSelection();
            }
        }

        public PetHud(Canvas owner,RectTransform affection,RectTransform givePaw,RectTransform music,
            Sprite restIcon,Sprite ballIcon,PointerInputRouter input,Camera camera,Action<PetNeedType> request)
        {
            canvas=(RectTransform)owner.transform;
            root=new GameObject("ShibiPanel",typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvas,false);
            root.anchorMin=root.anchorMax=root.pivot=Vector2.zero;
            root.sizeDelta=new Vector2(RowWidth,RowHeight);
            root.SetAsFirstSibling();
            pawItem=givePaw;

            var items=new[]{CopyItem(affection,restIcon),affection,givePaw,music,CopyItem(affection,ballIcon)};
            restItem=items[0];
            for(int i=0;i<items.Length;i++)
            {
                var item=items[i];
                item.name="Activity-"+Ids[i];
                item.SetParent(root,false);
                item.anchorMin=item.anchorMax=Vector2.zero;
                item.anchoredPosition=new Vector2(58+i*Spacing,58);
                var pictogram=item.Find("Icon").GetComponent<Image>();
                pictogram.rectTransform.sizeDelta*=PictogramScale;
                pictogram.preserveAspect=true;
                pendingBadges[i]=item.Find("Pending").gameObject;
                item.gameObject.SetActive(true);
            }

            var ballItem=items[4];
            var enabledItems=new[]{restItem,pawItem,affection,ballItem};
            var needs=new[]{PetNeedType.Rest,PetNeedType.GivePaw,PetNeedType.Affection,PetNeedType.Play};
            for(int i=0;i<enabledItems.Length;i++)
            {
                var target=enabledItems[i].gameObject.AddComponent<ActivityIconTarget>();
                selectors[i]=enabledItems[i].gameObject.AddComponent<DwellSelector>();
                selectors[i].Configure(input,target,camera,owner);
                var activity=needs[i];
                selectors[i].Selected+=(sample,seconds)=>request?.Invoke(activity);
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

    }
}
