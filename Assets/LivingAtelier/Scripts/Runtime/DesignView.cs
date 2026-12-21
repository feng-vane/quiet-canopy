using System.Collections.Generic;
using UnityEngine;

namespace Atelier
{
    public sealed class DesignView
    {
        public const int InstanceLayer=9;
        readonly Dictionary<string,ItemDefinition> catalog;
        readonly Transform root;
        readonly Dictionary<string,GameObject> live=new Dictionary<string,GameObject>();
        readonly V2.SpatialPlan plan;
        public DesignView(Dictionary<string,ItemDefinition> defs,V2.SpatialPlan layout=null)
        {catalog=defs;plan=layout;root=new GameObject("Current design").transform;}
        public GameObject Get(string id) => id!=null && live.TryGetValue(id,out var o)?o:null;
        public static GameObject Spawn(GameObject prefab,Transform parent=null)
        {var o=Object.Instantiate(prefab,parent);o.name=prefab.name;return o;}
        public static void Retire(GameObject obj)
        {if(!obj)return;obj.SetActive(false);Object.Destroy(obj);}
        public static void Tint(GameObject o,string variant)
        {
            var props=new MaterialPropertyBlock();
            foreach(var r in o.GetComponentsInChildren<Renderer>())
            {
                for(int i=0;i<r.sharedMaterials.Length;i++)
                {
                    var m=r.sharedMaterials[i];if(!m || !m.HasProperty("_BaseColor"))continue;
                    var c=m.GetColor("_BaseColor");
                    if(variant=="Smoked")c*=new Color(.54f,.53f,.50f);
                    else if(variant=="Chalk")c=Color.Lerp(c,new Color(1,.98f,.91f),.65f);
                    props.Clear();props.SetColor("_BaseColor",c);r.SetPropertyBlock(props,i);
                }
            }
        }
        public static void Louvers(GameObject o,float openness)
        {
            foreach(var t in o.GetComponentsInChildren<Transform>())
            {
                if(!t.name.StartsWith("Vane_"))continue;
                var marker=t.GetComponent<VaneRest>();
                if(!marker){marker=t.gameObject.AddComponent<VaneRest>();marker.rest=t.localRotation;}
                var axis=t.parent.InverseTransformDirection(o.transform.up);
                t.localRotation=Quaternion.AngleAxis(Mathf.Lerp(4,77,openness),axis)*marker.rest;
            }
        }
        static void Target(GameObject o,string key,string id,ItemDefinition d,bool plant)
        {
            o.layer=InstanceLayer;var marker=o.AddComponent<Exhibit>();
            marker.itemId=key;marker.instanceId=id;var box=o.AddComponent<BoxCollider>();
            box.size=plant?new Vector3(.48f,.58f,.48f):new Vector3(d.footprint.x,d.height,d.footprint.y);
            box.center=Vector3.up*(plant?.20f:d.height*.5f);
            if(d.floorCover)o.layer=V2.SpatialPlan.FloorLayer;
            if(d.wallMounted){box.center=new Vector3(0,(d.mountHeights.x+d.mountHeights.y)*.5f,d.footprint.y*.5f);box.size=new Vector3(d.footprint.x,d.mountHeights.y-d.mountHeights.x,d.footprint.y);}
        }
        public void Show(DesignDocument state,DesignDocument prior=null)
        {
            foreach(var o in live.Values)Retire(o);live.Clear();
            foreach(var piece in state.placedFurniture)
            {
                var d=catalog[piece.itemId];var obj=Spawn(d.prefab,root);
                obj.transform.SetPositionAndRotation(piece.position,Quaternion.Euler(0,piece.rotationY,0));
                Target(obj,d.id,piece.instanceId,d,false);Tint(obj,piece.materialVariantId);
                if(plan&&plan.surfaces)plan.surfaces.AddDetails(obj,piece.VisualSlot,d.id);
                if(plan&&d.floorCover)obj.transform.localScale=V2.SpatialVisual.CoverScale(d,plan.Size(d,piece.VisualSlot));
                if(d.fusion!=V2.FusionForm.None)
                {
                    var exhibit=obj.GetComponent<V2.FusionGrowth>();
                    exhibit.Present((float)(piece.cultivation?.age??0)/d.botany.days);exhibit.SetLive(d.fusion==V2.FusionForm.Washstand?piece.tapOn:piece.lampEnabled);
                }
                if(d.id=="F04")Louvers(obj,piece.screenOpenness);
                if(d.id=="F05" || d.id=="H02")
                {
                    var l=new GameObject("Warm lamp").AddComponent<Light>();l.transform.SetParent(obj.transform,false);
                    l.transform.localPosition=new Vector3(0,d.id=="H02"?1.46f:1.28f,0);l.type=LightType.Point;l.range=3.4f;
                    l.color=new Color(1,.78f,.52f);l.intensity=piece.lampEnabled?1.8f:0;
                }
                live[piece.instanceId]=obj;
            }
            foreach(var plant in state.placedPlants)
            {
                var def=catalog[plant.plantId];var parent=Get(plant.parentFurnitureInstanceId);
                var node=new GameObject(def.title+" • "+plant.socketId);node.transform.SetParent(parent?parent.transform:root,false);
                if(parent){
                    if(plant.onSurface)node.transform.localPosition=plant.position;
                    else{StudioRules.SocketIndex(plant.socketId,out int i);node.transform.localPosition=catalog[state.Piece(plant.parentFurnitureInstanceId).itemId].sockets[i];}
                    node.transform.localRotation=Quaternion.Euler(0,plant.rotationY,0);}
                else if(plant.onFloor)node.transform.SetPositionAndRotation(plant.position,Quaternion.Euler(0,plant.rotationY,0));
                else node.transform.position=StudioRules.Court[plant.socketId];
                Transform foliageRoot=node.transform;
                if(plant.onFloor||plant.onSurface)
                {
                    var pot=Spawn(catalog["F06"].prefab,node.transform);pot.transform.localScale=Vector3.one*BotanicalCycle.Pot(def);
                BotanicalCycle.FinishPot(pot,def);
                    var soil=new GameObject("种植面");soil.transform.SetParent(node.transform,false);soil.transform.localPosition=Vector3.up*BotanicalCycle.Soil(def);
                    foliageRoot=soil.transform;
                }
                Target(node,def.id,plant.instanceId,def,true);live[plant.instanceId]=node;
                var fresh=Spawn(def.stages[(int)plant.stage],foliageRoot);
                if(state.schemaVersion>=2)
                {
                    // A seedling's interaction surface should fit the plant on view.
                    // The design plan independently reserves its mature canopy.
                    var box=node.GetComponent<BoxCollider>();
                    var bounds=new Bounds();bool first=true;
                    foreach(var renderer in node.GetComponentsInChildren<Renderer>())
                    {
                        var b=renderer.localBounds;
                        var toNode=node.transform.worldToLocalMatrix*renderer.localToWorldMatrix;
                        for(int corner=0;corner<8;corner++)
                        {
                            var v=toNode.MultiplyPoint3x4(new Vector3((corner&1)==0?b.min.x:b.max.x,(corner&2)==0?b.min.y:b.max.y,(corner&4)==0?b.min.z:b.max.z));
                            if(first){bounds=new Bounds(v,Vector3.zero);first=false;}else bounds.Encapsulate(v);
                        }
                    }
                    if(!first){box.center=bounds.center;box.size=bounds.size+Vector3.one*.018f;}
                }
                var old=prior?.Plant(plant.instanceId);
                if(old!=null && old.stage!=plant.stage)
                {
                    var fading=Spawn(def.stages[(int)old.stage],foliageRoot);
                    var blend=node.AddComponent<GrowthBlend>();blend.Begin(fading.transform,fresh.transform);
                }
            }
            Physics.SyncTransforms();
        }
    }
    public sealed class VaneRest : MonoBehaviour {public Quaternion rest;}
    public sealed class GrowthBlend : MonoBehaviour
    {
        Transform oldMesh,newMesh;float t;
        public void Begin(Transform a,Transform b){oldMesh=a;newMesh=b;newMesh.localScale=Vector3.one*.02f;}
        void Update()
        {
            t=Mathf.Min(1,t+Time.unscaledDeltaTime/.48f);
            float q=Mathf.SmoothStep(0,1,t);
            oldMesh.localScale=Vector3.one*(1-q);newMesh.localScale=Vector3.one*Mathf.Max(.02f,q);
            if(t>=1){DesignView.Retire(oldMesh.gameObject);Destroy(this);}
        }
    }
}
