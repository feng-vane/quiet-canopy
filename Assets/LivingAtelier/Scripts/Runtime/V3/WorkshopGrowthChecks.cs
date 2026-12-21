using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        static bool SameGrowth(Cultivation a,Cultivation b)=>a!=null&&b!=null&&a.studied==b.studied&&
            Math.Abs(a.age-b.age)<.000001&&Math.Abs(a.moisture-b.moisture)<.000001&&
            Math.Abs(a.furthestAge-b.furthestAge)<.000001&&Math.Abs(a.availableUtc-b.availableUtc)<.001;
        IEnumerator WorkshopGrowingRoute()
        {
            const string flower="P07",work="X04";
            Check(a.plan.Unlocked(a.State)==3,"完成第三间后开放续养样本");
            yield return StudySpecies(flower);yield return WorkAim(work);yield return Press();yield return Release();yield return Right();
            yield return ClickStation(a.nursery.can);yield return WaterSpecies(flower);
            yield return WorkAim(work);yield return Press(4.25f);yield return Release();
            yield return HoldClock();
            foreach(var id in new[]{flower,work})
            {
                if(id==flower)yield return AimSpecimen(id);else yield return WorkAim(id);
                int days=a.Catalog[id].botany.days;
                yield return WheelNotches(days*6);
                yield return MotionUntil(()=>Math.Abs(a.State.garden.Find(id).age-days*.5)<.00001,18,"固定滚轮刻度到达半程 "+id);
            }
            yield return Right();
            foreach(var id in new[]{flower,work})
            {
                yield return Collect(id);
                var stored=a.State.garden.WorkshopSample(id);
                Check(stored!=null&&stored.age>0&&!stored.collectedMature&&
                    SameGrowth(stored,a.State.garden.Find(id))&&
                    !a.State.selectedCatalogIds.Contains(id),"续养样本保存真实年龄、水分、历史和冷却，不计入成熟收藏 "+id);
            }
            yield return Walk(a.plan.rooms[2].entry,"带续养样本回第三间");yield return Middle();yield return Click("cat1");
            for(int page=0;page<12&&!a.Panel.Get("grow:"+flower);page++)yield return Click("next");
            Check(a.Panel.Get("grow:"+flower),"样板房可识别标注了创造空间的续养条目");
            yield return Aim(a.Panel.Get("grow:"+flower).Point);yield return Press(.26f);yield return Release();
            Check(!a.Drag.HasGhost&&a.Panel.Page==PanelPage.Library,"半成品不能从第三间的库中拖出");yield return ClosePages();
            yield return Walk(a.plan.freeEntry,"带半成品进入独立创造空间");
            var table=a.State.placedFurniture.Single(p=>p.itemId=="F02"&&a.plan.FreePiece(p));
            foreach(var id in new[]{flower,work})
            {
                bool onTable=id==flower;
                var point=onTable?WorldTop(table,.12f,-.08f):new Vector3(22,0,-20.35f);
                if(onTable)yield return FaceTop(table,.12f,-.08f);else AtTarget(point,-1);
                yield return Middle();yield return Click("cat"+(int)a.Catalog[id].wing);
                for(int n=0;n<12&&!a.Panel.Get("grow:"+id);n++)yield return Click("next");
                var tile=a.Panel.Get("grow:"+id);Check(tile,"设计库提供独立的续养样本 "+id);
                yield return Aim(tile.Point);yield return Press(.26f);yield return Aim(point);yield return Frames(6);
                Check(a.Drag.Valid,"半成品在创造空间可以落位 "+id+" / "+a.Drag.Feedback);yield return Release();
            }
            var plant=a.State.placedPlants.Single(p=>p.plantId==flower&&a.plan.FreePlant(p,a.State));
            var furniture=a.State.placedFurniture.Single(p=>p.itemId==work&&a.plan.FreePiece(p));
            var flowerSnapshot=a.State.garden.WorkshopSample(flower);
            Check(plant.onSurface&&plant.parentFurnitureInstanceId==table.instanceId&&plant.stage==GrowthStage.Developing&&
                SameGrowth(plant.cultivation,flowerSnapshot),
                $"桌上的白鹤芋保留半程植株和剩余水分 / {plant.stage}、年龄 {plant.cultivation.age:F6}、水量 {plant.cultivation.moisture:F6}、展样 {flowerSnapshot.age:F6}");
            var workSnapshot=a.State.garden.WorkshopSample(work);var fraction=a.View.Get(furniture.instanceId).GetComponent<FusionGrowth>().Fraction;
            Check(SameGrowth(furniture.cultivation,workSnapshot)&&
                Math.Abs(fraction-workSnapshot.age/a.Catalog[work].botany.days)<.001,
                $"落地的融合盥洗台保留半程蕨叶 / 入库 {workSnapshot.age:F4} 天、落地 {furniture.cultivation.age:F4} 天、形态 {fraction:F4}");
            var plantId=plant.instanceId;var furnitureId=furniture.instanceId;
            yield return SystemMenu();yield return Click("save");yield return Click("load");yield return ClosePages();
            Stage(new Vector3(18.74f,0,-19.5f),WorldTop(table,.12f,-.08f)+Vector3.up*.38f);yield return GalleryPlate("创造空间_半程白鹤芋");
            yield return AimBlank();yield return TapKey(Key.Q);
            foreach(var id in new[]{plantId,furnitureId})
            {
                var care=a.State.Plant(id)?.cultivation??a.State.Piece(id).cultivation;
                double start=care.age,water=care.moisture;
                if(care.availableUtc>=BotanicalCycle.Now)yield return new WaitForSecondsRealtime((float)(care.availableUtc-BotanicalCycle.Now)+.10f);
                yield return LookAtPlaced(id);yield return Press(4.25f);yield return Release();
                care=a.State.Plant(id)?.cultivation??a.State.Piece(id).cultivation;
                Check(care.availableUtc>BotanicalCycle.Now+16&&care.age==start&&Math.Abs(care.moisture-water)<.00001,"创造空间实浇续养，原有进度和已足的水量保留 "+id);
            }
            yield return AimBlank();yield return TapKey(Key.E);Check(a.nursery.HasClock,"创造空间可召回沙漏");
            foreach(var id in new[]{flower,work})
            {
                string instance=id==flower?plantId:furnitureId;int days=a.Catalog[id].botany.days;
                var care=a.State.Plant(instance)?.cultivation??a.State.Piece(instance).cultivation;
                yield return LookAtPlaced(instance);yield return WheelNotches(Mathf.RoundToInt((float)(days-care.age)*12));
                yield return MotionUntil(()=>Math.Abs(care.age-days)<.00001,20,"沙漏从半程继续到成熟 "+id);
                Check(a.State.garden.Find(id).age<days&&a.State.garden.WorkshopSample(id).age<days,"工坊中的生长与展厅原株及库中样本独立 "+id);
            }
            yield return Right();yield return LookAtPlaced(plantId);yield return Press();yield return Release();yield return Click("certifyWorkshop");yield return Right();
            Check(a.State.garden.WorkshopSample(flower,true)!=null&&a.Drag.LibraryRestriction(a.Catalog[flower])==null&&
                !a.nursery.Mature(flower),"工坊开花后可单独正式收纳，获得样板房摆放资格");
            Stage(new Vector3(18.74f,0,-19.5f),WorldTop(table,.12f,-.08f)+Vector3.up*.38f);yield return GalleryPlate("创造空间_成熟白鹤芋");

            var wall=Supports.Wall("studio-south");yield return FaceWall(wall,-.30f,1.24f);yield return Take("A01");
            yield return FaceWall(wall,-.30f,1.24f);Check(a.Drag.Valid,"工坊在自选墙面与高度安装墙架");yield return Release();
            var shelf=a.State.placedFurniture.Single(p=>p.itemId=="A01"&&a.plan.FreePiece(p));
            yield return Pick(plantId);yield return ConfirmTop(plantId,shelf,-.18f,.22f);
            yield return Pick(plantId);yield return ConfirmTop(plantId,table,.12f,-.08f);
            var contact=a.State.Plant(plantId).position;
            var rim=table.position+Quaternion.Euler(0,table.rotationY,0)*new Vector3(-.38f,.44f,.10f);
            yield return Pick(table.instanceId,rim);var moved=new Vector3(19.40f,0,-16.50f);
            AtTarget(moved,-1);yield return Aim(moved);yield return WheelNotches(1);yield return Frames(4);
            Check(a.Drag.Valid,"工坊移动带盆栽的边桌 / "+a.Drag.Feedback);yield return Drop();
            var host=a.State.Piece(table.instanceId);var movedPlant=a.State.Plant(plantId);
            Check(movedPlant.parentFurnitureInstanceId==host.instanceId&&movedPlant.position==contact&&
                Vector3.Distance(a.View.Get(plantId).transform.position,SurfaceCollection.World(host,contact))<.015f,
                "同株从墙架移回桌面，桌子旋转移动后花盆跟随");
        }
    }
}
