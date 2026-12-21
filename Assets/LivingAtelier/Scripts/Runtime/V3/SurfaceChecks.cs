using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        SurfaceCollection Supports=>a.plan.surfaces;
        Piece Host(string id)=>string.IsNullOrEmpty(id)?null:a.State.Piece(id)??a.State.placedFurniture.FirstOrDefault(p=>p.targetSlot==(Supports.Fixed(id)?.slot??id));
        Vector3 WorldTop(Piece host,float x,float z)=>SurfaceCollection.World(host,new Vector3(x,Supports.Top(host.itemId).patches[0].y,z));
        IEnumerator FaceTop(Piece host,float x,float z)
        {
            var point=WorldTop(host,x,z);AtTarget(point,Supports.Room(a.plan,host),host.instanceId);yield return Frames(5);yield return Aim(point);
        }
        IEnumerator Pick(string id,Vector3? look=null)
        {
            var obj=a.View.Get(id);var host=Host(id)??Host(a.State.Plant(id)?.parentFurnitureInstanceId);
            var bounds=obj.GetComponent<Collider>().bounds;int room=host!=null?Supports.Room(a.plan,host):a.plan.RoomAt(bounds.center);
            var points=new[]{look??bounds.center,bounds.center+Vector3.left*bounds.extents.x*.8f,bounds.center+Vector3.right*bounds.extents.x*.8f,
                bounds.center+Vector3.back*bounds.extents.z*.8f,bounds.center+Vector3.forward*bounds.extents.z*.8f};
            bool found=false;
            foreach(var point in points)
            {
                if(!TryAtTarget(point,room,id))continue;
                yield return Frames(3);yield return Aim(point);
                if(a.LookAtExhibit()?.instanceId==id){found=true;break;}
            }
            Check(found,"准星取得独立实例 "+id+" / "+a.LookAtExhibit()?.instanceId);yield return Press(.30f);
            Check(a.Mode==SpatialMode.Placement&&a.Drag.HasGhost,"长按世界实例进入移动 "+id);
        }
        IEnumerator Drop()
        {
            if(!held)yield return Press(.065f);yield return Release();
        }
        IEnumerator ConfirmTop(string plantId,Piece host,float x,float z)
        {
            yield return FaceTop(host,x,z);Check(a.Drag.Valid,"真实有效台面 "+host.itemId+" / "+a.Drag.Feedback);
            var point=a.Drag.Position;yield return Drop();
            var p=a.State.Plant(plantId);
            Check(a.Mode==SpatialMode.Explore&&p!=null&&p.onSurface&&p.parentFurnitureInstanceId==host.instanceId,"实际松开，植物附属于 "+host.itemId);
            Check(Vector3.Distance(point,a.View.Get(plantId).transform.position)<.002f&&Mathf.Abs(p.position.y-Supports.Top(host.itemId).patches[0].y)<.001f,"盆底接触高度正确 "+host.itemId);
        }
        IEnumerator InvalidTop(Piece host,float x,float z,string contains,string label)
        {
            yield return FaceTop(host,x,z);Check(!a.Drag.Valid&&a.Drag.Feedback.Contains(contains),label+"给出原因 / "+a.Drag.Feedback);
            yield return Drop();Check(a.Mode==SpatialMode.Placement&&a.Drag.HasGhost,label+"松开保留预览且未退到地面");
        }

        IEnumerator RoomViews()
        {
            Stage(new Vector3(-3.05f,0,-3.37f),new Vector3(-6.20f,.90f,-4.50f));yield return Frames(6);yield return Shot("客厅_入口",false);
            Stage(new Vector3(-3.17f,0,3.25f),new Vector3(-6.55f,.91f,4.40f));yield return Frames(6);yield return Shot("书房_阅读角",false);
            var desk=Host("room-desk");var lamp=a.View.Get(Host("room-lamp").instanceId).GetComponent<FusionGrowth>().LightHead;
            var lit=WorldTop(desk,-.70f,.30f)-lamp.transform.position;
            Check(lamp.enabled&&lit.magnitude<lamp.range&&Vector3.Angle(lamp.transform.forward,lit)<lamp.spotAngle*.5f,"书房银杏灯照明锥覆盖相邻真实写字台台面");
            Stage(new Vector3(3.20f,0,-3.20f),new Vector3(7.25f,1.02f,-2.43f));yield return Frames(6);yield return Shot("亲子互动_入口",false);
            Stage(new Vector3(-7.09f,0,-1.03f),new Vector3(-6.15f,1.12f,-5.90f));yield return Frames(6);yield return Shot("客厅_会客与收纳墙",false);
            Stage(new Vector3(-3.59f,0,4.77f),new Vector3(-5.85f,1.06f,1.52f));yield return Frames(6);yield return Shot("书房_阅读与墙架",false);
            Stage(new Vector3(3.44f,0,-1.70f),new Vector3(5.62f,1.12f,-5.16f));yield return Frames(6);yield return Shot("亲子互动_画具与洗手台",false);
            Check(Supports.dressing.Select(s=>s.item).All(id=>a.Catalog.ContainsKey(id))&&Supports.art.All(w=>GameObject.Find(w.title))&&
                a.View.Get(Host("room-living-cabinet").instanceId).transform.Find("书与陶瓶")&&a.View.Get(Host("room-sofa").instanceId).transform.Find("亚麻靠垫"),"三间样板房的墙面、收纳和原有家具在实景就位");
            var sofa=Host("room-sofa");var tea=Host("room-tea");var book=a.State.placedFurniture.Single(p=>p.targetSlot=="B-shelf");
            Check(Vector3.Angle(a.View.Get(sofa.instanceId).transform.forward,tea.position-sofa.position)<1&&!a.State.placedFurniture.Any(p=>p.itemId=="F01"&&Supports.Room(a.plan,p)==0),"客厅只留沙发为会客座位，正对茶几和电视");
            float seatGap=tea.position.z-sofa.position.z-(a.Catalog["F07"].footprint.y+a.Catalog["X03"].footprint.y)*.5f;
            Check(seatGap>.42f&&seatGap<.64f,"沙发前沿到茶几最近边 "+seatGap.ToString("F2")+" 米");
            Check(Vector3.Dot(a.View.Get(book.instanceId).transform.forward,Vector3.back)>.99f&&
                Vector3.Dot(a.View.Get(Host("room-bookcase").instanceId).transform.forward,Vector3.back)>.99f,"书房及亲子阅读区两组书架的开口均朝室内");
            Stage(new Vector3(-3.06f,0,-3.35f),tea.position);yield return Frames(4);yield return Walk(new Vector3(-5.10f,0,-3.37f),"客厅入口到会客桌外侧");
            Stage(new Vector3(-3.16f,0,3.46f),desk.position);yield return Frames(4);yield return Walk(new Vector3(-5.24f,0,3.43f),"书房入口到工作椅侧");
            var screen=Host("room-screen");var work=a.View.Get(screen.instanceId).GetComponent<FusionGrowth>();
            var mesh=work.GetComponentsInChildren<MeshFilter>().Single(m=>m.name=="Continuous planting sill");
            var verts=mesh.sharedMesh.vertices.Select(v=>work.transform.InverseTransformPoint(mesh.transform.TransformPoint(v))).ToArray();
            float depth=verts.Max(v=>v.z)-verts.Min(v=>v.z);
            Check(Mathf.Abs(depth-.34f)<.001f&&Mathf.Abs(a.Catalog["X01"].footprint.y-.36f)<.001f,"屏风原模型槽体深 "+depth.ToString("F3")+" 米，放置预留 0.36 米");
            var roots=JsonUtility.FromJson<FusionLayout>(work.pattern.text).routes.Take(3);
            Check(roots.All(route=>Mathf.Abs(route.points[0].z)<.116f),"三株根点仍落在收窄后的连续土面");
            var family=Host("room-family-table");float sillEdge=verts.Min(v=>work.transform.TransformPoint(v).x);
            float tableEdge=Supports.Top("F08").patches[0].outline.Max(p=>WorldTop(family,p.x,p.y).x);
            float lane=sillEdge-tableEdge;
            Check(lane>1.35f,"屏风和亲子活动桌侧边之间净宽 "+lane.ToString("F2")+" 米");
            var side=screen.position+new Vector3(-1.65f,0,-2.44f);Stage(side,screen.position+Vector3.up*.82f);yield return Frames(5);yield return Shot("花屏_底槽侧面",false);
            Stage(new Vector3(3.20f,0,-3.15f),family.position);yield return Frames(4);
            var spot=new Vector3(4.33f,0,-2.55f);yield return Walk(spot,"亲子互动入口到活动桌侧");
        }
        IEnumerator FaceWall(MountWall wall,float offset,float height)
        {
            var point=wall.At(offset,height);var stand=point+wall.normal*2.05f;Stage(stand,point);yield return Frames(5);yield return Aim(point);
        }
        IEnumerator NewPotOnShelf(Piece shelf,float x,float z)
        {
            yield return FaceTop(shelf,x,z);yield return Take("P02");yield return FaceTop(shelf,x,z);
            Check(a.Drag.Valid,"墙架宽段可落盆 / "+a.Drag.Feedback);yield return Drop();
            Check(a.State.placedPlants.Any(p=>p.onSurface&&p.parentFurnitureInstanceId==shelf.instanceId&&Mathf.Abs(p.position.x-x)<.025f),"墙架承托新增盆栽 "+x);
        }
        IEnumerator SurfaceTour()
        {
            Check(Supports&&Supports.tops.Length==6&&a.FreePieces==0&&a.FreePlants==0,"样板房与自由工坊使用独立容量");
            Check(Supports.art.Length==4&&Supports.art.All(w=>GameObject.Find(w.title))&&new[]{"A02","A03","A04"}.All(id=>!a.State.selectedCatalogIds.Contains(id)&&Sample(id)),"首次进入时三款画已直接上墙，家具区有独立同款展样");
            yield return ManualShowrooms();
            yield return RoomViews();
            var violet=a.State.placedPlants.Single(p=>p.targetSlot=="L-leaf").instanceId;var tea=Host("room-tea");
            double oldAge=a.State.Plant(violet).cultivation.age;
            yield return Pick(violet);
            yield return InvalidTop(tea,0,0,"planting gap","种植裂隙");yield return InvalidTop(tea,-.53f,-.235f,"Cups","茶杯占用");
            var rearShelf=Host("room-living-wall");yield return ConfirmTop(violet,rearShelf,.07f,.21f);
            Check(a.State.surfaceLessonDone&&!a.Drag.GuideVisible&&a.State.Plant(violet).cultivation.age==oldAge,"独立植物可在沙发后架上挪位，保留生长和完成记录");
            yield return Pick(violet);yield return InvalidTop(Host("room-family-table"),.49f,.095f,"occupied","亲子活动桌上的画册");yield return Right();yield return Release();
            yield return Pick(violet);yield return InvalidTop(Host("room-living-cabinet"),-.34f,.025f,"occupied","边柜上的陶瓶与图册");yield return Right();yield return Release();
            foreach(string id in new[]{"A01","P02","F08","F09","F12","A02","A03","A04"}.Where(id=>!a.State.selectedCatalogIds.Contains(id)))yield return Collect(id);
            Stage(new Vector3(9.0f,0,-10.94f),new Vector3(8.94f,1.61f,-7.18f));yield return Frames(6);yield return Shot("家具区_墙面配件",false);
            var pictureWall=Supports.Wall("studio-north");float[] hooks={-4.27f,1.64f,3.43f};
            string[] pictureIds={"A02","A03","A04"};
            for(int i=0;i<pictureIds.Length;i++)
            {
                yield return FaceWall(pictureWall,hooks[i],1.71f);yield return Take(pictureIds[i]);
                if(i==1){yield return FaceWall(pictureWall,hooks[0],1.71f);Check(!a.Drag.Valid&&a.Drag.Feedback.Contains("Overlapping"),"新挂画与已有挂画重叠时拒绝");}
                yield return FaceWall(pictureWall,hooks[i],1.71f);Check(a.Drag.Valid,"创造空间可选择挂画位置 "+pictureIds[i]+" / "+a.Drag.Feedback);yield return Drop();
                var hung=a.State.placedFurniture.Single(p=>p.itemId==pictureIds[i]);Check(hung.wallId==pictureWall.id&&Mathf.Abs(hung.position.y-1.71f)<.025f,
                    "挂画实际固定且展厅原件仍在 "+pictureIds[i]);
            }
            var firstPicture=a.State.placedFurniture.Single(p=>p.itemId=="A02");
            yield return Pick(firstPicture.instanceId);yield return FaceWall(pictureWall,-2.83f,1.52f);Check(a.Drag.Valid,"已挂墙画可重新选位");yield return Drop();
            Check(Mathf.Abs(a.State.Piece(firstPicture.instanceId).position.y-1.52f)<.03f&&Supports.art.All(w=>GameObject.Find(w.title)),"重新挂画后样板房原画全部保留");
            var focus=pictureWall.At(1.69f,1.59f);Stage(focus+pictureWall.normal*3.9f,focus);yield return Frames(6);yield return Shot("创造空间_自选挂画",false);
            var art=Supports.art.First(w=>w.wall=="family-south");var artWall=Supports.Wall(art.wall);
            yield return FaceWall(artWall,art.offset,art.height);yield return Take("A01");yield return FaceWall(artWall,art.offset,art.height);
            Check(!a.Drag.Valid&&a.Drag.Feedback.Contains("wall"),"已有作品夹画条的实墙明确提示避让");yield return Right();yield return Release();
            var wall=Supports.Wall("studio-south");yield return FaceWall(wall,-.30f,1.24f);yield return Take("A01");
            var glass=new Vector3(25,1.4f,-17);Stage(glass+Vector3.left*2.1f,glass);yield return Frames(6);yield return Aim(glass);
            Check(!a.Drag.Valid&&a.Drag.Feedback.Contains("solid wall"),"外窗不可安装");yield return Drop();Check(a.Drag.HasGhost,"窗面拒绝后保留架子");
            var door=new Vector3(13,1.38f,-16.4f);Stage(door+Vector3.right*2.1f,door);yield return Frames(5);yield return Aim(door);
            Check(!a.Drag.Valid,"工坊门洞不可安装");yield return FaceWall(wall,wall.width*.5f-.25f,1.30f);Check(!a.Drag.Valid&&a.Drag.Feedback.Contains("width"),"墙边不足完整架宽");
            yield return FaceWall(wall,-.30f,1.26f);Check(a.Drag.Valid,"实墙可安装 / "+a.Drag.Feedback);yield return Shot("创造空间_贴墙预览");
            yield return Drop();var shelf=a.State.placedFurniture.Single(p=>p.wallId==wall.id);
            Check(Mathf.Abs(shelf.position.y-1.26f)<.025f&&Vector3.Dot(a.View.Get(shelf.instanceId).transform.up,Vector3.up)>.999f,"托板水平并锁定墙面高度");
            yield return FaceWall(wall,-.30f,1.26f);yield return Take("A01");yield return FaceWall(wall,-.30f,1.26f);
            Check(!a.Drag.Valid&&a.Drag.Feedback.Contains("Overlapping"),"墙架重叠拒绝安装");yield return Right();yield return Release();
            yield return NewPotOnShelf(shelf,-.42f,.215f);yield return NewPotOnShelf(shelf,-.02f,.215f);
            var pots=a.State.placedPlants.Where(p=>p.onSurface&&p.parentFurnitureInstanceId==shelf.instanceId).ToArray();
            Check(pots.Length==2,"同一墙架并排摆放两株");string moving=pots[0].instanceId,staying=pots[1].instanceId;
            var shelfView=shelf.position+wall.normal*2.1f;Stage(shelfView,shelf.position+wall.normal*.18f+Vector3.up*.17f);yield return Frames(5);yield return Shot("创造空间_一架两株",false);
            yield return Pick(moving);yield return InvalidTop(shelf,.62f,.090f,"narrow","窄架");
            var neighbour=a.View.Get(staying).GetComponent<Collider>().bounds.center;AtTarget(neighbour,-1,staying);yield return Frames(5);yield return Aim(neighbour);
            Check(!a.Drag.Valid&&a.Drag.Feedback.Contains("pot"),"已有盆栽占用拒绝");yield return Drop();Check(a.Drag.HasGhost,"占用位置松开保留预览");
            yield return Right();yield return Release();
            foreach(var pair in new[]{("F08",new Vector3(18.3f,0,-17.8f)),("F09",new Vector3(21.4f,0,-15.1f)),("F02",new Vector3(16,0,-14f)),("F12",new Vector3(23.05f,0,-20.55f))})
                yield return FreePiece(pair.Item1,pair.Item2,0);
            var desk=a.State.placedFurniture.Single(p=>p.itemId=="F09"&&a.plan.FreePiece(p));yield return Pick(moving);
            yield return InvalidTop(desk,.73f,.05f,"surface","写字台桌边");yield return Shot("创造空间_桌边拒绝");
            yield return SpinTo(45);yield return ConfirmTop(moving,desk,.31f,.02f);
            var local=a.State.Plant(moving).position;float plantAngle=a.State.Plant(moving).rotationY;
            yield return Pick(desk.instanceId,WorldTop(desk,-.45f,0));var newSpot=new Vector3(20.15f,0,-17.1f);
            AtTarget(newSpot,-1);yield return Frames(5);yield return Aim(newSpot);yield return SpinTo(60);yield return Frames(4);
            Check(a.Drag.Valid,"带植物的书桌可移动 / "+a.Drag.Feedback);yield return Drop();desk=Host(desk.instanceId);
            Check((desk.position-newSpot).magnitude<.06f&&Math.Abs(Mathf.DeltaAngle(desk.rotationY,60))<.1f&&a.State.Plant(moving).position==local&&a.State.Plant(moving).rotationY==plantAngle&&
                Vector3.Distance(a.View.Get(moving).transform.position,SurfaceCollection.World(desk,local))<.001f,"桌子移动旋转后，原盆局部位置和朝向保留");
            var tablePoint=WorldTop(desk,-.45f,0);AtTarget(tablePoint,-1,desk.instanceId);yield return Frames(5);yield return Aim(tablePoint);yield return Press();yield return Release();yield return Click("remove");
            Check(a.State.Piece(desk.instanceId)!=null&&a.State.Plant(moving)!=null,"承托植物的家具禁止回收");yield return Right();
            foreach(string tableId in new[]{"F08","F02","F12"})
            {
                var table=a.State.placedFurniture.Single(p=>p.itemId==tableId&&a.plan.FreePiece(p));
                yield return Pick(moving);yield return ConfirmTop(moving,table,tableId=="F02"?.13f:.28f,0);
            }
            var rackPot=a.State.Plant(staying);Vector3 rel=rackPot.position;
            yield return Pick(shelf.instanceId,WorldTop(shelf,.59f,.09f));
            var otherWall=Supports.Wall("studio-north");yield return FaceWall(otherWall,-.55f,1.85f);
            Check(a.Drag.Valid,"带盆墙架可改装在对面实墙 / "+a.Drag.Feedback);yield return Drop();shelf=Host(shelf.instanceId);
            Check(shelf.wallId==otherWall.id&&a.State.Plant(staying).position==rel&&Vector3.Distance(a.View.Get(staying).transform.position,SurfaceCollection.World(shelf,rel))<.001f,"换墙后原架上盆栽随架转向");
            yield return Pick(moving);yield return ConfirmTop(moving,shelf,-.43f,.21f);
            Check(a.View.Get(moving).transform.position.y>a.eye.transform.position.y,"安装高于视线的托板也可实际放盆");
            yield return SystemMenu();yield return Click("save");yield return Click("load");
            Check(a.State.Piece(shelf.instanceId)?.wallId==otherWall.id&&a.State.Plant(staying).position==rel&&a.State.Plant(violet).parentFurnitureInstanceId==rearShelf.instanceId,"真实保存和读取还原支架、亲子陈列与原植物");
            Check(pictureIds.All(id=>a.State.placedFurniture.Any(p=>p.itemId==id&&p.wallId==pictureWall.id)),"三款自挂墙画随方案读回");
            yield return Right();
            foreach(var room in Supports.dressing.Where(p=>a.Catalog[p.item].fusion!=FusionForm.None))
            {
                var host=Host(room.id);var obj=a.View.Get(host.instanceId);Check(obj.GetComponentsInChildren<Exhibit>().All(e=>e.instanceId==host.instanceId||a.State.Plant(e.instanceId)?.onSurface==true)&&obj.GetComponent<FusionGrowth>().Foliage.vertexCount>0,
                    "家具内置植物继续生长，不能作为独立花盆选走 "+room.item);
            }
            File.WriteAllText(Path.Combine(output,"摆放存档.json"),JsonUtility.ToJson(a.State,true));
        }
    }
}
