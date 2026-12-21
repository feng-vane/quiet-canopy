using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Atelier.V2
{
    internal sealed class ToolFocusGuide
    {
        const float Width=320,Height=48;
        readonly SpatialAtelier app;
        readonly RectTransform card;
        readonly CanvasGroup group;
        readonly TextMeshProUGUI title,action;
        readonly InputGlyph input;
        CareStation current;
        float appeared;
        public ToolFocusGuide(SpatialAtelier owner)
        {
            app=owner;
            card=(RectTransform)new GameObject("准星全息说明 · 养护工具",typeof(RectTransform),typeof(Canvas),typeof(CanvasGroup)).transform;
            card.SetParent(app.eye.transform,false);card.sizeDelta=new Vector2(Width,Height);
            var canvas=card.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=app.eye;
            group=card.GetComponent<CanvasGroup>();group.interactable=false;group.blocksRaycasts=false;
            var layer=GuidanceLayer.For(card.gameObject);
            var bg=card.gameObject.AddComponent<Image>();bg.color=new Color(.10f,.145f,.125f,.88f);bg.raycastTarget=false;layer.Background(bg);
            title=Label("工具名称",.04f,.46f,18,layer);action=Label("当前操作",.61f,.97f,18,layer);
            input=InputGlyph.Make(card,app.typeface,layer);
            card.gameObject.SetActive(false);
        }
        TextMeshProUGUI Label(string name,float left,float right,float size,GuidanceLayer layer)
        {
            var label=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            var r=label.rectTransform;r.SetParent(card,false);r.anchorMin=new Vector2(left,0);r.anchorMax=new Vector2(right,1);
            r.offsetMin=r.offsetMax=Vector2.zero;label.font=app.typeface;label.fontSize=size;label.enableWordWrapping=false;
            label.alignment=TextAlignmentOptions.MidlineLeft;label.raycastTarget=false;label.color=new Color(.97f,.97f,.90f);
            layer.Text(label);return label;
        }
        public void Hide(){current=null;card.gameObject.SetActive(false);}
        public void CaptureVisibility(bool show){card.gameObject.SetActive(show&&current);}
        public void Show(CareStation station)
        {
            if(!station||station.kind==Instrument.Dock||station.gameObject==app.nursery.HeldInstrument){Hide();return;}
            if(current!=station)
            {
                current=station;appeared=Time.unscaledTime;
                bool water=station.kind==Instrument.Can;title.text=water?"Watering Can":"Time Hourglass";
                bool mounted=!water&&app.nursery.FindDock(app.State.garden.dock);
                input.Show(mounted?InputSymbol.HoldLeft:InputSymbol.Left,151);action.text=mounted?"Hold to remove":"Pick up";
                card.gameObject.SetActive(true);
            }
            float depth=Mathf.Max(.28f,app.eye.nearClipPlane+.065f);
            float height=2*depth*Mathf.Tan(app.eye.fieldOfView*.5f*Mathf.Deg2Rad);
            card.localScale=Vector3.one*Mathf.Min(height/900f,height*app.eye.aspect/(Width+55));
            card.position=app.eye.ViewportToWorldPoint(new Vector3(.62f,.42f,depth));
            group.alpha=Mathf.Clamp01((Time.unscaledTime-appeared+Time.unscaledDeltaTime)/.16f);
        }
    }
}
