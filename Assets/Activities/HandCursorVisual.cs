using System;
using UnityEngine;
using UnityEngine.UI;
namespace Petble.Activities
{
    // Same approved palm and sleeve, with an optional orientation for head petting.
    internal sealed class HandCursorVisual : IDisposable
    {
        public Image Hand { get; }
        public Image Cuff { get; }
        private readonly Canvas canvas;
        private readonly bool inverted;
        private Texture2D cuffTexture;
        public HandCursorVisual(Canvas owner,string prefix,Sprite palm,bool invert=false)
        {
            canvas=owner;inverted=invert;
            Hand=Create(prefix+"OpenPalm",palm,new Vector2(99,57));
            Hand.rectTransform.pivot=new Vector2(.60f,.68f);
            Cuff=Create(prefix+"SleeveHem",CreateSleeveHem(),new Vector2(23,28));
            Cuff.transform.SetSiblingIndex(Hand.transform.GetSiblingIndex());
            if(inverted)
            {
                // Match the approved PR orientation: the hand approaches from above with
                // the palm facing down toward the dog.
                Hand.rectTransform.localRotation=Cuff.rectTransform.localRotation=Quaternion.Euler(0,0,180);
            }
            Cuff.rectTransform.anchoredPosition=CuffOffset;
        }
        private Image Create(string name,Sprite sprite,Vector2 size)
        {
            var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(canvas.transform,false);image.rectTransform.sizeDelta=size;
            image.sprite=sprite;image.raycastTarget=false;image.enabled=false;return image;
        }
        private Vector2 CuffOffset
        {
            get
            {
                // The approved palm sprite has its wrist slightly left and
                // below the RectTransform pivot. Keep the sleeve attached to
                // that visual wrist instead of the sprite bounds.
                if(!inverted)return new Vector2(-48f,-8f);
                var offset=new Vector2(Hand.rectTransform.rect.xMin+3,Hand.rectTransform.rect.yMin+16);
                return inverted?-offset:offset;
            }
        }
        public void SetVisible(bool visible){Hand.enabled=Cuff.enabled=visible;}
        public void Place(Vector2 screen,float alpha)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform,screen,null,out var local);
            Hand.rectTransform.anchoredPosition=local;
            Cuff.rectTransform.anchoredPosition=local+CuffOffset;
            Cuff.color=Hand.color=new Color(1,1,1,alpha);
        }
        private Sprite CreateSleeveHem()
        {
            const int size = 48;
            cuffTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            var shade = new Color32(48, 58, 76, 255);
            var light = new Color32(83, 101, 120, 255);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0, Mathf.Abs(x - 23.5f) - 11.5f);
                float dy = Mathf.Max(0, Mathf.Abs(y - 23.5f) - 11.5f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                Color color = Color.Lerp(shade, light, Mathf.Clamp01(y / 47f) * .9f);
                float edgeAlpha = Mathf.Clamp01(11.5f - distance);
                color.a = edgeAlpha;
                pixels[y * size + x] = color;
            }
            cuffTexture.SetPixels32(pixels);
            cuffTexture.Apply(false, true);
            return Sprite.Create(cuffTexture, new Rect(0, 0, size, size), Vector2.one * .5f);
        }

        public void Dispose()
        {
            if(Cuff!=null){UnityEngine.Object.Destroy(Cuff.sprite);UnityEngine.Object.Destroy(Cuff.gameObject);}
            if(Hand!=null)UnityEngine.Object.Destroy(Hand.gameObject);
            if(cuffTexture!=null)UnityEngine.Object.Destroy(cuffTexture);
        }
    }
}
