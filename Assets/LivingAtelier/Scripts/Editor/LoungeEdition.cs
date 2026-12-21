using System;
using System.Linq;
using System.Collections.Generic;
using Atelier.V2;
using UnityEditor;
using UnityEngine;

namespace Atelier.Authoring
{
    public static partial class AtelierAuthoring
    {
        static ItemDefinition LoungeItem(string id,string title,string model,Vector2 footprint,float height,bool mounted)
        {
            var importer=(ModelImporter)AssetImporter.GetAtPath(Root+"Art/Models/"+model+".fbx");
            if(!importer.isReadable){importer.isReadable=true;importer.SaveAndReimport();}
            var path=StudioFolder+id+".asset";var item=AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if(!item)item=ScriptableObject.CreateInstance<ItemDefinition>();
            item.id=id;item.title=title;item.wing=CatalogueWing.Furniture;item.prefab=DetailPrefab(model);item.sockets=Array.Empty<Vector3>();
            item.footprint=footprint;item.height=height;item.wallMounted=mounted;item.floorCover=!mounted;
            item.mountHeights=mounted?new Vector2(-height*.5f,height*.5f):Vector2.zero;
            item.materials=mounted?"石墨色金属、深色屏幕玻璃":"编织面料、亚麻包边";item.dimensions=mounted?"约 86 英寸，机身宽 1.95 米":"标准尺寸 3.94 × 3.32 米";
            item.description=mounted?"窄边大屏由隐藏挂架固定在实墙，屏幕正面朝向座位。":"低绒织面围合家具组，薄包边贴合地面。";
            item.placementRule=mounted?"对准墙面虚影安装，创造空间可自选实墙。":"对准虚影内露出的地面铺设，家具可以摆在毯面上。";
            item.sourceRecord="本工程建模 · SourceArt/"+model+".blend";
            if(!AssetDatabase.Contains(item))AssetDatabase.CreateAsset(item,path);else EditorUtility.SetDirty(item);
            return item;
        }
        static void LoungeCollection(SpatialAtelier app,SurfaceCollection supports)
        {
            var glass=Surface("TVGlass","233035",null,.77f,.23f);
            glass.SetFloat("_SpecularHighlights",0);glass.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");EditorUtility.SetDirty(glass);
            Surface("TVBezel","383D3E",null,.48f,.55f);
            supports.rugProjection=EditionMaterial("地毯位置薄影","Atelier/Botanical projection",new Color(.56f,.68f,.62f,.073f));
            supports.rugProjection.renderQueue=2988;EditorUtility.SetDirty(supports.rugProjection);
            var tv=LoungeItem("F14","薄框大屏电视","LoungeTelevision",new Vector2(1.946f,.081f),1.117f,true);
            var rug=LoungeItem("A05","包边编织地毯","AtelierWovenRug",new Vector2(3.94f,3.32f),.013f,false);
            app.catalogItems=app.catalogItems.Where(d=>d.id!=tv.id&&d.id!=rug.id).Concat(new[]{tv,rug}).ToArray();
            void Sample(ItemDefinition item,Vector3 at,float angle,float scale)
            {
                string name="家具区 · "+item.title;if(GameObject.Find(name))return;
                var sample=(GameObject)PrefabUtility.InstantiatePrefab(item.prefab);sample.name=name;sample.transform.SetParent(building,false);
                sample.transform.SetPositionAndRotation(at,Quaternion.Euler(0,angle,0));sample.transform.localScale=Vector3.one*scale;sample.layer=9;
                var e=sample.AddComponent<Exhibit>();e.itemId=item.id;e.isSample=true;
                var box=sample.AddComponent<BoxCollider>();box.size=new Vector3(item.footprint.x,Mathf.Max(item.height,.055f),item.footprint.y);
                box.center=item.wallMounted?new Vector3(0,0,item.footprint.y*.5f):Vector3.up*.024f;
            }
            Sample(tv,new Vector3(4.06f,1.50f,-7.184f),180,1);Sample(rug,new Vector3(4.62f,.020f,-8.98f),0,.55f);
            if(!GameObject.Find("电视展签 F14")&&!GameObject.Find("电视与地毯展签"))Caption("电视与地毯展签","F14  大屏电视     /     A05  编织地毯",new Vector3(4.06f,.76f,-7.20f),0,.72f,new Color(.21f,.22f,.18f));
            supports.legacyPlan=AssetDatabase.LoadAssetAtPath<SpatialPlan>(Root+"Data/SpatialPlan.asset");
            // Reuse the established training IDs. Re-authoring must not duplicate extra targets.
            var original=new HashSet<string>(supports.legacyPlan.slots.Select(t=>t.id));original.Remove("L-table");
            var slots=app.plan.slots.Where(t=>original.Contains(t.id)).ToList();
            foreach(var preset in supports.dressing)
            {
                if(string.IsNullOrEmpty(preset.slot))preset.slot=preset.id;
                var target=slots.FirstOrDefault(t=>t.id==preset.slot);
                if(target==null){target=new TargetSlot{id=preset.slot,room=preset.room,itemId=preset.item,magnet=.79f,tolerance=.34f,angle=22};slots.Add(target);}
                target.position=preset.pos;target.yaw=preset.yaw;target.wallId=preset.wall;target.displayAge=preset.age;
                target.coverSize=preset.coverSize;target.installed=preset.room==0&&(preset.item==SurfaceCollection.Shelf||preset.id=="room-living-rug");
                target.portable=preset.item==SurfaceCollection.Shelf&&!target.installed;
            }
            void OnShelf(string id,string type,string parent,Vector2 contact,float turn)
            {
                var shelf=slots.Single(t=>t.id==parent);var plant=slots.FirstOrDefault(t=>t.id==id);
                if(plant==null){plant=new TargetSlot{id=id};slots.Add(plant);}
                plant.room=shelf.room;plant.itemId=type;plant.parentSlot=parent;plant.onSupport=true;plant.portable=true;
                plant.plantStage=GrowthStage.Mature;plant.yaw=Mathf.Repeat(shelf.yaw+turn,360);plant.magnet=.35f;plant.tolerance=.16f;plant.angle=180;
                plant.position=shelf.position+Quaternion.Euler(0,shelf.yaw,0)*new Vector3(contact.x,supports.Top(SurfaceCollection.Shelf).patches[0].y,contact.y);
            }
            OnShelf("L-leaf","P02","room-living-wall",new Vector2(-.30f,.22f),0);
            OnShelf("room-tv-flower","P12","room-tv-shelf",new Vector2(-.23f,.24f),15);
            OnShelf("room-study-plant","P03","room-study-wall",new Vector2(-.30f,.275f),105);
            app.plan.slots=slots.OrderBy(t=>t.room).ToArray();
        }
    }
}
