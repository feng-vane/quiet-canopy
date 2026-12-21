using UnityEngine;
using UnityEngine.Rendering;

namespace Atelier.V2
{
    public static class SpatialVisual
    {
        public static Vector3 CoverScale(ItemDefinition d,Vector2 size)=>new Vector3(size.x/d.footprint.x,1,size.y/d.footprint.y);
        public static void Glass(GameObject o,Material mat,ItemDefinition item=null)
        {
            foreach(var t in o.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
            foreach(var c in o.GetComponentsInChildren<Collider>(true))c.enabled=false;
            foreach(var l in o.GetComponentsInChildren<Light>(true))l.enabled=false;
            foreach(var r in o.GetComponentsInChildren<Renderer>(true))
            {
                // Several opaque shells make up the real display. Drawing them all in
                // projection would stack their alpha until the screen looked solid.
                if(item&&item.id=="F14"&&r is MeshRenderer&&r.name!="Display glass"&&r.name!="Lower sound rail"&&r.name!="Status light")
                {r.gameObject.SetActive(false);continue;}
                var slots=r.sharedMaterials;
                for(int i=0;i<slots.Length;i++){slots[i]=mat;r.SetPropertyBlock(null,i);}
                r.sharedMaterials=slots;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                if(item&&item.id=="F14"&&r.name=="Display glass")
                {
                    var tint=mat.GetColor("_BaseColor");tint.a*=.52f;
                    var block=new MaterialPropertyBlock();block.SetColor("_BaseColor",tint);r.SetPropertyBlock(block);
                }
            }
        }
        public static GameObject Copy(ItemDefinition d,ItemDefinition vessel,bool pot,out GameObject container,int stage=2,float fusionFraction=0)
        {
            var root=new GameObject("模型副本 "+d.id);container=null;
            var mesh=DesignView.Spawn(d.IsPlant?d.stages[stage]:d.prefab,root.transform);
            if(d.fusion!=FusionForm.None)mesh.GetComponent<FusionGrowth>().Present(fusionFraction);
            if(d.IsPlant && pot)
            {
                container=DesignView.Spawn(vessel.prefab,root.transform);container.transform.localScale=Vector3.one*BotanicalCycle.Pot(d);
                BotanicalCycle.FinishPot(container,d);
                mesh.transform.localPosition+=Vector3.up*BotanicalCycle.Soil(d);
            }
            return root;
        }
        public static Bounds BoundsOf(GameObject o)
        {
            var rs=o.GetComponentsInChildren<Renderer>(false);var b=rs[0].bounds;
            for(int i=1;i<rs.Length;i++)b.Encapsulate(rs[i].bounds);return b;
        }
    }
}
