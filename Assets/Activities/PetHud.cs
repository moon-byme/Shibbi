using System;
using Petble.Communication;
using UnityEngine;
using UnityEngine.UI;

namespace Petble.Activities
{
    internal sealed class PetHud
    {
        private static readonly string[] Ids={"rest","affection","give-paw"};
        private const float Spacing=134, RowWidth=384, RowHeight=123;
        private const float PictogramScale=1.16f;
        private readonly RectTransform canvas,root,restItem,affectionItem,pawItem;
        private readonly GameObject[] pendingBadges=new GameObject[Ids.Length];
        private Rect safeArea;
        private Vector2 canvasSize;

        public PetHud(Canvas owner,RectTransform affection,RectTransform givePaw,Sprite restIcon)
        {
            canvas=(RectTransform)owner.transform;
            root=new GameObject("ShibiPanel",typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvas,false);
            root.anchorMin=root.anchorMax=root.pivot=Vector2.zero;
            root.sizeDelta=new Vector2(RowWidth,RowHeight);
            root.SetAsFirstSibling();
            pawItem=givePaw;

            var items=new[]{CopyItem(affection,restIcon),affection,givePaw};
            restItem=items[0];
            affectionItem=items[1];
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
            if(RectTransformUtility.RectangleContainsScreenPoint(restItem,point))request?.Invoke(PetNeedType.Rest);
            else if(RectTransformUtility.RectangleContainsScreenPoint(affectionItem,point))request?.Invoke(PetNeedType.Affection);
            else if(RectTransformUtility.RectangleContainsScreenPoint(pawItem,point))request?.Invoke(PetNeedType.GivePaw);
        }
    }
}
