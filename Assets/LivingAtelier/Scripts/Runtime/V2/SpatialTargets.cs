using System.Collections.Generic;
using UnityEngine;

namespace Atelier.V2
{
    public sealed class SpatialTargets
    {
        readonly SpatialAtelier app;
        readonly Dictionary<string,GameObject> silhouettes=new Dictionary<string,GameObject>();
        readonly Dictionary<string,Renderer[]> outlines=new Dictionary<string,Renderer[]>();
        readonly PlacementTargetHint targetHint;
        TargetSlot bright;bool seated;
        public SpatialTargets(SpatialAtelier owner)
        {
            app=owner;var parent=new GameObject("训练 / 可见目标").transform;
            if(app.plan.Residence){targetHint=parent.gameObject.AddComponent<PlacementTargetHint>();targetHint.Bind(app);}
            foreach(var s in app.plan.slots)
            {
                if(s.installed)continue;
                var d=app.Catalog[s.itemId];
                var o=SpatialVisual.Copy(d,app.Catalog["F06"],d.IsPlant&&(string.IsNullOrEmpty(s.parentSlot)||s.onSupport),out _,app.nursery&&d.IsPlant?(int)s.plantStage:0,s.displayAge);
                if(app.plan.surfaces)app.plan.surfaces.AddDetails(o,s.id,d.id);
                o.name="目标 / "+s.id;o.transform.SetParent(parent);o.transform.SetPositionAndRotation(s.position,Quaternion.Euler(0,s.yaw,0));
                if(d.floorCover)o.transform.localScale=SpatialVisual.CoverScale(d,app.plan.Size(d,s.id));
                var accents=new List<(Renderer renderer,int index, Color color)>();
                if(app.nursery && d.IsPlant)
                {
                    foreach(var r in o.GetComponentsInChildren<MeshRenderer>())
                    for(int i=0;i<r.sharedMaterials.Length;i++)
                    {
                        var m=r.sharedMaterials[i];if(m && (m.name=="BotLilac"||m.name=="BotWhite"||m.name=="BotEmber"||m.name=="BotGold"||m.name=="Clay"))
                            accents.Add((r,i,m.name=="Clay"?new Color(.47f,.55f,.47f,.82f):m.name=="BotLilac"?new Color(.72f,.62f,.77f,.92f):new Color(.88f,.81f,.68f,.86f)));
                    }
                }
                SpatialVisual.Glass(o,d.floorCover?app.plan.surfaces.rugProjection:app.targetGlass,d);
                if(d.floorCover||d.id=="F14")
                {
                    var edge=new GameObject("虚影轮廓").AddComponent<LineRenderer>();edge.transform.SetParent(o.transform,false);
                    var half=d.footprint*.5f;edge.loop=true;edge.useWorldSpace=false;edge.widthMultiplier=.014f;edge.positionCount=4;
                    if(d.floorCover)edge.SetPositions(new[]{new Vector3(-half.x,.018f,-half.y),new Vector3(-half.x,.018f,half.y),new Vector3(half.x,.018f,half.y),new Vector3(half.x,.018f,-half.y)});
                    else{float y=d.height*.5f,z=d.footprint.y;edge.SetPositions(new[]{new Vector3(-half.x,-y,z),new Vector3(-half.x,y,z),new Vector3(half.x,y,z),new Vector3(half.x,-y,z)});}
                    edge.sharedMaterial=app.targetGlass;edge.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;edge.receiveShadows=false;
                }
                foreach(var a in accents){var block=new MaterialPropertyBlock();block.SetColor("_ShapeAccent",a.color);a.renderer.SetPropertyBlock(block,a.index);}
                if(app.nursery&&d.IsPlant)
                {
                    var ring=new GameObject("植物目标 · 接触环").AddComponent<LineRenderer>();ring.transform.SetParent(o.transform,false);
                    ring.useWorldSpace=false;ring.loop=true;ring.widthMultiplier=.021f;ring.positionCount=64;ring.sharedMaterial=app.nursery.groundInk;
                    float radius=string.IsNullOrEmpty(s.parentSlot)?.13f+BotanicalCycle.Pot(d)*.40f:.22f;
                    for(int k=0;k<64;k++){float a=k*Mathf.PI/32;ring.SetPosition(k,new Vector3(Mathf.Cos(a)*radius,.033f,Mathf.Sin(a)*radius));}
                }
                // A ground chevron gives asymmetric furniture and small plants an explicit forward direction.
                if(string.IsNullOrEmpty(s.parentSlot)&&!d.floorCover&&!d.wallMounted)
                {
                    var line=new GameObject("朝向").AddComponent<LineRenderer>();line.transform.SetParent(o.transform,false);
                    line.useWorldSpace=false;line.widthMultiplier=.029f;line.positionCount=3;line.sharedMaterial=app.targetGlass;
                    float z=d.footprint.y*.5f+.13f;line.SetPositions(new[]{new Vector3(-.12f,.038f,z),new Vector3(0,.038f,z+.14f),new Vector3(.12f,.038f,z)});
                }
                silhouettes[s.id]=o;outlines[s.id]=o.GetComponentsInChildren<Renderer>();
                if(targetHint&&s.room==2)targetHint.Add(o,d,s);
                else if(app.nursery&&d.IsPlant)GardenTargetNote.Create(o.transform,app,d,s);
            }
        }
        public bool Visible(string id)=>silhouettes.TryGetValue(id,out var ghost)&&ghost.activeSelf;
        public string HintTarget=>targetHint?targetHint.VisibleTarget:null;
        public void CaptureVisibility(bool visible){if(targetHint)targetHint.CaptureVisibility(visible);}
        public void Apply()
        {
            int unlocked=app.plan.Unlocked(app.State);
            for(int i=0;i<app.doors.Length;i++)app.doors[i].SetActive(unlocked<i+1);
            foreach(var s in app.plan.slots)
                if(!s.installed)silhouettes[s.id].SetActive((app.plan.surfaces||s.room==unlocked)&&app.plan.NeedsPlacement(app.State,s));
        }
        public void Highlight(TargetSlot s)
        {
            bool aligned=s!=null && app.Drag.Valid;
            if(bright==s && aligned==seated)return;
            void Set(TargetSlot t,Material m)
            {if(t!=null)foreach(var r in outlines[t.id]){var mat=m==app.targetGlass&&app.Catalog[t.itemId].floorCover&&!(r is LineRenderer)?app.plan.surfaces.rugProjection:m;var list=r.sharedMaterials;for(int i=0;i<list.Length;i++)list[i]=mat;r.sharedMaterials=list;}}
            if(bright!=null)foreach(var r in outlines[bright.id])r.enabled=true;
            Set(bright,app.targetGlass);bright=s;seated=aligned;Set(bright,app.activeGlass);
            if(seated)foreach(var r in outlines[bright.id])r.enabled=r is LineRenderer;
        }
    }
}
