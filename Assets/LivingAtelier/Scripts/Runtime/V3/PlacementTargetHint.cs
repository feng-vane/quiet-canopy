using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Atelier.V2
{
    // One label for the whole room, not one permanent billboard per silhouette.
    public sealed class PlacementTargetHint : MonoBehaviour
    {
        sealed class Entry
        {
            public TargetSlot slot;
            public ItemDefinition item;
            public GameObject ghost;
            public Vector3 aim,anchor;
        }

        const float Reach=6f,AcquireAngle=12f,RetainAngle=14f,Dwell=.18f;
        readonly List<Entry> entries=new List<Entry>();
        readonly RaycastHit[] blockers=new RaycastHit[32];
        SpatialAtelier app;
        RectTransform plaque;
        GuidanceLayer layers;
        TextMeshProUGUI title,action,detail;
        InputGlyph actionIcon;
        Entry shown,pending;
        float pendingSince,nextScan;
        bool captureHidden;
        public string VisibleTarget=>plaque&&plaque.gameObject.activeSelf?shown?.slot.id:null;

        internal void Bind(SpatialAtelier owner)
        {
            app=owner;
            plaque=(RectTransform)new GameObject("注视虚影 · 同款提示",typeof(RectTransform),typeof(Canvas),typeof(CanvasGroup)).transform;
            plaque.SetParent(transform,false);plaque.gameObject.layer=2;plaque.sizeDelta=new Vector2(480,120);
            plaque.gameObject.SetActive(false);
            var canvas=plaque.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=app.eye;
            var group=plaque.GetComponent<CanvasGroup>();group.interactable=false;group.blocksRaycasts=false;
            // The controller stays active even when this label has never been shown.
            layers=GuidanceLayer.For(gameObject);
            var background=plaque.gameObject.AddComponent<Image>();background.color=new Color(.13f,.22f,.18f,.94f);background.raycastTarget=false;
            layers.Background(background);
            // AtelierSC's CJK line height is about 1.45 times the nominal font size.
            title=Label("名称与编号",9,36,22,new Color(.98f,.97f,.89f));
            action=Label("当前动作",45,32,18,new Color(.96f,.97f,.90f));
            actionIcon=InputGlyph.Make(plaque,app.typeface,layers);
            detail=Label("形态与说明",81,26,14,new Color(.74f,.84f,.76f));
            plaque.gameObject.SetActive(false);
        }

        TextMeshProUGUI Label(string name,float top,float height,float size,Color color)
        {
            var text=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.gameObject.layer=2;text.transform.SetParent(plaque,false);
            var rect=text.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,1);
            rect.anchoredPosition=new Vector2(0,-top);rect.sizeDelta=new Vector2(456,height);
            text.font=app.typeface;text.fontSize=size;text.enableAutoSizing=false;
            text.enableWordWrapping=false;text.color=color;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;
            layers.Text(text);
            return text;
        }

        internal void Add(GameObject ghost,ItemDefinition item,TargetSlot slot)
        {
            var bounds=SpatialVisual.BoundsOf(ghost);
            entries.Add(new Entry{ghost=ghost,item=item,slot=slot,aim=bounds.center,
                anchor=bounds.center+Vector3.up*Mathf.Clamp(bounds.extents.y+.16f,.18f,.36f)});
        }

        public void CaptureVisibility(bool visible)
        {
            captureHidden=!visible;
            if(!visible)Hide();
        }

        void Hide()
        {
            if(plaque&&plaque.gameObject.activeSelf)plaque.gameObject.SetActive(false);
            shown=pending=null;
        }

        bool Eligible(Entry e,float limit,out float angle)
        {
            angle=180;
            if(e==null||!e.ghost||!e.ghost.activeInHierarchy||!app.plan.NeedsPlacement(app.State,e.slot))return false;
            if(app.Mode==SpatialMode.Placement&&app.Drag.Item!=e.item.id)return false;
            var to=e.aim-app.eye.transform.position;
            if(to.sqrMagnitude>Reach*Reach||to.sqrMagnitude<.04f)return false;
            angle=Vector3.Angle(app.eye.transform.forward,to);
            return angle<=limit;
        }

        bool ClearLine(Vector3 point)
        {
            var from=app.eye.transform.position;var delta=point-from;float distance=delta.magnitude;
            if(distance<.08f)return true;
            int count=Physics.RaycastNonAlloc(from,delta/distance,blockers,distance-.06f,
                1|1<<9|1<<SpatialPlan.FloorLayer,QueryTriggerInteraction.Ignore);
            // If the buffer fills, conservatively hide rather than leak the hint through walls.
            if(count==blockers.Length)return false;
            for(int i=0;i<count;i++)
            {
                var collider=blockers[i].collider;
                if(!collider||collider==app.visitor||collider.transform.IsChildOf(app.eye.transform))continue;
                return false;
            }
            return true;
        }

        bool Visible(Entry e)=>ClearLine(e.aim)&&ClearLine(e.anchor);

        void LateUpdate()
        {
            if(!app||app.State==null||app.Panel==null||captureHidden||app.Before||
                (!Application.isFocused&&!app.TestRun)||app.plan.RoomAt(app.visitor.transform.position)!=2||
                app.Panel.IsOpen||(app.Mode!=SpatialMode.Explore&&app.Mode!=SpatialMode.Placement)||
                app.nursery&&(app.nursery.HasCan||app.nursery.HasClock||app.nursery.DialActive))
            {Hide();return;}

            // Occlusion and completion are checked every frame, so a previously visible label
            // never lingers behind a wall, in a menu, or after its silhouette disappears.
            if(shown!=null&&(!Eligible(shown,RetainAngle,out _)||!Visible(shown)))Hide();
            if(Time.unscaledTime>=nextScan)
            {
                nextScan=Time.unscaledTime+.08f;
                Entry best=null;float bestAngle=AcquireAngle;
                foreach(var e in entries)
                {
                    if(!Eligible(e,AcquireAngle,out float angle)||angle>bestAngle||!Visible(e))continue;
                    best=e;bestAngle=angle;
                }
                // A small angular margin prevents two adjacent chairs from flickering.
                if(shown!=null&&Eligible(shown,RetainAngle,out float currentAngle)&&
                    (best==null||currentAngle<=bestAngle+2f))best=shown;
                if(best!=pending){pending=best;pendingSince=Time.unscaledTime;}
                if(pending!=null&&Time.unscaledTime-pendingSince>=Dwell)shown=pending;
                if(shown!=null)UpdateCopy(shown);
            }
            if(shown==null)return;
            var vector=shown.anchor-app.eye.transform.position;
            var anchor=shown.anchor;
            if(shown.item.IsPlant){
                // Keep the mature silhouette and the orbiting butterfly in clear view.
                var screen=app.eye.WorldToViewportPoint(anchor);
                float halfWidth=.5f*plaque.sizeDelta.x/(900f*app.eye.aspect);
                float side=screen.x>.52f?-1:1;
                screen.x=Mathf.Clamp(screen.x+side*(halfWidth+.075f),halfWidth+.015f,1-halfWidth-.015f);
                screen.y=Mathf.Clamp(screen.y,.10f,.90f);
                anchor=app.eye.ViewportToWorldPoint(screen);
            }
            plaque.position=anchor;plaque.rotation=app.eye.transform.rotation;
            // The label stays readable at 2 m and 6 m without becoming a screen-space overlay.
            float scale=2*vector.magnitude*Mathf.Tan(app.eye.fieldOfView*.5f*Mathf.Deg2Rad)/900f;
            plaque.localScale=Vector3.one*scale;
            if(!plaque.gameObject.activeSelf)plaque.gameObject.SetActive(true);
        }

        void UpdateCopy(Entry e)
        {
            title.text=e.item.id+"  ·  "+e.item.title;
            var support=e.slot.onSupport?app.plan.Slot(e.slot.parentSlot):null;
            InputSymbol key=InputSymbol.None;
            if(e.item.IsPlant&&app.Mode==SpatialMode.Explore&&app.State.garden.Find(e.item.id)?.studied!=true&&
               !GuidanceRules.HasLibraryEntry(app.State,e.item.id))
                action.text=app.State.garden.guidance?.observedPlantSlots?.Contains(e.slot.id)==true?"Compare mature plants in the west nursery":"Remember the leaf shape";
            else if(support!=null&&!SpatialPlan.Occupied(app.State,support.id))
                action.text="First place: "+app.Catalog[support.itemId].title;
            else if(app.Mode==SpatialMode.Placement)
            {
                bool snapped=app.Drag.Candidate==e.slot&&app.Drag.Valid;
                key=snapped?InputSymbol.Release:InputSymbol.Wheel;action.text=snapped?"Release to place":"Rotate to match";
            }
            else if(app.State.selectedCatalogIds.Contains(e.item.id))
            {
                bool ready=app.Drag.LibraryRestriction(e.item)==null;
                key=ready?InputSymbol.Middle:InputSymbol.None;action.text=ready?"Open design library":"Grow to maturity first";
            }
            else action.text=e.item.HasCultivation?"Grow and collect this specimen first":"Collect this piece in the gallery";
            float span=action.GetPreferredValues(action.text).x;
            actionIcon.Show(key,(480-span-42)*.5f,0);
            action.rectTransform.anchoredPosition=new Vector2(key==InputSymbol.None?0:22,-45);
            detail.text=e.item.IsPlant?"Mature form / "+e.item.botany.form:"This outline disappears when placed";
        }

        void OnDisable(){Hide();}
        void OnDestroy(){if(layers)layers.Dispose();}
    }
}
