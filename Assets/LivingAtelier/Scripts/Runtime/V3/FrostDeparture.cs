using UnityEngine;
namespace Atelier.V2
{
    public sealed class FrostDeparture : MonoBehaviour
    {
        CanvasGroup content;Renderer glass;MaterialPropertyBlock props;float started,alpha,opacity;
        public void Begin(CanvasGroup group,Renderer sheet,float initial)
        {
            content=group;glass=sheet;alpha=group.alpha;opacity=initial;started=Time.unscaledTime;
            props=new MaterialPropertyBlock();
            foreach(var c in GetComponentsInChildren<Collider>())c.enabled=false;
        }
        void Update()
        {
            float t=(Time.unscaledTime-started)/.16f;
            if(t>=1){DesignView.Retire(gameObject);return;}
            content.alpha=alpha*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01(t*1.35f)));
            props.SetFloat("_Reveal",opacity*(1-Mathf.SmoothStep(0,1,t)));glass.SetPropertyBlock(props);
        }
    }
}
