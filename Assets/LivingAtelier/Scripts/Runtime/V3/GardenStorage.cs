using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace Atelier.V2
{
    public static class GardenStorage
    {
        public static string PathFor(bool verify)=>Path.Combine(Application.persistentDataPath,verify?"Verification/V3":"Designs","atelier-v3.json");
        public static DesignDocument Empty()=>new DesignDocument{schemaVersion=3,sceneContentVersion=3,surfaceEdition=true,roomLayout=SurfaceCollection.LayoutVersion,garden=new GardenJournal{fullCycleWatering=true,matureRoomInstalls=true}};
        internal static void CheckRoomInstalls(DesignDocument doc,SpatialPlan plan,Dictionary<string,ItemDefinition> defs)
        {
            bool NeverMature(string id,Cultivation growth)=>defs.TryGetValue(id,out var item)&&item.HasCultivation&&
                BotanicalCycle.Furthest(growth)<item.botany.days-.000001;
            var hosts=doc.placedFurniture.Where(p=>plan.surfaces.Room(plan,p)==2&&NeverMature(p.itemId,p.cultivation)).ToArray();
            var plants=doc.placedPlants.Where(p=>{
                var host=doc.Piece(p.parentFurnitureInstanceId);
                return hosts.Contains(host)||(host!=null?plan.surfaces.Room(plan,host):plan.RoomAt(p.position))==2&&NeverMature(p.plantId,p.cultivation);
            }).ToArray();
            if((hosts.Length>0||plants.Length>0)&&doc.garden.matureRoomInstalls)
                throw new InvalidDataException("样板房的花叶需要完全成熟后才能安装。");
            foreach(var p in plants)
            {
                doc.completedPortableTargets.Remove(p.targetSlot);doc.placedPlants.Remove(p);doc.reservedRoomPlants.Add(p);
                p.targetSlot=p.parentFurnitureInstanceId=p.socketId=null;p.onFloor=p.onSurface=false;p.position=UnityEngine.Vector3.zero;
            }
            foreach(var p in hosts)
            {
                doc.completedPortableTargets.Remove(p.VisualSlot);doc.placedFurniture.Remove(p);doc.reservedRoomPieces.Add(p);
                p.targetSlot=p.designSlot=p.wallId=null;p.position=UnityEngine.Vector3.zero;
            }
            doc.garden.matureRoomInstalls=true;
        }
        public static void Check(DesignDocument d,Dictionary<string,ItemDefinition> defs,bool upgradeLegacy=false)
        {
            var g=d.garden;
            if(g==null||g.specimens==null||g.dock< -1||g.dock>CareStation.FurnitureDockId||!BotanicalCycle.Valid(g.days,100000000)||!BotanicalCycle.Valid(g.lightOrigin,g.days))
                throw new InvalidDataException("园艺日或时间座记录无效。");
            var seen=new HashSet<string>();
            void CheckCare(Cultivation c,int days)
            {
                BotanicalCycle.Validate(c,days);
                if(g.fullCycleWatering)return;
                if(c.moisture>1)throw new InvalidDataException("旧版单次浇水记录超过一个园艺日。");
                if(upgradeLegacy && days>1 && c.studied && !BotanicalCycle.WateredToMaturity(c,days) &&
                    (c.availableUtc>0||c.moisture>0||BotanicalCycle.Furthest(c)>0))
                    c.moisture=days-BotanicalCycle.Furthest(c);
            }
            foreach(var a in g.specimens)
            {
                if(a==null||string.IsNullOrEmpty(a.id)||!seen.Add(a.id)||!defs.TryGetValue(a.id,out var item)||!item.HasCultivation||item.botany.days<1)
                    throw new InvalidDataException("植物馆藏编号无效。");
                CheckCare(a,item.botany.days);
                if(a.collectedMature&&BotanicalCycle.Furthest(a)<item.botany.days-.000001)
                    throw new InvalidDataException("成熟收藏缺少对应的生长记录。");
            }
            foreach(var id in d.selectedCatalogIds.Where(id=>defs[id].IsPlant))
            {
                var record=g.Find(id);
                if(BotanicalCycle.Furthest(record)<defs[id].botany.days-.000001&&g.WorkshopSample(id,true)==null)throw new InvalidDataException("收藏缺少对应成年展样。");
            }
            seen.Clear();g.workshopSamples??=new List<Accession>();
            foreach(var sample in g.workshopSamples)
            {
                if(sample==null||string.IsNullOrEmpty(sample.id)||!defs.TryGetValue(sample.id,out var item)||!item.HasCultivation||
                    !seen.Add(sample.id+"/"+sample.collectedMature))throw new InvalidDataException("创造空间样本记录无效。");
                CheckCare(sample,item.botany.days);
                if(sample.collectedMature!=(BotanicalCycle.Stage(sample,item.botany.days)==GrowthStage.Mature))
                    throw new InvalidDataException("续养样本与成熟收藏的阶段不符。");
            }
            foreach(var piece in d.placedFurniture.Concat(d.reservedRoomPieces))
                if(defs[piece.itemId].fusion!=FusionForm.None)CheckCare(piece.cultivation,defs[piece.itemId].botany.days);
            foreach(var p in d.placedPlants.Concat(d.reservedRoomPlants))
            {
                var days=defs[p.plantId].botany.days;CheckCare(p.cultivation,days);
                var stage=BotanicalCycle.Stage(p.cultivation,days);
                if(upgradeLegacy&&p.stage==GrowthStage.Seedling&&stage==GrowthStage.Developing&&p.cultivation.age<days*.5)p.stage=stage;
                if(stage!=p.stage || !string.IsNullOrEmpty(p.targetSlot) && BotanicalCycle.Furthest(p.cultivation)<days-.000001)
                    throw new InvalidDataException("植物阶段与目标记录不符。");
            }
            if(upgradeLegacy)
            {
                g.fullCycleWatering=true;
                if(g.dock>=0)g.clockUnlocked=true;
                if(g.dock==0)g.dock=-1;
            }
        }
        public static DesignDocument Upgrade(DesignDocument old,SpatialAtelier app)
        {
            var d=old.Copy();d.schemaVersion=d.sceneContentVersion=3;d.garden=new GardenJournal{fullCycleWatering=true};
            foreach(var id in d.selectedCatalogIds.Where(id=>app.Catalog[id].IsPlant))
                d.garden.Study(id).age=app.Catalog[id].botany.days;
            foreach(var p in d.placedPlants)
            {
                var days=app.Catalog[p.plantId].botany.days;
                if(!string.IsNullOrEmpty(p.targetSlot)){p.stage=GrowthStage.Mature;d.garden.Study(p.plantId).age=days;}
                double age=days*(int)p.stage*.5;
                p.cultivation=new Cultivation{studied=true,age=age,moisture=p.wateredSinceLastGrowth||age>0?days-age:0};
                p.wateredSinceLastGrowth=false;
            }
            return SpatialStorage.Parse(JsonUtility.ToJson(d),app.plan,app.Catalog);
        }
        public static DesignDocument Import(SpatialAtelier app)
        {
            var oldPath=SpatialStorage.PathFor(app.TestRun);
            var defs=app.nursery.legacyItems.ToDictionary(i=>i.id);
            string v1Path=app.TestRun?Path.Combine(Application.persistentDataPath,"Verification","atelier.json"):DesignStorage.SavePath;
            var d=File.Exists(oldPath)?SpatialStorage.Parse(File.ReadAllText(oldPath),app.plan,defs):
                SpatialStorage.ImportV1(File.ReadAllText(v1Path),app.plan,defs);
            return Upgrade(d,app);
        }
    }
}
