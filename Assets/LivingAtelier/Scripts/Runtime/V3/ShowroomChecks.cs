using System.Collections;
using System.Linq;
using System.IO;
using UnityEngine;

namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        IEnumerator ShowroomFrame(int room,string phase)
        {
            Vector3[] views={new Vector3(-3.66f,0,-5.79f),new Vector3(-3.18f,0,3.46f),new Vector3(3.18f,0,-3.18f)};
            Vector3[] looks={new Vector3(-6.61f,1.03f,-2.61f),new Vector3(-6.60f,.92f,4.43f),new Vector3(7.28f,1.00f,-2.40f)};
            Stage(views[room],looks[room]);yield return Frames(6);yield return Shot(new[]{"客厅","书房","亲子区"}[room]+"_"+phase,false);
            if(room==0)
            {
                Stage(new Vector3(-3.10f,0,-2.02f),new Vector3(-6.30f,.92f,-4.98f));yield return Frames(6);yield return Shot("客厅后侧_"+phase,false);
                Stage(new Vector3(-6.60f,0,-5.61f),new Vector3(-6.60f,1.25f,-.45f));yield return Frames(6);yield return Shot("客厅中轴_"+phase,false);
            }
        }
        IEnumerator MatchRoomAccessory(TargetSlot goal)
        {
            var def=a.Catalog[goal.itemId];Vector3 point=goal.position;
            if(def.wallMounted)
            {
                var wall=Supports.Wall(goal.wallId);yield return FaceWall(wall,wall.U(point),point.y);
            }
            else if(goal.onSupport)
            {
                var parent=a.State.placedFurniture.Single(p=>p.targetSlot==goal.parentSlot);
                var local=SurfaceCollection.Local(parent,point);yield return FaceTop(parent,local.x,local.z);
            }
            else
            {
                // Use an exposed corner; the sofa and coffee table may already sit over the middle.
                point+=new Vector3(-goal.coverSize.x*.38f,0,-goal.coverSize.y*.23f);
                AtTarget(point,goal.room);yield return Frames(5);
            }
            yield return Take(def.id);yield return Aim(point);yield return Frames(4);
            Check(a.Drag.Valid&&a.Drag.Candidate==goal,"正常输入命中目标 "+goal.id+" / "+a.Drag.Feedback);
            yield return Drop();Check(SpatialPlan.Done(a.State,goal.id)&&!a.Targets.Visible(goal.id),"手动放置并消去单件虚影 "+goal.id);
        }
        IEnumerator LoungeDirections()
        {
            var shelf=Host("room-tv-shelf");var tv=Host("room-tv");
            var board=Supports.Top(shelf.itemId);
            float shelfEdge=shelf.position.x+a.Catalog[shelf.itemId].footprint.x*-.5f;
            float gap=shelfEdge-(tv.position.x+a.Catalog[tv.itemId].footprint.x*.5f);
            float height=shelf.position.y+board.patches[0].y;
            var pot=a.State.placedPlants.Single(p=>p.targetSlot=="room-tv-flower");
            Check(gap>.79f&&Mathf.Abs(height-1.09f)<.002f&&pot.parentFurnitureInstanceId==shelf.instanceId&&
                Mathf.Abs(a.View.Get(pot.instanceId).transform.position.y-height)<.001f,"电视与架边净距 "+gap.ToString("F2")+" 米，薰衣草盆底与架面同高 "+height.ToString("F2")+" 米");
            var shots=new[]{
                ("01_前_电视墙",new Vector3(-5.48f,0,-6.18f),new Vector3(-5.98f,.99f,-1.80f)),
                ("02_后_沙发与挂画",new Vector3(-5.85f,0,-.45f),new Vector3(-6.08f,1.02f,-5.35f)),
                ("03_左_落地窗",new Vector3(-2.94f,0,-3.72f),new Vector3(-7.35f,1.03f,-3.47f)),
                ("04_右_客厅入口",new Vector3(-8.56f,0,-3.10f),new Vector3(-3.24f,1.08f,-3.50f))
            };
            float fov=a.eye.fieldOfView;
            try
            {
                a.eye.fieldOfView=65;
                foreach(var (name,at,look) in shots)
                {
                    Stage(at,look);yield return Frames(8);
                    Check(a.plan.RoomAt(a.eye.transform.position)==0,"机位位于首间客厅 "+name);yield return Shot(name,false);
                }
            }
            finally{a.eye.fieldOfView=fov;}
        }
        IEnumerator ManualShowrooms()
        {
            bool photos=job=="loungePhotos";
            Check(a.State.placedFurniture.Count==3&&a.State.placedFurniture.All(p=>a.plan.Slot(p.targetSlot).installed)&&
                a.State.placedFurniture.Count(p=>p.itemId=="A01")==2&&Host("room-living-rug")?.itemId=="A05"&&a.State.placedPlants.Count==0&&a.State.reservedRoomPieces.Count==0&&a.State.reservedRoomPlants.Count==0,
                "开局客厅的地毯和前后墙架已经到位，其他待摆家具和盆栽全是虚影");
            foreach(var goal in a.plan.slots)
            {
                if(goal.installed)
                {
                    var fixture=a.State.placedFurniture.Single(p=>p.targetSlot==goal.id);
                    Check(!a.Targets.Visible(goal.id)&&a.View.Get(fixture.instanceId).GetComponent<BoxCollider>().enabled,"开局直接使用预装实体 "+goal.id);
                    continue;
                }
                var ghost=GameObject.Find("目标 / "+goal.id);Check(a.Targets.Visible(goal.id)&&ghost,"任何房间均可看见待放虚影 "+goal.id);
                var mesh=ghost.GetComponentsInChildren<MeshRenderer>().Where(r=>!r.GetComponent<TMPro.TMP_Text>()).ToArray();
                Check(mesh.Length>0&&mesh.All(r=>r.sharedMaterials.All(m=>m==(a.Catalog[goal.itemId].floorCover?Supports.rugProjection:a.targetGlass)))&&!ghost.GetComponentsInChildren<Collider>(true).Any(c=>c.enabled)&&
                    !ghost.GetComponentsInChildren<Light>(true).Any(l=>l.enabled)&&!ghost.GetComponentInChildren<Exhibit>(),"虚影无实体材质、碰撞或灯光 "+goal.id);
            }
            Check(a.plan.slots.All(s=>s.room!=0||s.itemId!="F02"&&s.itemId!="F01")&&!GameObject.Find("会客室地毯")&&!GameObject.Find("Field rug"),"客厅扶手椅和圆边桌均无实体或虚影");
            Check(Supports.art.All(w=>GameObject.Find(w.title).GetComponentsInChildren<MeshRenderer>().Any(r=>r.sharedMaterial!=a.targetGlass)),"默认墙画进入即是实体");
            if(!photos)foreach(int room in new[]{0,1,2})yield return ShowroomFrame(room,"待摆虚影");
            var courtIds=new[]{"L-sofa","room-living-rug","room-tea","room-tv"};var axis=a.plan.Slot("L-sofa").position.x;
            Check(courtIds.All(id=>Mathf.Abs(a.plan.Slot(id).position.x-axis)<.0001f)&&a.plan.Slot("room-tv").yaw==180&&a.plan.Slot("room-tv").position.z>a.plan.Slot("room-tea").position.z,
                "地毯、沙发、茶几、前墙电视中心同轴 x="+axis.ToString("F3")+" 米，屏幕正对座位");
            // Isolated nursery precondition only. Each collection, placement, rotation and drop below uses device input.
            a.Commit(d=>{foreach(var def in a.Catalog.Values.Where(v=>v.HasCultivation)){var record=d.garden.Study(def.id);record.age=record.furthestAge=def.botany.days;record.moisture=0;}});
            for(int room=0;room<3;room++)
            {
                var targets=a.plan.slots.Where(t=>t.room==room&&!t.installed)
                    .OrderBy(t=>t.itemId=="X03"?-2:t.id=="L-sofa"?-1:t.onSupport||!string.IsNullOrEmpty(t.parentSlot)?3:t.coverSize.x>0?2:0).ToArray();
                foreach(var slot in targets)
                {
                    if(!a.State.selectedCatalogIds.Contains(slot.itemId))yield return Collect(slot.itemId);
                    int before=a.State.placedFurniture.Count+a.State.placedPlants.Count;
                    yield return Match(slot);
                    Check(a.State.placedFurniture.Count+a.State.placedPlants.Count==before+1,"每次确认只生成玩家摆入的一件 "+slot.id);
                    if(slot.itemId=="X03"&&!photos){yield return ShowroomFrame(0,"只放茶几");}
                    if(a.Catalog[slot.itemId].fusion!=FusionForm.None)
                    {
                        var piece=a.State.placedFurniture.Single(p=>p.targetSlot==slot.id);
                        var live=a.View.Get(piece.instanceId).GetComponent<FusionGrowth>();
                        Check(live&&live.Foliage.vertexCount>0&&live.Fraction>.99f&&a.View.Get(piece.instanceId).GetComponent<Collider>().enabled,"融合家具手动落位后拥有独立实体和实际植冠 "+slot.itemId);
                    }
                }
                if(room==0)Check(!a.State.selectedCatalogIds.Contains(SurfaceCollection.Shelf)&&!a.State.selectedCatalogIds.Contains("A05")&&a.State.placedFurniture.Count(p=>p.targetSlot=="room-living-rug")==1,
                    "完成客厅不需要领取墙架或地毯，地毯只有一张");
                Check(a.plan.Unlocked(a.State)==room+1,"通过逐件摆放完成第 "+(room+1)+" 间");
                if(photos){yield return LoungeDirections();yield break;}
                yield return ShowroomFrame(room,"亲手摆完");
            }
            var tea=Host("room-tea");var pot=a.State.placedPlants.Single(p=>p.targetSlot=="L-leaf");
            var back=Host("room-living-wall");var front=Host("room-tv-shelf");var lavender=a.State.placedPlants.Single(p=>p.targetSlot=="room-tv-flower");
            Check(pot.onSurface&&!pot.onFloor&&pot.parentFurnitureInstanceId==back.instanceId&&back.position.z<Host("room-sofa").position.z&&
                Mathf.Abs(a.View.Get(pot.instanceId).transform.position.y-back.position.y-Supports.Top("A01").patches[0].y)<.001f&&!a.State.placedPlants.Any(v=>v.parentFurnitureInstanceId==tea.instanceId),
                "后架紫罗兰的盆底贴合托板，客厅茶几与地面均无这盆花");
            var tv=Host("room-tv");var flower=a.View.Get(lavender.instanceId);float tvEdge=tv.position.x+a.Catalog[tv.itemId].footprint.x*.5f;
            float gap=flower.GetComponentsInChildren<MeshRenderer>().Min(r=>r.bounds.min.x)-tvEdge;
            Check(lavender.plantId=="P12"&&lavender.onSurface&&lavender.parentFurnitureInstanceId==front.instanceId&&front.wallId==tv.wallId&&
                Mathf.Abs(flower.transform.position.y-front.position.y-Supports.Top("A01").patches[0].y)<.001f&&gap>.20f,"电视右架薰衣草盆底贴合，成熟植株到屏幕侧边净距 "+gap.ToString("F2")+" 米");
            Check(Host("room-tv").wallId=="living-north"&&a.View.Get(Host("room-tv").instanceId).transform.forward.z<-.999f,"大屏电视可从家具展区取用，实际贴前墙朝向沙发");
            yield return SystemMenu();yield return Click("save");string beforeLoad=JsonUtility.ToJson(a.State);
            yield return Click("load");Check(beforeLoad==JsonUtility.ToJson(a.State)&&a.plan.slots.All(t=>!a.Targets.Visible(t.id)),"已摆件、独立生长与房间完成记录读回后保持");
            yield return Right();File.WriteAllText(Path.Combine(output,"手动完成的样板房.json"),JsonUtility.ToJson(a.State,true));
        }
    }
}
