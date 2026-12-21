using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Atelier.V2
{
    public sealed partial class SpatialPlan
    {
        public string PracticeFloorError(Vector3 position,Vector2 size,float yaw,bool rug)
        {
            if(!Fits(rooms[2].floor,position,size,yaw))return "The furniture extends beyond the Family Room.";
            if(!rug&&StudioRules.Overlap(XZ(position)-new Vector2(3.56f,.62f),size,yaw,new Vector2(1.58f,11.9f),0))
                return "Keep the main path from the entrance to the reading nook clear.";
            return null;
        }
        public void PrepareResidence(DesignDocument doc,Dictionary<string,ItemDefinition> defs,bool includePractice=false)
        {
            if(!Residence||doc.residencePrepared)return;
            doc.previouslyOpened=previousCourse.Unlocked(doc);
            // Return earlier room work to the library. Keep the workshop, plant histories and object IDs.
            bool InOldRoom(Piece p)=>!string.IsNullOrEmpty(p.targetSlot)||surfaces.Room(this,p)>=0;
            foreach(var plant in doc.placedPlants.ToArray())
            {
                var host=doc.Piece(plant.parentFurnitureInstanceId);
                if(string.IsNullOrEmpty(plant.targetSlot)&&(host==null?!plant.onFloor||RoomAt(plant.position)<0:!InOldRoom(host)))continue;
                doc.placedPlants.Remove(plant);doc.reservedRoomPlants.Add(plant);
                plant.targetSlot=plant.parentFurnitureInstanceId=plant.socketId=null;
                plant.onFloor=plant.onSurface=false;plant.position=Vector3.zero;
            }
            foreach(var p in doc.placedFurniture.Where(InOldRoom).ToArray())
            {
                doc.placedFurniture.Remove(p);
                if(previousCourse.Slot(p.targetSlot)?.installed!=true)doc.reservedRoomPieces.Add(p);
            }
            foreach(var p in doc.reservedRoomPieces){p.targetSlot=p.wallId=null;p.showroom=false;}
            doc.completedPortableTargets.Clear();doc.surfaceGuideSeen=doc.surfaceLessonDone=false;
            if(doc.garden.dock>=0)doc.garden.clockUnlocked=true;
            if(doc.garden.specimens.Any(c=>c.availableUtc>0)||doc.reservedRoomPlants.Concat(doc.placedPlants).Any(p=>p.cultivation?.availableUtc>0)||
                doc.reservedRoomPieces.Concat(doc.placedFurniture).Any(p=>p.cultivation?.availableUtc>0))doc.garden.canUnlocked=true;
            var ids=new HashSet<string>(doc.placedFurniture.Concat(doc.reservedRoomPieces).Select(p=>p.instanceId)
                .Concat(doc.placedPlants.Concat(doc.reservedRoomPlants).Select(p=>p.instanceId)));
            string Id(string slot){string id="home-"+slot;while(!ids.Add(id))id=Guid.NewGuid().ToString("N");return id;}
            var hosts=new Dictionary<string,Piece>();
            foreach(var s in slots.Where(s=>(includePractice||ViewOnly(s.room))&&!defs[s.itemId].IsPlant))
            {
                var item=defs[s.itemId];
                var p=new Piece{instanceId=Id(s.id),itemId=s.itemId,targetSlot=s.id,
                    designSlot=s.id,position=s.position,rotationY=s.yaw,wallId=s.wallId};
                if(item.HasCultivation)p.cultivation=new Cultivation{studied=true,age=item.botany.days,furthestAge=item.botany.days};
                doc.placedFurniture.Add(p);hosts.Add(s.id,p);
            }
            foreach(var s in slots.Where(s=>(includePractice||ViewOnly(s.room))&&defs[s.itemId].IsPlant))
            {
                var host=s.onSupport?hosts[s.parentSlot]:null;int days=defs[s.itemId].botany.days;
                doc.placedPlants.Add(new Plant{instanceId=Id(s.id),plantId=s.itemId,targetSlot=s.id,stage=GrowthStage.Mature,
                    cultivation=new Cultivation{studied=true,age=days,furthestAge=days},onFloor=host==null,onSurface=host!=null,
                    parentFurnitureInstanceId=host?.instanceId,position=host==null?s.position:SurfaceCollection.Local(host,s.position),
                    rotationY=host==null?s.yaw:Mathf.DeltaAngle(host.rotationY,s.yaw)});
            }
            doc.residencePrepared=true;
        }
        public static string Observation(string slot)
        {
            switch(slot)
            {
                case "S-desk":return "The desk receives light from the side window. The chair faces the desktop, leaving a clear route between its back and the entrance.";
                case "room-study-side":return "The low side table sits within reach of the lounge chair. Both fit on the rug, leaving the doorway clear.";
                case "room-study-wall":case "room-study-plant":return "The wall shelf raises the spider plant to eye level. Trailing leaves create a second layer above the chair while keeping the floor clear.";
                default:return null;
            }
        }
    }
}
