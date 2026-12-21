using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Atelier.V2
{
    public sealed class GardenTargetNote : MonoBehaviour
    {
        Camera eye;Canvas plaque;
        public static void Create(Transform root,SpatialAtelier app,ItemDefinition item,TargetSlot slot)
        {
            var parent=new GameObject("虚影注记 · "+item.id,typeof(RectTransform),typeof(Canvas));
            var rect=(RectTransform)parent.transform;rect.SetParent(root,false);
            float soil=string.IsNullOrEmpty(slot.parentSlot)||slot.onSupport?BotanicalCycle.Soil(item):0;
            rect.localPosition=Vector3.up*(item.height+soil+.19f);
            rect.sizeDelta=new Vector2(242,46);rect.localScale=Vector3.one*.0029f;
            var c=parent.GetComponent<Canvas>();c.renderMode=RenderMode.WorldSpace;c.worldCamera=app.eye;
            var bg=parent.AddComponent<Image>();bg.raycastTarget=false;bg.color=new Color(.20f,.29f,.25f,.84f);
            var t=new GameObject("形态提示",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            t.transform.SetParent(rect,false);t.rectTransform.anchorMin=Vector2.zero;t.rectTransform.anchorMax=Vector2.one;t.rectTransform.offsetMin=t.rectTransform.offsetMax=Vector2.zero;
            t.font=app.typeface;t.fontSize=22;t.color=new Color(.97f,.96f,.86f);t.raycastTarget=false;t.alignment=TextAlignmentOptions.Center;
            t.text="Mature target / "+item.botany.form;
            var note=parent.AddComponent<GardenTargetNote>();note.eye=app.eye;note.plaque=c;
        }
        void LateUpdate()
        {
            if(!eye)return;var v=transform.position-eye.transform.position;plaque.enabled=v.sqrMagnitude<40;
            if(plaque.enabled)transform.rotation=Quaternion.LookRotation(v,Vector3.up);
        }
    }
}
