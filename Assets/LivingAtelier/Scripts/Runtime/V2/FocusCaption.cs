using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Atelier.V2
{
    public sealed class FocusCaption
    {
        readonly Canvas sight,caption;readonly TextMeshProUGUI text;
        readonly Camera camera;readonly RectTransform frame;
        readonly RectTransform progressTrack,progressFill;
        readonly InputGlyph input;
        InputSymbol lastKey;
        bool hidden;
        float measuredWidth=-1,measuredHeight,contentWidth;
        public FocusCaption(Camera camera,TMP_FontAsset font)
        {
            this.camera=camera;
            sight=new GameObject("中心准心",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            sight.renderMode=RenderMode.ScreenSpaceOverlay;
            sight.scaleFactor=SightScale();
            void Stroke(string n,Vector2 size,Color c)
            {
                var r=new GameObject(n,typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();
                r.SetParent(sight.transform,false);r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=size;r.anchoredPosition=Vector2.zero;
                var im=r.GetComponent<Image>();im.color=c;im.raycastTarget=false;
            }
            Stroke("衬底",new Vector2(8,8),new Color(.075f,.105f,.09f,.82f));
            Stroke("焦点",new Vector2(5,5),new Color(.98f,.98f,.89f));
            var rt=new GameObject("短时空间提示",typeof(RectTransform),typeof(Canvas)).GetComponent<RectTransform>();
            frame=rt;
            rt.SetParent(camera.transform,false);rt.localPosition=new Vector3(0,-.32f,1.02f);rt.localScale=Vector3.one*.00105f;rt.sizeDelta=new Vector2(960,60);
            caption=rt.GetComponent<Canvas>();caption.renderMode=RenderMode.WorldSpace;caption.worldCamera=camera;
            var bg=rt.gameObject.AddComponent<Image>();bg.color=new Color(.10f,.18f,.14f,.89f);bg.raycastTarget=false;
            var child=new GameObject("提示文字",typeof(RectTransform)).GetComponent<RectTransform>();child.SetParent(rt,false);child.anchorMin=Vector2.zero;child.anchorMax=Vector2.one;
            child.offsetMin=new Vector2(22,10);child.offsetMax=new Vector2(-22,-10);text=child.gameObject.AddComponent<TextMeshProUGUI>();text.font=font;text.fontSize=27;
            text.enableAutoSizing=false;text.enableWordWrapping=true;text.overflowMode=TextOverflowModes.Overflow;
            text.color=new Color(.97f,.98f,.92f);text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;
            var layer=GuidanceLayer.For(rt.gameObject);layer.Background(bg);layer.Text(text);input=InputGlyph.Make(frame,font,layer);
            progressTrack=new GameObject("浇水进度",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();
            progressTrack.SetParent(rt,false);progressTrack.anchorMin=progressTrack.anchorMax=new Vector2(.5f,0);
            progressTrack.anchoredPosition=new Vector2(0,9);progressTrack.sizeDelta=new Vector2(200,4);
            var trackImage=progressTrack.GetComponent<Image>();trackImage.color=new Color(.54f,.65f,.57f,.5f);trackImage.raycastTarget=false;layer.Background(trackImage);
            progressFill=new GameObject("已浇水",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();
            progressFill.SetParent(progressTrack,false);progressFill.anchorMin=progressFill.anchorMax=progressFill.pivot=new Vector2(0,.5f);
            var fillImage=progressFill.GetComponent<Image>();fillImage.color=new Color(.72f,.90f,.74f);fillImage.raycastTarget=false;layer.Background(fillImage);
            progressTrack.gameObject.SetActive(false);
        }
        static float SightScale()=>Mathf.Clamp(Screen.height/1080f,.90f,1.65f);
        public void Set(string message,float waterFraction=0)=>Set(message,waterFraction,InputSymbol.None);
        internal void Set(string message,float waterFraction,InputSymbol symbol)
        {
            float scaleFactor=SightScale();
            if(!Mathf.Approximately(sight.scaleFactor,scaleFactor))sight.scaleFactor=scaleFactor;
            bool changed=text.text!=message||lastKey!=symbol;lastKey=symbol;
            input.Show(symbol,13);float pad=input.Span>0?input.Span+8:0;
            if(changed)text.text=message;
            // Keep the same readable type size at every aspect ratio. Long feedback wraps
            // inside the camera's safe width instead of shrinking or leaving the viewport.
            float depth=Mathf.Max(.24f,camera.nearClipPlane+.055f);
            float viewHeight=2*depth*Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad);
            float scale=viewHeight/900f;
            float width=Mathf.Min(1020,900*camera.aspect-64);
            if(changed||!Mathf.Approximately(measuredWidth,width))
            {
                measuredWidth=width;
                contentWidth=Mathf.Clamp(text.GetPreferredValues(message??"",Mathf.Infinity,Mathf.Infinity).x+44+pad,pad>0?123:260,width);
                measuredHeight=Mathf.Max(62,text.GetPreferredValues(message??"",contentWidth-44-pad,0).y+24);
            }
            bool watering=waterFraction>0&&waterFraction<1;
            progressTrack.gameObject.SetActive(watering);
            progressTrack.sizeDelta=new Vector2(contentWidth-44,4);
            progressFill.sizeDelta=new Vector2((contentWidth-44)*Mathf.Clamp01(waterFraction),4);
            text.rectTransform.offsetMin=new Vector2(22+pad,watering?19:10);
            float height=measuredHeight+(watering?9:0);
            frame.sizeDelta=new Vector2(contentWidth,height);
            frame.localScale=Vector3.one*scale;
            frame.localPosition=new Vector3(0,-viewHeight*.5f+(height*.5f+58)*scale,depth);
            caption.enabled=!hidden&&!string.IsNullOrEmpty(message);
        }
        public void Hide(bool hide){hidden=hide;sight.enabled=!hide;caption.enabled=!hide && !string.IsNullOrEmpty(text.text);}
    }
}
