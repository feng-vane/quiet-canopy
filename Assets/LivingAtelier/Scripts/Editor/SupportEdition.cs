using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Atelier.V2;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Atelier.Authoring
{
    public static partial class AtelierAuthoring
    {
        const string StudioFolder=Root+"SurfaceStudio/";
        static ItemDefinition WallShelf()
        {
            var importer=(ModelImporter)AssetImporter.GetAtPath(Root+"Art/Models/PlantWallShelf.fbx");
            if(!importer.isReadable){importer.isReadable=true;importer.SaveAndReimport();}
            var root=new GameObject("壁挂植物架");var art=Model("PlantWallShelf");art.transform.SetParent(root.transform,false);
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,StudioFolder+"WallShelf.prefab");Object.DestroyImmediate(root);
            var path=StudioFolder+"A01.asset";var item=AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if(!item)item=ScriptableObject.CreateInstance<ItemDefinition>();
            item.id=SurfaceCollection.Shelf;item.title="折边植物墙架";item.prefab=prefab;item.wing=CatalogueWing.Furniture;
            item.wallMounted=true;item.mountHeights=new Vector2(-.22f,.03f);
            item.materials="橡木、胡桃木、深色金属";item.dimensions="宽 1.44 米，最深 0.42 米";
            item.description="木托板从宽处渐收成窄边。墙背的横档承托盆栽，宽段可并放数株，窄端留白。";
            item.placementRule="指向实墙调整位置和高度，松开固定。盆底完整落在托板内即可摆放。";
            item.sourceRecord="本工程定制 · SourceArt/PlantWallShelf.blend";item.footprint=new Vector2(1.44f,.424f);item.height=.24f;item.sockets=Array.Empty<Vector3>();
            if(!AssetDatabase.Contains(item))AssetDatabase.CreateAsset(item,path);else EditorUtility.SetDirty(item);
            return item;
        }
        static Vector2[] Hull(IEnumerable<Vector2> points)
        {
            var ordered=points.Distinct().OrderBy(p=>p.x).ThenBy(p=>p.y).ToArray();
            List<Vector2> Half(IEnumerable<Vector2> candidates)
            {
                var h=new List<Vector2>();
                foreach(var p in candidates)
                {
                    while(h.Count>=2)
                    {
                        var a=h[h.Count-1]-h[h.Count-2];var b=p-h[h.Count-1];
                        if(a.x*b.y-a.y*b.x>.0000002f)break;h.RemoveAt(h.Count-1);
                    }
                    h.Add(p);
                }
                h.RemoveAt(h.Count-1);return h;
            }
            return Half(ordered).Concat(Half(ordered.Reverse())).ToArray();
        }
        // Recover actual horizontal triangle boundaries, including the concave edges of the cleft and shelf.
        static TopPatch BearingPatch(ItemDefinition item,string meshName)
        {
            var root=item.prefab.transform;var mf=root.GetComponentsInChildren<MeshFilter>().Single(f=>f.name==meshName);
            var matrix=root.worldToLocalMatrix*mf.transform.localToWorldMatrix;
            var vertices=mf.sharedMesh.vertices.Select(v=>matrix.MultiplyPoint3x4(v)).ToArray();float y=vertices.Max(v=>v.y);
            Vector2 Flat(Vector3 v)=>new Vector2(Mathf.Round(v.x*10000)/10000,Mathf.Round(v.z*10000)/10000);
            var top=vertices.Where(v=>y-v.y<.0005f).Select(Flat).Distinct().ToArray();
            Vector2[] outline;
            if(item.id!="X03"&&item.id!=SurfaceCollection.Shelf)outline=Hull(top);
            else
            {
                var edges=new Dictionary<(Vector2,Vector2),int>();
                void Add(Vector2 a,Vector2 b)
                {
                    var key=a.x<b.x||a.x==b.x&&a.y<b.y?(a,b):(b,a);
                    edges.TryGetValue(key,out var count);edges[key]=count+1;
                }
                var tri=mf.sharedMesh.triangles;
                for(int j=0;j<tri.Length;j+=3)
                {
                    var a=vertices[tri[j]];var b=vertices[tri[j+1]];var c=vertices[tri[j+2]];
                    if(Mathf.Min(a.y,b.y,c.y)<y-.0005f)continue;
                    Add(Flat(a),Flat(b));Add(Flat(b),Flat(c));Add(Flat(c),Flat(a));
                }
                var boundary=edges.Where(e=>e.Value==1).Select(e=>e.Key).ToList();
                var loop=new List<Vector2>{boundary[0].Item1};var cursor=boundary[0].Item2;boundary.RemoveAt(0);
                while(cursor!=loop[0])
                {
                    loop.Add(cursor);int i=boundary.FindIndex(e=>e.Item1==cursor||e.Item2==cursor);
                    if(i<0)throw new InvalidDataException("不连续的桌板 "+meshName);
                    var edge=boundary[i];cursor=edge.Item1==cursor?edge.Item2:edge.Item1;boundary.RemoveAt(i);
                }
                if(boundary.Count>0)throw new InvalidDataException("未标注的桌板孔洞 "+meshName);
                outline=loop.ToArray();
            }
            if(outline.Length<3)throw new InvalidDataException("无可用桌面 "+meshName);
            return new TopPatch{y=y,outline=outline};
        }
        static TopProfile BearingTop(ItemDefinition item,params string[] parts)
        {
            var patches=parts.Select(part=>BearingPatch(item,part)).ToArray();var all=patches.SelectMany(p=>p.outline).ToArray();
            return new TopProfile{item=item.id,patches=patches,bounds=Rect.MinMaxRect(all.Min(p=>p.x),all.Min(p=>p.y),all.Max(p=>p.x),all.Max(p=>p.y)),
                occupied=item.id=="X03"?new[]{new Vector3(-.53f,.067f,-.235f)}:Array.Empty<Vector3>()};
        }
        static MountWall[] WallFaces(SpatialAtelier app)
        {
            Physics.SyncTransforms();var solids=building.GetComponentsInChildren<BoxCollider>();var walls=new List<MountWall>();
            void Face(string id,string name,int room,Vector3 normal,Func<BoxCollider,bool> filter=null)
            {
                var b=solids.Single(c=>c.name==name&&(filter==null||filter(c))).bounds;
                var right=Vector3.Cross(Vector3.up,normal);bool alongX=Mathf.Abs(right.x)>.5f;
                var area=room<0?app.plan.freeFloor:app.plan.rooms[room].floor;
                float lo=Mathf.Max(alongX?b.min.x:b.min.z,(alongX?area.xMin:area.yMin)-.10f);
                float hi=Mathf.Min(alongX?b.max.x:b.max.z,(alongX?area.xMax:area.yMax)+.10f);
                if(hi<=lo)return;
                var center=b.center+Vector3.Scale(normal,b.extents);if(alongX)center.x=(lo+hi)*.5f;else center.z=(lo+hi)*.5f;
                walls.Add(new MountWall{id=id,room=room,center=center,normal=normal,width=hi-lo,minY=b.min.y,maxY=b.max.y});
            }
            Face("studio-south","工坊 / 端墙",-1,Vector3.forward,c=>c.bounds.center.z< -18);
            Face("studio-north","工坊 / 端墙",-1,Vector3.back,c=>c.bounds.center.z> -18);
            foreach(string wing in new[]{"south","north"})
            {
                Face("studio-west-"+wing,"展馆 / 工坊共墙 "+wing,-1,Vector3.right);
                Face("living-east-"+wing,"客厅侧墙 "+wing,0,Vector3.left);
                Face("study-east-"+wing,"书房侧墙 "+wing,1,Vector3.left);
                Face("family-west-"+wing,"休闲室侧墙 "+wing,2,Vector3.right);
            }
            Face("living-south","Entry wall west",0,Vector3.forward);Face("living-north","客厅书房分隔",0,Vector3.back);
            Face("study-south","客厅书房分隔",1,Vector3.forward);Face("study-north","Gallery wing",1,Vector3.back);
            Face("family-south","Entry wall east",2,Vector3.forward);Face("family-north","Atelier wing",2,Vector3.back);
            return walls.ToArray();
        }
        static RoomPiece[] DressRooms(SpatialAtelier app,SurfaceCollection collection)
        {
            RoomPiece At(string key,string item,int room,float x,float z,float yaw=0,float age=0)=>
                new RoomPiece{id=key,item=item,room=room,pos=new Vector3(x,0,z),yaw=yaw,age=age};
            RoomPiece GoalPiece(string key,string slot)
            {
                var goal=app.plan.Slot(slot);
                return new RoomPiece{id=key,item=goal.itemId,room=goal.room,slot=slot,pos=goal.position,yaw=goal.yaw};
            }
            RoomPiece Shelf(string id,string wallId,float x,float height)
            {
                var wall=collection.Wall(wallId);var shelf=At(id,"A01",wall.room,0,0,wall.Angle);shelf.wall=wall.id;
                shelf.pos=wall.At(wall.U(new Vector3(x,0,0)),height);return shelf;
            }
            float axis=app.plan.Slot("L-sofa").position.x;
            RoomPiece Rug(string id,int room,float x,float z,float width,float depth)
            {var rug=At(id,"A05",room,x,z);rug.coverSize=new Vector2(width,depth);return rug;}
            var tv=Shelf("room-tv","living-north",axis,1.36f);tv.item="F14";
            return new[]{GoalPiece("room-sofa","L-sofa"),At("room-tea","X03",0,axis,-3.36f,0,.72f),
                Rug("room-living-rug",0,axis,-3.93f,3.94f,3.32f),tv,
                Shelf("room-living-wall","living-south",-5.10f,1.24f),Shelf("room-tv-shelf","living-north",-4.10f,1.06f),
                At("room-living-cabinet","F12",0,-6.99f,-6.43f,0),
                GoalPiece("room-desk","S-desk"),GoalPiece("room-workchair","S-chair"),At("room-lamp","X02",1,-6.40f,5.29f,92,.98f),
                GoalPiece("room-bookcase","S-shelf"),At("room-study-seat","F01",1,-5.66f,1.57f,336),
                At("room-study-side","F02",1,-4.40f,1.59f),Shelf("room-study-wall","study-south",-5.62f,1.56f),
                Rug("room-study-rug",1,-5.01f,1.71f,2.42f,1.58f),
                At("room-screen","X01",2,7.96f,-2.45f,88,.90f),At("room-family-table","F08",2,5.84f,-2.29f,90),
                At("room-family-chair-1","F10",2,5.84f,-3.67f,0),At("room-family-chair-2","F10",2,5.84f,-.90f,180),
                At("room-basin","X04",2,7.01f,-6.13f,180,.78f),GoalPiece("room-reading-seat","B-seat"),
                At("room-sideboard","F12",2,4.94f,-6.37f,0),At("room-story-table","F02",2,3.62f,3.20f,0),
                At("room-story-lamp","F05",2,4.04f,4.22f,0),
                Rug("room-family-rug",2,5.84f,-2.29f,2.18f,4.22f),Rug("room-story-rug",2,5.65f,2.30f,4.95f,4.15f)};
        }
        static GameObject DetailPrefab(string model)
        {
            var src=Model(model);var prefab=PrefabUtility.SaveAsPrefabAsset(src,StudioFolder+model+".prefab");Object.DestroyImmediate(src);return prefab;
        }
        static ItemDefinition Picture(string id,string title,string model,float width,float depth,float low,float high)
        {
            string path=StudioFolder+id+".asset";var item=AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            var importer=(ModelImporter)AssetImporter.GetAtPath(Root+"Art/Models/"+model+".fbx");
            if(!importer.isReadable){importer.isReadable=true;importer.SaveAndReimport();}
            if(!item)item=ScriptableObject.CreateInstance<ItemDefinition>();item.id=id;item.title=title;item.wing=CatalogueWing.Furniture;
            item.wallMounted=true;item.mountHeights=new Vector2(low,high);item.footprint=new Vector2(width,depth);item.height=high-low;
            item.description=id=="A04"?"细木夹画条上夹着三幅植物和小屋习作，可挂在活动桌旁。":"纸上植物形态装在薄木框里，可在空白实墙上单幅悬挂或并置。";
            item.placementRule="从家具区收藏，在设计库取出，对准实墙选择高度，松开挂好。";
            item.materials=id=="A04"?"橡木、纸、黄铜夹":"胡桃木、纸、植物色印";item.dimensions=$"宽 {width:0.00} 米，高 {item.height:0.00} 米";
            item.sourceRecord="本工程原作 · SourceArt/"+model+".blend";item.sockets=Array.Empty<Vector3>();item.prefab=DetailPrefab(model);
            if(!AssetDatabase.Contains(item))AssetDatabase.CreateAsset(item,path);else EditorUtility.SetDirty(item);return item;
        }
        static void RoomDetails(SurfaceCollection surfaces,SpatialAtelier app)
        {
            Surface("CottonRust","AF7F6B","Basketweave",.16f);Surface("PaperWarm","EFE8D7",null,.15f);
            Surface("StudyInk","4C6557",null,.15f);Surface("OchreInk","BD965D",null,.17f);Surface("BerryInk","A57781",null,.18f);
            var pictures=new[]{Picture("A02","银杏拓印","RoomGinkgoPrint",.75f,.042f,-.475f,.475f),
                Picture("A03","蕨叶小幅","RoomFernPrint",.51f,.042f,-.36f,.36f),Picture("A04","亲子作品夹画条","RoomDrawingRail",1.68f,.081f,-.30f,.208f)};
            app.catalogItems=app.catalogItems.Where(d=>!pictures.Any(p=>p.id==d.id)).Concat(pictures).ToArray();
            var details=new Dictionary<string,GameObject>();
            GameObject ModelOnce(string id){if(!details.TryGetValue(id,out var go))details[id]=go=DetailPrefab(id);return go;}
            RoomObject Detail(string host,string label,string model,float x,float z,float width,float depth,bool body=false)=>
                new RoomObject{host=host,label=label,model=ModelOnce(model),center=new Vector2(x,z),size=new Vector2(width,depth),onBody=body};
            surfaces.objects=new[]{
                Detail("room-family-table","植物画册","FamilySketchbook",.49f,.095f,.34f,.25f),
                Detail("room-sofa","亚麻靠垫","RoomCushions",0,0,0,0,true),
                Detail("room-living-cabinet","书与陶瓶","RoomStillLife",-.34f,.025f,.305f,.192f),
                Detail("room-desk","手边的书","RoomFieldBooks",.48f,.15f,.305f,.192f),
                Detail("room-sideboard","画具收纳盒","RoomArtCaddy",-.44f,.04f,.272f,.172f),
                Detail("room-story-table","故事书","RoomFieldBooks",-.15f,.08f,.305f,.192f)};
            var decor=GameObject.Find("样板房 · 墙面陈列");
            if(!decor){decor=new GameObject("样板房 · 墙面陈列");decor.transform.SetParent(building,false);}
            foreach(Transform t in decor.transform.Cast<Transform>().ToArray())Object.DestroyImmediate(t.gameObject);
            WallArt Hang(string wallId,ItemDefinition picture,string label,float x,float height)
            {
                var wall=surfaces.Wall(wallId);float offset=wall.U(new Vector3(x,0,0));
                var obj=(GameObject)PrefabUtility.InstantiatePrefab(picture.prefab);obj.name=label;obj.transform.SetParent(decor.transform,false);
                obj.transform.SetPositionAndRotation(wall.At(offset,height),Quaternion.LookRotation(wall.normal));
                return new WallArt{wall=wallId,title=label,offset=offset,height=height+(picture.mountHeights.x+picture.mountHeights.y)*.5f,width=picture.footprint.x,spanY=picture.height};
            }
            surfaces.art=new[]{Hang("living-south",pictures[0],"银杏拓印",-7.24f,1.70f),Hang("living-south",pictures[1],"蕨叶小幅",-6.44f,1.62f),
                Hang("study-south",pictures[1],"窗边植物研习",-7.15f,1.66f),Hang("family-south",pictures[2],"亲子作品夹画条",4.94f,1.54f)};
            for(int i=0;i<pictures.Length;i++)
            {
                var d=pictures[i];string name="家具区 · "+d.title;if(GameObject.Find(name))continue;
                float x=new[]{8.02f,9.09f,10.85f}[i];var sample=(GameObject)PrefabUtility.InstantiatePrefab(d.prefab);
                sample.name=name;sample.transform.SetParent(building,false);sample.transform.SetPositionAndRotation(new Vector3(x,1.77f,-7.184f),Quaternion.Euler(0,180,0));
                sample.layer=9;var exhibit=sample.AddComponent<Exhibit>();exhibit.itemId=d.id;exhibit.isSample=true;
                var hit=sample.AddComponent<BoxCollider>();hit.size=new Vector3(d.footprint.x,d.height,d.footprint.y+.012f);
                hit.center=new Vector3(0,(d.mountHeights.x+d.mountHeights.y)*.5f,d.footprint.y*.5f);
                Caption("墙饰展签 "+d.id,d.id+"   "+d.title,new Vector3(x,1.15f,-7.21f),0,.65f,new Color(.21f,.22f,.18f));
            }
            // These older architectural rugs are now individually placeable room targets.
            foreach(var t in building.GetComponentsInChildren<Transform>().Where(t=>t.name=="会客室地毯"||t.name=="Field rug"||t.name=="Rug binding").ToArray())
                if(app.plan.RoomAt(t.position)>=0)Object.DestroyImmediate(t.gameObject);
        }
        static void SupportInstallation(SpatialAtelier app)
        {
            if(!AssetDatabase.IsValidFolder(StudioFolder.TrimEnd('/')))AssetDatabase.CreateFolder(Root.TrimEnd('/'),"SurfaceStudio");
            var shelf=WallShelf();app.catalogItems=app.catalogItems.Where(d=>d.id!=shelf.id).Append(shelf).ToArray();
            var defs=app.catalogItems.ToDictionary(d=>d.id);var path=StudioFolder+"Supports.asset";
            void Align(string id,float x,float z,float angle){var slot=app.plan.Slot(id);slot.position=new Vector3(x,0,z);slot.yaw=angle;}
            Align("S-shelf",-4.28f,6.37f,180);Align("B-shelf",5.86f,6.37f,180);Align("B-screen",7.92f,3.10f,90);
            var partition=app.plan.Slot("B-screen");var reed=app.plan.Slot("B-reed");reed.yaw=partition.yaw;
            reed.position=partition.position+Quaternion.Euler(0,partition.yaw,0)*defs["F04"].sockets[reed.socket];
            var surfaces=AssetDatabase.LoadAssetAtPath<SurfaceCollection>(path);if(!surfaces)surfaces=ScriptableObject.CreateInstance<SurfaceCollection>();
            surfaces.tops=new[]{BearingTop(defs["F02"],"Travertine lens"),BearingTop(defs["F08"],"Dining top"),BearingTop(defs["F09"],"Writing surface"),
                BearingTop(defs["F12"],"Stone cap"),BearingTop(defs["X03"],"Calcium slab","Oak slab"),BearingTop(shelf,"Bearing board")};
            surfaces.walls=WallFaces(app);surfaces.dressing=DressRooms(app,surfaces);
            RoomDetails(surfaces,app);
            LoungeCollection(app,surfaces);
            if(!AssetDatabase.Contains(surfaces))AssetDatabase.CreateAsset(surfaces,path);else EditorUtility.SetDirty(surfaces);
            app.plan.surfaces=surfaces;app.plan.rooms[2].title="亲子互动";app.plan.rooms[2].lesson="铁线莲屏风沿窗边围合活动桌。桌边留出拉椅和通行的位置。";
            app.plan.rooms[0].lesson="前后墙架已经装好。紫罗兰摆在沙发后架，薰衣草摆在电视右架。";
            foreach(var sign in building.GetComponentsInChildren<TextMeshPro>().Where(t=>t.text.Contains("亲自然休闲")))
                sign.text=sign.text.Replace("亲自然休闲室","亲子互动室").Replace("亲自然休闲","亲子互动");
            var familySign=GameObject.Find("训练 3 / text");if(familySign)familySign.GetComponentInChildren<TextMeshPro>().text="03　亲子互动\n窗边看花，桌边画画。";
            EditorUtility.SetDirty(app.plan);EditorUtility.SetDirty(app);
            if(!GameObject.Find("家具区 · 折边植物墙架"))
            {
                var obj=(GameObject)PrefabUtility.InstantiatePrefab(shelf.prefab);obj.name="家具区 · 折边植物墙架";obj.transform.SetParent(building,false);
                obj.transform.SetPositionAndRotation(new Vector3(6.38f,1.24f,-7.184f),Quaternion.Euler(0,180,0));obj.layer=9;
                var sample=obj.AddComponent<Exhibit>();sample.itemId=shelf.id;sample.isSample=true;
                var hit=obj.AddComponent<BoxCollider>();hit.center=new Vector3(0,-.09f,.212f);hit.size=new Vector3(1.44f,.24f,.424f);
                Caption("墙架展签","折边植物墙架   /   壁挂配件",new Vector3(6.38f,1.57f,-7.20f),0,.87f,new Color(.23f,.25f,.23f));
            }
            SpatialStorage.Parse(JsonUtility.ToJson(GardenStorage.Empty()),app.plan,app.catalogItems.ToDictionary(d=>d.id));
        }
        [MenuItem("Atelier/V3/Build furnished studio")]
        public static void BuildStudioEdition()
        {
            PrepareV3();
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{V3Scene},target=BuildTarget.StandaloneWindows64,locationPathName="Builds/Windows_Lounge/LivingAtelier.exe"});
            Directory.CreateDirectory("Captures/Lounge");File.WriteAllText("Captures/Lounge/build.txt",$"{report.summary.result} | {report.summary.totalErrors} errors | {report.summary.totalWarnings} warnings | {report.summary.totalSize} bytes");
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("样板房构建失败");
        }
    }
}
