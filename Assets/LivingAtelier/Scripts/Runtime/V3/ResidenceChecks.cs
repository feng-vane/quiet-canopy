using System.IO;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        IEnumerator TapKey(Key key)
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));yield return Frames(2);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Frames(2);
        }
        IEnumerator AimBlank()
        {yield return Aim(a.eye.transform.position+Vector3.up*2+a.eye.transform.forward*.76f);}
        IEnumerator ResidencePictures()
        {
            float prior=a.eye.fieldOfView;
            bool built=a.plan.Count(a.State,2)==a.plan.Required(2);string phase=built?"_玩家装好":"_开场虚影";
            try
            {
                a.eye.fieldOfView=70;
                Stage(new Vector3(2.80f,0,-3.53f),new Vector3(7.04f,.99f,-1.71f));
                yield return Frames(10);yield return Shot("01_第三间入口"+phase,false);
                Stage(new Vector3(6.66f,0,6.22f),new Vector3(6.14f,1.00f,-.75f));
                yield return Frames(10);yield return Shot("02_回看会客区与主通道"+phase,false);
                if(built)
                {
                    a.eye.fieldOfView=58;Stage(new Vector3(5.60f,0,3.14f),new Vector3(6.51f,1.01f,4.90f));
                    yield return Frames(10);yield return Shot("03_阅读角银杏灯",false);
                }
            }
            finally{a.eye.fieldOfView=prior;}
        }
        IEnumerator TourFinishedRooms()
        {
            Check(a.plan.Residence&&Vector2.Distance(SpatialPlan.XZ(a.visitor.transform.position),SpatialPlan.XZ(a.plan.arrival))<.15f&&a.plan.Unlocked(a.State)==2&&
                !a.doors[0].activeSelf&&!a.doors[1].activeSelf&&a.doors[2].activeSelf,"开局可直接参观两间成品房并进入第三间练习");
            foreach(var s in a.plan.slots.Where(s=>s.room<2))
                Check(SpatialPlan.Occupied(a.State,s.id)&&!a.Targets.Visible(s.id),"固定成品陈设 "+s.id);
            yield return Walk(a.plan.rooms[0].entry,"从展厅南端通过连廊进入会客厅");
            yield return new WaitForSecondsRealtime(.26f);
            Check(a.State.garden.guidance.visitedLounge,"进入第一间后，金蝶记住该房间");
            var sofa=Host("L-sofa");var point=a.View.Get(sofa.instanceId).GetComponent<Collider>().bounds.center;
            yield return Aim(point);Check(a.LookAtExhibit()?.instanceId==sofa.instanceId,"入口可见真实沙发组合");
            yield return Press(.3f);yield return Release();Check(!a.Drag.HasGhost,"成品沙发无法长按移走");
            yield return TapKey(Key.E);Check(a.Panel.Page==PanelPage.Inspect&&a.Panel.Get("remove")==null&&a.Panel.Get("grab")==null,"E 查看成品，检查页无移除与抓取");yield return Right();
            yield return Walk(a.plan.rooms[1].entry,"第二间窗边书房");
            yield return new WaitForSecondsRealtime(.26f);
            Check(a.State.garden.guidance.visitedStudy,"穿过连廊进入第二间后，金蝶记住书房");
            foreach(string slot in new[]{"S-desk","room-study-side","room-study-wall"})
            {
                var piece=Host(slot);var exhibit=a.View.Get(piece.instanceId).GetComponent<Exhibit>();
                var stand=AvailableStand(exhibit,1);yield return Walk(stand,"书房观察位 "+slot);
                var bounds=exhibit.GetComponent<Collider>().bounds;bool visible=false;
                foreach(float x in new[]{0f,-.65f,.65f})
                foreach(float y in new[]{0f,-.45f,.45f})
                {
                    var candidate=bounds.center+new Vector3(x*bounds.extents.x,y*bounds.extents.y,0);
                    var ray=new Ray(a.eye.transform.position,candidate-a.eye.transform.position);
                    if(visible||!Physics.Raycast(ray,out var hit,SpatialPlan.Reach,1|1<<8|1<<9|1<<SpatialPlan.FloorLayer,QueryTriggerInteraction.Ignore))continue;
                    var seen=hit.collider.GetComponentInParent<Exhibit>();
                    if(!seen||seen!=exhibit&&(a.State.Plant(seen.instanceId)?.parentFurnitureInstanceId!=piece.instanceId||
                        a.Observation(seen.instanceId)!=SpatialPlan.Observation(slot)))continue;
                    point=candidate;visible=true;
                }
                Check(visible,"从实际站位看见 "+slot);yield return Aim(point);yield return TapKey(Key.E);
                Check(a.Panel.Page==PanelPage.Inspect&&(a.InspectInstance==piece.instanceId||a.State.Plant(a.InspectInstance)?.parentFurnitureInstanceId==piece.instanceId)&&
                    a.Observation(a.InspectInstance)==SpatialPlan.Observation(slot),
                    "可选观察确实指向眼前的家具 "+slot+" / "+a.InspectInstance);yield return Right();
            }
            yield return Walk(a.plan.rooms[2].entry,"第三间家庭公共区");
            var goals=a.plan.slots.Where(s=>s.room==2).ToArray();
            Check(goals.All(s=>a.Targets.Visible(s.id)&&!SpatialPlan.Occupied(a.State,s.id))&&
                a.State.placedFurniture.All(p=>a.LockedInstance(p.instanceId))&&a.State.placedPlants.All(p=>a.LockedInstance(p.instanceId)),
                "第三间开局 "+goals.Length+" 个虚影，家具与独立盆栽均由玩家搬入");
            Check(goals.Count(s=>a.Catalog[s.itemId].fusion!=FusionForm.None)==3&&goals.All(s=>s.itemId!="X04"),"第三间有花屏、银杏灯和裂隙茶几的虚影，未展示盥洗台");
            yield return ResidencePictures();
        }
        IEnumerator InstallFirstSeat()
        {
            var goal=a.plan.Slot("family-reading");yield return Walk(AvailableStand(Sample("F01")),"家具区收藏第一把单椅");yield return Collect("F01");
            yield return Walk(a.plan.rooms[2].entry,"带着收藏回第三间");AtTarget(goal.position,2);yield return Frames();
            yield return Middle();Check(a.Panel.Page==PanelPage.Library,"中键直接打开设计库");
            var tile=a.Panel.Get("take:F01");yield return Aim(tile.Point);yield return Press(.27f);
            Check(a.Mode==SpatialMode.Placement&&a.Drag.Item=="F01","左键长按库中单椅拖出预览");
            yield return Aim(goal.position);yield return WheelNotches(2);Check(Mathf.Abs(a.Drag.Angle-30)<.01f,"库中单椅前滚两格转 30 度");
            yield return WheelNotches(-1);Check(Mathf.Abs(a.Drag.Angle-15)<.01f&&!a.Drag.Valid,"反滚一格回到 15 度，朝向不符时不能安装");
            yield return TapKey(Key.E);Check(a.Mode==SpatialMode.Placement&&!a.nursery.HasClock,"拖动时 E 不抢占操作");
            yield return SpinTo(goal.yaw);yield return Frames(4);
            Check(a.Drag.Valid&&a.Drag.Candidate==goal,"转到虚影方向后出现目标吸附 / "+a.Drag.Feedback);
            yield return Release();var chair=Host(goal.id);Check(chair!=null&&!a.Targets.Visible(goal.id)&&Mathf.Abs(Mathf.DeltaAngle(chair.rotationY,goal.yaw))<.01f,"松开后单椅实装，最终朝向与虚影一致");
            yield return SystemMenu();yield return Click("save");yield return Click("load");yield return ClosePages();
            Check(a.plan.Count(a.State,2)==1&&a.plan.Unlocked(a.State)==2&&!a.Targets.Visible(goal.id)&&a.Targets.Visible("room-screen"),"只安装一件后读档，实物和其余虚影均保留");
        }
        IEnumerator GetCareToolsAndPlants()
        {
            yield return Walk(StationStand(a.nursery.can),"西翼苗圃养护台");
            yield return AimBlank();yield return TapKey(Key.Q);yield return TapKey(Key.E);
            Check(!a.nursery.HasCan&&!a.nursery.HasClock,"未亲手拿取时两个快捷键均锁定");
            string[] plants={"P02","P12"};string[] works={"X01","X02","X03"};
            foreach(var id in plants)yield return StudySpecies(id);
            foreach(var id in works){yield return WorkAim(id);yield return Press();yield return Release();Check(a.Panel.Page==PanelPage.Inspect,"阅读融合家具档案 "+id);yield return Right();}
            yield return ClickStation(a.nursery.can);var can=a.nursery.HeldInstrument;
            Check(a.nursery.HasCan&&a.State.garden.canUnlocked&&!a.State.garden.clockUnlocked,"亲手拿起水壶只解锁 Q");
            yield return AimBlank();yield return TapKey(Key.Q);yield return TapKey(Key.E);
            Check(a.nursery.HeldInstrument==can&&!a.State.garden.clockUnlocked,"重复 Q 保留原壶，未解锁 E 不换走它");
            foreach(var id in plants)yield return WaterSpecies(id);
            foreach(var id in works){yield return WorkAim(id);yield return Press(4.25f);yield return Release();Check(a.State.garden.Find(id).moisture>0,"实浇融合家具根区 "+id);}
            yield return Right();yield return ClickStation(a.nursery.clock,true);
            Check(a.nursery.HasClock&&a.State.garden.clockUnlocked,"亲手拿起沙漏后才解锁 E");
            foreach(var id in plants){yield return AimSpecimen(id);yield return SpinCurrent(id,a.Catalog[id].botany.days);}
            foreach(var id in works){yield return WorkAim(id);yield return SpinCurrent(id,a.Catalog[id].botany.days);}
            yield return Right();
        }
        IEnumerator RecallAwayFromStation()
        {
            yield return AimBlank();yield return TapKey(Key.Q);Check(a.nursery.HasCan&&a.nursery.HeldInstrument==a.nursery.can.gameObject,"回第三间按 Q 召回唯一水壶");
            yield return TapKey(Key.E);yield return TapKey(Key.E);
            Check(a.nursery.HasClock&&a.nursery.HeldInstrument==a.nursery.clock.gameObject,"对空按 E 切换并重复召回同一沙漏");
            string before=JsonUtility.ToJson(a.State.garden);yield return Frames(8);
            Check(before==JsonUtility.ToJson(a.State.garden)&&a.nursery.WaterJets.All(j=>!j.enabled),"召回本身不浇水、不拨动时间");
            var chair=Host("family-reading");var point=a.View.Get(chair.instanceId).GetComponent<Collider>().bounds.center;
            AtTarget(point,2,chair.instanceId);yield return Frames();yield return Aim(point);yield return TapKey(Key.E);
            Check(a.Panel.Page==PanelPage.Inspect&&a.InspectInstance==chair.instanceId,"持沙漏瞄准单椅时 E 仅打开该单椅档案");
            yield return TapKey(Key.Q);Check(a.nursery.HasClock,"已解锁 Q 在菜单里也不会拿取水壶");yield return Right();yield return Right();
        }
        IEnumerator FurnishFamilyRoom()
        {
            var goals=a.plan.slots.Where(s=>s.room==2).ToArray();
            foreach(var id in goals.Select(s=>s.itemId).Distinct().Where(id=>!a.State.selectedCatalogIds.Contains(id)))yield return Collect(id);
            yield return Walk(a.plan.rooms[2].entry,"从展区回第三间安装其余陈设");
            yield return RecallAwayFromStation();
            yield return TapKey(Key.G);
            foreach(var goal in goals.Where(s=>!SpatialPlan.Done(a.State,s.id)).OrderBy(s=>a.Catalog[s.itemId].floorCover?0:s.onSupport?3:a.Catalog[s.itemId].wallMounted?1:2).ToArray())
            {
                int before=a.plan.Count(a.State,2);
                yield return new WaitForSecondsRealtime(.26f);
                var powder=a.transform.Find(SpatialCues.RootName+"/空中金粉").GetComponent<MeshRenderer>();
                Check(powder.gameObject.activeInHierarchy&&powder.enabled,"第 "+(before+1)+" 件安装前仍有可跟随的空中金粉");
                yield return Match(goal);
                Check(a.plan.Count(a.State,2)==before+1&&SpatialPlan.Occupied(a.State,goal.id)&&!a.Targets.Visible(goal.id),"玩家每次只装好自己选择的一件 "+goal.id);
            }
            yield return Frames(2);
            Check(!a.transform.Find(SpatialCues.RootName).gameObject.activeSelf,"完成第十七件后金蝶、引线和提示一同退场");
            Check(goals.All(s=>!a.Targets.Visible(s.id))&&a.plan.Unlocked(a.State)==3&&!a.doors[2].activeSelf,"装好全部虚影后开放独立创造空间");
            foreach(var key in new[]{"room-screen","family-ginkgo","family-tea"})
            {
                var p=Host(key);var work=a.View.Get(p.instanceId).GetComponent<FusionGrowth>();
                Check(work&&work.Fraction>.99f&&work.Foliage.vertexCount>0,"真实安装的成熟融合家具 "+a.Catalog[p.itemId].title);
            }
            var ginkgo=a.View.Get(Host("family-ginkgo").instanceId).GetComponent<FusionGrowth>();
            var lamp=ginkgo.LightHead;var leaves=ginkgo.transform.TransformPoint(ginkgo.Foliage.bounds.center)-lamp.transform.position;
            Check(lamp.enabled&&lamp.type==LightType.Spot&&lamp.intensity>0&&leaves.magnitude<lamp.range&&
                Vector3.Angle(lamp.transform.forward,leaves)<lamp.spotAngle*.5f,"银杏灯按自身方向点亮，灯下叶面在光束内");
            var aisle=Physics.CapsuleCastAll(new Vector3(3.72f,.32f,-3.3f),new Vector3(3.72f,1.48f,-3.3f),.28f,Vector3.forward,8.9f,1|1<<9,QueryTriggerInteraction.Ignore);
            Check(aisle.All(hit=>hit.collider==a.visitor),"成熟家具与盆栽没有占用主通道");
            yield return Walk(new Vector3(3.80f,0,5.57f),"沿成熟花屏外侧走到阅读角");yield return ResidencePictures();
        }
        IEnumerator EditAndSaveFamilyRoom()
        {
            var chair=Host("family-reading");string chairId=chair.instanceId;var spot=chair.position;bool found=false;
            yield return Pick(chairId);yield return WheelNotches(1);
            foreach(var offset in new[]{new Vector3(.30f,0,.48f),new Vector3(-.36f,0,.54f),new Vector3(.42f,0,-.32f),new Vector3(.12f,0,.70f)})
            {
                spot=chair.position+offset;
                if(a.plan.FloorConflict(a.State,a.Catalog,chair.itemId,spot,a.Drag.Angle,chairId,chair.VisualSlot)!=null)continue;
                AtTarget(spot,2);yield return Frames();yield return Aim(spot);yield return Frames(4);
                if(a.Drag.Valid&&a.Drag.Candidate==null){found=true;break;}
            }
            Check(found,"已装好单椅可自选位置与角度 / "+a.Drag.Feedback);yield return Drop();
            Check(Vector3.Distance(a.State.Piece(chairId).position,spot)<.06f&&!a.Targets.Visible("family-reading"),"移动实际单椅后保留完成记录");
            var table=Host("room-story-table");var shelf=Host("family-wall");string violet=a.State.placedPlants.Single(p=>p.parentFurnitureInstanceId==shelf.instanceId).instanceId;
            yield return Pick(violet);yield return ConfirmTop(violet,table,.19f,-.12f);
            yield return Pick(violet);yield return InvalidTop(table,.48f,0,"台面","边桌边缘");yield return Right();yield return Release();
            yield return Pick(violet);yield return ConfirmTop(violet,shelf,-.21f,.22f);
            string snapshot=JsonUtility.ToJson(a.State.Piece(chairId));var contact=a.State.Plant(violet).position;
            yield return SystemMenu();yield return Click("save");yield return Click("load");yield return ClosePages();
            Check(!a.transform.Find(SpatialCues.RootName).gameObject.activeSelf,"读回已解锁方案后金蝶继续退场");
            Check(a.State.garden.canUnlocked&&a.State.garden.clockUnlocked&&snapshot==JsonUtility.ToJson(a.State.Piece(chairId))&&a.State.Plant(violet).position==contact&&a.plan.Unlocked(a.State)==3,
                "读档保留实装陈设、二次调整、架面落点、创造空间和两个快捷键");
            File.WriteAllText(Path.Combine(output,"住宅练习存档.json"),JsonUtility.ToJson(a.State,true));
            yield return Walk(a.plan.freeEntry,"独立创造空间");yield return FreePiece("F02",new Vector3(20.20f,0,-17.80f),30);
            Check(a.FreePieces==1&&a.State.placedFurniture.Any(p=>p.itemId=="F02"&&a.plan.FreePiece(p)&&Mathf.Abs(p.rotationY-30)<.05f),"创造空间从库中取出的边桌能自由旋转并按 30 度落位");
            yield return Walk(a.plan.rooms[2].entry,"离开并重返第三间");Check(a.State.Piece(chairId)!=null&&a.plan.Count(a.State,2)==a.plan.Required(2),"重返第三间不会重新生成虚影或补回家具");
        }
        IEnumerator ResidenceWalk()
        {
            yield return TourFinishedRooms();yield return InstallFirstSeat();yield return GetCareToolsAndPlants();
            yield return FurnishFamilyRoom();yield return EditAndSaveFamilyRoom();
        }
    }
}
