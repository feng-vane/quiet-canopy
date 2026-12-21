using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Atelier.V2
{
    internal sealed class SpatialCues
    {
        internal const string RootName="空间引导";
        readonly SpatialAtelier app;
        readonly Transform root;
        readonly RectTransform key;
        readonly TextMeshProUGUI text;
        readonly CanvasGroup group;
        readonly InputGlyph input;
        readonly ButterflyFlight flight;
        readonly Material outline,lineMaterial;
        MeshFilter[] parts=Array.Empty<MeshFilter>();
        Exhibit focused;
        float since;
        bool recalled,requested;
        public SpatialCues(SpatialAtelier owner)
        {
            app=owner;
            root=new GameObject(RootName).transform;root.SetParent(app.transform,false);
            var finishes=UnityEngine.Object.FindObjectOfType<PavilionDaylight>();
            outline=finishes?finishes.guideOutline:null;
            lineMaterial=new Material(Shader.Find("Sprites/Default")){hideFlags=HideFlags.HideAndDontSave};
            flight=new ButterflyFlight(owner,root,lineMaterial);
            key=(RectTransform)new GameObject("操作键位",typeof(RectTransform),typeof(Canvas),typeof(CanvasGroup)).transform;
            key.SetParent(root,false);var canvas=key.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=app.eye;
            group=key.GetComponent<CanvasGroup>();group.interactable=false;group.blocksRaycasts=false;
            var layer=GuidanceLayer.For(root.gameObject);
            var back=key.gameObject.AddComponent<Image>();back.color=new Color(.10f,.135f,.12f,.87f);back.raycastTarget=false;layer.Background(back);
            text=new GameObject("动作",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(key,false);text.rectTransform.anchorMin=Vector2.zero;text.rectTransform.anchorMax=Vector2.one;
            text.rectTransform.offsetMin=text.rectTransform.offsetMax=Vector2.zero;text.font=app.typeface;text.fontSize=20;
            text.alignment=TextAlignmentOptions.Center;text.enableWordWrapping=false;text.raycastTarget=false;
            text.color=new Color(.97f,.97f,.90f);layer.Text(text);
            text.alignment=TextAlignmentOptions.MidlineLeft;input=InputGlyph.Make(key,app.typeface,layer);
            Hide();
        }

        public void Pulse(bool manual=false){since=Time.unscaledTime;recalled=manual;requested=manual;}
        public void Hide()
        {
            root.gameObject.SetActive(false);key.gameObject.SetActive(false);
            focused=null;
        }
        public void ResetFlight(){recalled=requested=false;flight.Reset();}
        public void Dispose(){flight.Dispose();if(root)UnityEngine.Object.Destroy(root.gameObject);if(lineMaterial)UnityEngine.Object.Destroy(lineMaterial);}
        public void Draw(GuidanceStep step,Vector3? destination,string action,InputSymbol control,bool showKeys)
        {
            root.gameObject.SetActive(true);
            flight.Draw(destination,recalled);recalled=false;
            if(!showKeys||app.Targets.HintTarget!=null){key.gameObject.SetActive(false);focused=null;return;}
            var hit=app.LookAtExhibit();
            if(hit!=focused)
            {
                focused=hit;parts=hit?hit.GetComponentsInChildren<MeshFilter>().Where(p=>p.TryGetComponent<MeshRenderer>(out var r)&&
                    r.enabled&&!p.GetComponent<TMP_Text>()&&p.GetComponentInParent<Exhibit>()==hit).ToArray():Array.Empty<MeshFilter>();
            }
            bool invite=!flight.Summoned;
            bool basics=step==GuidanceStep.Move||step==GuidanceStep.Look;
            float age=Time.unscaledTime-since;
            float fade=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.28f))*Mathf.Clamp01((5.8f-age)/1.0f);
            if(focused&&outline)
                foreach(var part in parts)
                {
                    if(!part||!part.gameObject.activeInHierarchy||!part.sharedMesh)continue;
                    for(int sub=0;sub<part.sharedMesh.subMeshCount;sub++)
                        Graphics.DrawMesh(part.sharedMesh,part.transform.localToWorldMatrix,outline,2,app.eye,sub,null,ShadowCastingMode.Off,false);
                }
            Vector2 screen=new Vector2(.5f,.29f);string label=null;
            bool showFocus=focused&&(focused.isSample||!basics)&&(!requested||age>=5.8f);
            if(showFocus)
            {
                bool fixedPiece=!focused.isSample;
                bool profile=focused.isSample&&app.Catalog[focused.itemId].HasCultivation&&!app.nursery.ReadyToCollect(app.Catalog[focused.itemId]);
                control=fixedPiece?InputSymbol.E:profile?InputSymbol.Left:InputSymbol.HoldLeft;
                label=fixedPiece?"Inspect":profile?"Read":"Hold to collect";
                var p=app.eye.WorldToViewportPoint(app.Aim.GetPoint(Mathf.Clamp(Vector3.Distance(app.eye.transform.position,focused.transform.position),.4f,SpatialPlan.Reach)));
                screen=new Vector2(Mathf.Clamp(p.x+.095f,.16f,.80f),Mathf.Clamp(p.y-.07f,.20f,.77f));
            }
            else if(age<5.8f&&!requested)label=action;
            if(requested&&age<2.0f&&flight.Flying&&flight.HasPath)
            {
                control=InputSymbol.None;
                Vector3 leg=flight.NextTurn-app.visitor.transform.position;
                Vector3 heading=Vector3.ProjectOnPlane(app.eye.transform.forward,Vector3.up);
                float turn=Vector3.SignedAngle(heading,Vector3.ProjectOnPlane(leg,Vector3.up),Vector3.up);
                label=Mathf.Abs(turn)>125?"Turn to follow the butterfly":turn>52?"Turn right  →":turn< -52?"←  Turn left":null;
            }
            if(invite&&!showFocus){control=InputSymbol.G;label="Call butterfly";}
            bool show=!string.IsNullOrEmpty(label);key.gameObject.SetActive(show);
            if(show)
            {
                input.Show(control,12);float textLeft=12+input.Span+(input.Span>0?7:0);
                if(text.text!=label)text.text=label;
                float labelWidth=Mathf.Ceil(text.preferredWidth)+2;
                float x=textLeft+labelWidth+13;
                text.rectTransform.anchorMin=text.rectTransform.anchorMax=new Vector2(0,.5f);
                text.rectTransform.pivot=new Vector2(0,.5f);text.rectTransform.anchoredPosition=new Vector2(textLeft,0);
                text.rectTransform.sizeDelta=new Vector2(labelWidth,43);
                float w=x;key.sizeDelta=new Vector2(w,50);
                float depth=Mathf.Max(.28f,app.eye.nearClipPlane+.065f),h=2*depth*Mathf.Tan(app.eye.fieldOfView*.5f*Mathf.Deg2Rad);
                key.localScale=Vector3.one*Mathf.Min(h/900f,h*app.eye.aspect/(w+40));
                key.SetPositionAndRotation(app.eye.ViewportToWorldPoint(new Vector3(screen.x,screen.y,depth)),app.eye.transform.rotation);
                group.alpha=invite||showFocus?1:fade;
            }
        }
    }
}
