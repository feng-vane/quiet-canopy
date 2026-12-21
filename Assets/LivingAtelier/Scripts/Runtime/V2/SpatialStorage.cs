using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Atelier.V2
{
    public static class SpatialStorage
    {
        public static string PathFor(bool verification)=>Path.Combine(Application.persistentDataPath,verification?"Verification/V2":"Designs","atelier-v2.json");
        static void Need(bool ok,string reason){if(!ok)throw new InvalidDataException(reason);}
        public static DesignDocument Parse(string json,SpatialPlan plan,Dictionary<string,ItemDefinition> defs)
        {
            var token=JObject.Parse(json);
            int version=(int?)token["schemaVersion"]??0;
            Need((version==2||version==3)&&(int?)token["sceneContentVersion"]==version,"存档版本不匹配。");
            if(version==3)Need(token["garden"] is JObject&&token["garden"]["specimens"] is JArray,"缺少植物培养日志。");
            foreach(var field in new[]{"selectedCatalogIds","placedFurniture","placedPlants"})Need(token[field] is JArray,"存档清单不完整。");
            var d=JsonUtility.FromJson<DesignDocument>(json);
            if(version==3&&token["garden"]["dock"]==null)d.garden.dock=-1;
            d.reservedRoomPieces??=new List<Piece>();d.reservedRoomPlants??=new List<Plant>();d.completedPortableTargets??=new List<string>();
            if(version==2&&plan.surfaces&&plan.surfaces.legacyPlan)plan=plan.surfaces.legacyPlan;
            if(version==3&&plan.Residence&&!d.residencePrepared)
            {
                var old=Parse(json,plan.previousCourse,defs);plan.PrepareResidence(old,defs);
                return Parse(JsonUtility.ToJson(old),plan,defs);
            }
            if(version==3&&plan.surfaces&&!plan.Residence){plan.surfaces.UpgradeShowroom(d,plan,defs);plan.surfaces.InstallFixtures(d,plan);}
            Need(d.previouslyOpened>=0&&d.previouslyOpened<=plan.rooms.Length&&d.completedPortableTargets.All(id=>plan.Slot(id)?.portable==true)&&d.completedPortableTargets.Distinct().Count()==d.completedPortableTargets.Count,"房间布置记录无效。");
            Need(d.environmentPresetId=="Morning"||d.environmentPresetId=="Dusk","无法识别观赏时间。");
            Need(d.wallFinishId=="Warm Plaster"||d.wallFinishId=="Soft Stone","无法识别墙面饰面。");
            var ids=new HashSet<string>();var used=new HashSet<string>();var sockets=new HashSet<string>();
            Need(d.selectedCatalogIds.All(id=>id!=null && defs.ContainsKey(id) && used.Add(id)),"设计库中有无效或重复编号。");used.Clear();
            void Instance(string id,string item,bool plant)
            {Need(!string.IsNullOrWhiteSpace(id)&&ids.Add(id),"实例编号重复或为空。");Need(item!=null&&defs.TryGetValue(item,out var def)&&def.IsPlant==plant,"未知展品。");}
            TargetSlot Target(string slotId,string item)
            {
                if(string.IsNullOrEmpty(slotId))return null;
                var s=plan.Slot(slotId);Need(s!=null && s.itemId==item && used.Add(slotId),"陈设目标无效或重复。");return s;
            }
            void Floor(string item,Vector3 p,float yaw,TargetSlot slot,string id)
            {
                Need(SpatialPlan.Finite(p)&&SpatialPlan.Finite(yaw)&&Mathf.Abs(p.y)<.01f,"存档位置无效。");
                if(slot!=null)Need(Vector3.Distance(slot.position,p)<.025f&&Mathf.Abs(Mathf.DeltaAngle(yaw,slot.yaw))<.15f||
                    version==2&&plan.surfaces&&SurfaceCollection.FormerTarget(item,slot.id,p,yaw),"训练物品偏离目标。");
                else if(plan.Residence&&plan.RoomAt(p)==2)
                {
                    var reason=plan.PracticeFloorError(p,plan.Size(defs[item],d.Piece(id)?.VisualSlot),yaw,defs[item].floorCover);Need(reason==null,reason);
                }
                else Need(SpatialPlan.Fits(plan.freeFloor,p,plan.Size(defs[item],d.Piece(id)?.VisualSlot),yaw)&&!plan.NearDoor(p,plan.Size(defs[item],d.Piece(id)?.VisualSlot),yaw),"家具越界或占用入口。");
                var conflict=plan.FloorConflict(d,defs,item,p,yaw,id,slot?.id??d.Piece(id)?.VisualSlot);
                Need(conflict==null,"物品位置冲突 "+id+" · "+conflict);
            }
            foreach(var p in d.placedFurniture)
            {
                Need(p!=null,"空家具记录。");Instance(p.instanceId,p.itemId,false);
                Need(new[]{"Natural","Smoked","Chalk"}.Contains(p.materialVariantId)&&p.screenOpenness>=0&&p.screenOpenness<=1,"饰面或百叶状态无效。");
                var slot=Target(p.targetSlot,p.itemId);
                if(plan.Residence&&!string.IsNullOrEmpty(p.designSlot))Need(plan.Slot(p.designSlot)?.itemId==p.itemId,"家具初始款式无效。");
                Need(defs[p.itemId].wallMounted||string.IsNullOrEmpty(p.wallId),"只有壁挂配件可以绑定墙面。");
                Need(!p.showroom,"样板房实体必须经过摆放。");
                if(defs[p.itemId].wallMounted)
                {
                    Need(version==3&&plan.surfaces&&SpatialPlan.Finite(p.position)&&SpatialPlan.Finite(p.rotationY),"壁挂记录无效。");
                    var wall=plan.surfaces.Wall(p.wallId);Need(wall!=null&&Mathf.Abs(Mathf.DeltaAngle(p.rotationY,wall.Angle))<.1f,"墙面或安装朝向无效。");
                    Need(!plan.ViewOnly(wall.room)||slot!=null,"成品房的墙面陈设已固定。");
                    Need(slot==null||slot.wallId==p.wallId&&Vector3.Distance(slot.position,p.position)<.025f,"壁挂件偏离目标。");
                    var error=plan.surfaces.MountError(d,defs,wall,p.position,p.instanceId,p.itemId);Need(error==null,error);
                }
                else Floor(p.itemId,p.position,p.rotationY,slot,p.instanceId);
            }
            foreach(var p in d.placedPlants)
            {
                Need(p!=null,"空植物记录。");Instance(p.instanceId,p.plantId,true);var s=Target(p.targetSlot,p.plantId);
                Need((int)p.stage>=0&&(int)p.stage<=2&&SpatialPlan.Finite(p.rotationY),"植物阶段或朝向无效。");
                if(p.onSurface)
                {
                    var host=d.Piece(p.parentFurnitureInstanceId);Need(version==3&&plan.surfaces&&host!=null&&!p.onFloor&&string.IsNullOrEmpty(p.socketId)&&SpatialPlan.Finite(p.position),"桌面植物归属无效。");
                    Need(!plan.ViewOnly(plan.surfaces.Room(plan,host))||s!=null,"成品房的盆栽已固定。");
                    Need(s==null||s.onSupport&&host.targetSlot==s.parentSlot&&Vector3.Distance(SurfaceCollection.World(host,p.position),s.position)<.025f,"架上植物偏离目标。");
                    var error=plan.surfaces.Landing(d,defs,host,defs[p.plantId],p.position,p.instanceId);Need(error==null,error);
                }
                else if(p.onFloor){Need(string.IsNullOrEmpty(p.parentFurnitureInstanceId)&&(s==null||string.IsNullOrEmpty(s.parentSlot)),"落地植物归属无效。");Floor(p.plantId,p.position,p.rotationY,s,p.instanceId);}
                else
                {
                    var parent=d.Piece(p.parentFurnitureInstanceId);
                    Need(parent!=null&&StudioRules.SocketIndex(p.socketId,out int i)&&i<defs[parent.itemId].sockets.Length,"附属种植槽不存在。");
                    Need(sockets.Add(parent.instanceId+"/"+p.socketId),"同一槽位重复种植。");
                    string canopy=plan.CanopyConflict(d,defs,p,parent,parent.position,parent.rotationY);Need(canopy==null,canopy);
                    float expected=s?.yaw??0;
                    if(version==2&&plan.surfaces&&s?.id=="B-reed"&&SurfaceCollection.FormerTarget(parent.itemId,parent.targetSlot,parent.position,parent.rotationY))expected=0;
                    Need(s==null?string.IsNullOrEmpty(parent.targetSlot):s.parentSlot==parent.targetSlot&&p.socketId=="S"+s.socket&&Mathf.Abs(Mathf.DeltaAngle(parent.rotationY+p.rotationY,expected))<.15f,"植物与训练目标归属或朝向不符。");
                }
            }
            int unlocked=plan.Unlocked(d);
            if(plan.Residence)Need(plan.slots.Where(s=>plan.ViewOnly(s.room)).All(s=>used.Contains(s.id)),"成品房缺少固定陈设。");
            Need(!used.Any(id=>plan.Slot(id).room>unlocked),"挑战顺序无效。");
            foreach(var p in d.reservedRoomPieces)
            {
                Need(p!=null,"空的待放家具记录。");Instance(p.instanceId,p.itemId,false);
                Need(plan.Slot(p.targetSlot)?.itemId==p.itemId||string.IsNullOrEmpty(p.targetSlot)&&(plan.Residence||defs[p.itemId].wallMounted),"待放家具记录无效。");
            }
            foreach(var p in d.reservedRoomPlants){Need(p!=null&&!p.onSurface&&!p.onFloor&&string.IsNullOrEmpty(p.parentFurnitureInstanceId),"待放植物记录无效。");Instance(p.instanceId,p.plantId,true);}
            Need(d.placedFurniture.Count(p=>plan.FreePiece(p))<=StudioRules.MaxPieces && d.placedPlants.Count(p=>plan.FreePlant(p,d))<=StudioRules.MaxPlants,"自由区容量超限。");
            if(version==3)
            {
                if(plan.Residence)GardenStorage.CheckRoomInstalls(d,plan,defs);
                GardenStorage.Check(d,defs,upgradeLegacy:true);
            }
            return d;
        }
        public static void Save(DesignDocument d,SpatialPlan plan,Dictionary<string,ItemDefinition> defs,string path)
        {DesignStorage.WriteVerified(JsonUtility.ToJson(d,true),path,json=>Parse(json,plan,defs));}
        public static DesignDocument ImportV1(string json,SpatialPlan plan,Dictionary<string,ItemDefinition> defs)
        {
            var d=DesignStorage.Parse(json,defs);d.schemaVersion=2;d.sceneContentVersion=2;
            // A rigid translation retains the original arrangement; no V1 file is written.
            var offset=new Vector3(plan.freeFloor.center.x-5.60f,0,plan.freeFloor.center.y-.15f);
            foreach(var p in d.placedFurniture)p.position+=offset;
            foreach(var p in d.placedPlants.Where(p=>string.IsNullOrEmpty(p.parentFurnitureInstanceId)))
            {
                bool found=false;var size=defs[p.plantId].footprint;
                // Legacy courtyard pockets become portable vessels in the annex.
                for(float z=plan.freeFloor.yMin+.85f;z<plan.freeFloor.yMax && !found;z+=.6f)
                for(float x=plan.freeFloor.xMin+.85f;x<plan.freeFloor.xMax && !found;x+=.6f)
                {
                    var at=new Vector3(x,0,z);
                    if(!SpatialPlan.Fits(plan.freeFloor,at,size,0)||plan.NearDoor(at,size,0)||plan.FloorConflict(d,defs,p.plantId,at,0,p.instanceId)!=null)continue;
                    p.onFloor=true;p.position=at;p.socketId="";found=true;
                }
                Need(found,"旧方案缺少可用的独立种植位。");
            }
            return Parse(JsonUtility.ToJson(d),plan,defs);
        }
    }
}
