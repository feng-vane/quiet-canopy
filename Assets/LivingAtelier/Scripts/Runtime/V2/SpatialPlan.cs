using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Atelier.V2
{
    [Serializable] public sealed class StudyRoom
    {
        public string title,lesson;public Rect floor;public Vector3 doorway,entry;
    }
    [Serializable] public sealed class TargetSlot
    {
        public string id,itemId,parentSlot;public int room,socket;public Vector3 position;public float yaw;
        public float magnet=.85f,tolerance=.32f,angle=18;
        public GrowthStage plantStage;
        public string wallId;
        public bool onSupport,portable,installed;
        public float displayAge;
        public Vector2 coverSize;
    }
    public sealed partial class SpatialPlan : ScriptableObject
    {
        public StudyRoom[] rooms;public TargetSlot[] slots;public Rect freeFloor,gallery;
        public SurfaceCollection surfaces;
        public SpatialPlan previousCourse;
        public bool Residence=>previousCourse!=null;
        public bool ViewOnly(int room)=>Residence&&(room==0||room==1);
        public Vector3 freeEntry,freeDoor,arrival;
        public const float Reach=4.65f;
        public const int FloorLayer=10,PanelLayer=12;
        public static DesignDocument Empty()=>new DesignDocument{schemaVersion=2,sceneContentVersion=2};
        public static Vector2 XZ(Vector3 p)=>new Vector2(p.x,p.z);
        public static bool Inside(Rect r,Vector3 p)=>r.Contains(XZ(p));
        public TargetSlot Slot(string id)=>slots.FirstOrDefault(s=>s.id==id);
        public static bool Occupied(DesignDocument d,string id)=>d.placedFurniture.Exists(p=>p.targetSlot==id)||d.placedPlants.Exists(p=>p.targetSlot==id);
        public static bool Done(DesignDocument d,string id) =>
            Occupied(d,id)||d.completedPortableTargets?.Contains(id)==true;
        public bool NeedsPlacement(DesignDocument doc,TargetSlot slot)=>!Done(doc,slot.id)||
            (!string.IsNullOrEmpty(slot.wallId)&&!Occupied(doc,slot.id)&&slots.Any(p=>p.onSupport&&p.parentSlot==slot.id&&!Done(doc,p.id)));
        public int Count(DesignDocument d,int room)=>slots.Count(s=>s.room==room&&!s.installed&&Done(d,s.id));
        public int Required(int room)=>slots.Count(s=>s.room==room&&!s.installed);
        public int Unlocked(DesignDocument d)
        {int start=surfaces?Mathf.Clamp(d.previouslyOpened,0,rooms.Length):0;if(Residence)start=Mathf.Max(2,start);
            for(int r=start;r<rooms.Length;r++)if(Count(d,r)<Required(r))return r;return rooms.Length;}
        public TargetSlot NearestTarget(DesignDocument state,int room,string item,Vector3 at)
        {
            var nearby=slots.Where(s=>s.room==room&&!s.installed&&!Done(state,s.id)&&Vector3.Distance(s.position,at)<=s.magnet);
            return nearby.OrderByDescending(s=>s.itemId==item).ThenBy(s=>Vector3.SqrMagnitude(s.position-at)).FirstOrDefault();
        }
        public Vector2 Size(ItemDefinition item,string slot)
        {
            var s=item.floorCover?Slot(slot):null;
            return s!=null&&s.coverSize.x>0?s.coverSize:item.footprint;
        }
        public bool CanPick(string slot)=>string.IsNullOrEmpty(slot)||Slot(slot)?.portable==true;
        public int RoomAt(Vector3 p)
        {for(int i=0;i<rooms.Length;i++)if(Inside(rooms[i].floor,p))return i;return -1;}
        public bool FreePiece(Piece p)=>string.IsNullOrEmpty(p.targetSlot)&&!p.showroom&&(!surfaces||(Residence?surfaces.Room(this,p):surfaces.Wall(p.wallId)?.room??-1)<0);
        public bool FreePlant(Plant p,DesignDocument d)
        {
            if(!string.IsNullOrEmpty(p.targetSlot))return false;
            if(Residence)return p.onFloor?RoomAt(p.position)<0:d.Piece(p.parentFurnitureInstanceId) is Piece holder&&FreePiece(holder);
            var host=d.Piece(p.parentFurnitureInstanceId);
            return !p.onSurface||!surfaces||host==null||surfaces.Room(this,host)<0;
        }
        public static bool Fits(Rect area,Vector3 p,Vector2 size,float yaw,float margin=.04f)
        {
            float a=yaw*Mathf.Deg2Rad,c=Mathf.Abs(Mathf.Cos(a)),s=Mathf.Abs(Mathf.Sin(a));
            float x=(size.x*c+size.y*s)*.5f+margin,z=(size.y*c+size.x*s)*.5f+margin;
            return p.x-x>=area.xMin && p.x+x<=area.xMax && p.z-z>=area.yMin && p.z+z<=area.yMax;
        }
        public static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        public static bool Finite(Vector3 p)=>Finite(p.x)&&Finite(p.y)&&Finite(p.z);
        public bool NearDoor(Vector3 p,Vector2 size,float yaw)
        {
            Vector3 delta=p-freeDoor;
            return StudioRules.Overlap(XZ(delta),size,yaw,new Vector2(2.35f,2.55f),0);
        }
        public float LightAt(Vector3 point)
        {
            if(Inside(freeFloor,point))
            {
                // Long-term design bands run from the sunny outer window towards the internal door.
                float fromWindow=freeFloor.xMax-point.x;
                return fromWindow<3.65f?.85f:fromWindow<7f?.55f:.25f;
            }
            if(Inside(gallery,point))return .55f;
            if(RoomAt(point)==2 && point.x<=5.15f)return .85f; // Court-facing side of the living partition.
            float fromSideWindow=8.9f-Mathf.Abs(point.x);
            return fromSideWindow<2.4f?.85f:fromSideWindow<4.9f?.55f:.25f;
        }
        public float PlantLight(Plant p,DesignDocument d,Dictionary<string,ItemDefinition> defs)
        {
            if(p.onFloor)return LightAt(p.position);
            var parent=d.Piece(p.parentFurnitureInstanceId);
            if(p.onSurface&&parent!=null)return LightAt(SurfaceCollection.World(parent,p.position));
            if(parent==null)return StudioRules.Zone(StudioRules.Court[p.socketId]);
            StudioRules.SocketIndex(p.socketId,out int i);
            return StudioRules.Effective(LightAt(StudioRules.Socket(parent,defs[parent.itemId],i)),parent.itemId=="F04",parent.screenOpenness);
        }
        public string CanopyConflict(DesignDocument d,Dictionary<string,ItemDefinition> defs,Plant plant,Piece parent,Vector3 position,float rotation)
        {
            if(plant.onSurface)return surfaces?surfaces.Landing(d,defs,parent,defs[plant.plantId],plant.position,plant.instanceId):"A supporting surface is missing.";
            StudioRules.SocketIndex(plant.socketId,out int index);
            var root=position+Quaternion.Euler(0,rotation,0)*defs[parent.itemId].sockets[index];
            var size=defs[plant.plantId].footprint;float leafYaw=rotation+plant.rotationY;int room=RoomAt(position);
            var area=room>=0?rooms[room].floor:freeFloor;
            if(!Fits(area,root,size,leafYaw) || room<0 && NearDoor(root,size,leafYaw))return "The mature canopy would cross the boundary or block the entrance.";
            foreach(var other in d.placedFurniture)
            {
                if(other.instanceId==parent.instanceId || defs[other.itemId].height<root.y-.05f)continue;
                if(StudioRules.Overlap(XZ(root-other.position),size,leafYaw,defs[other.itemId].footprint,other.rotationY))return "The plant canopy overlaps nearby furniture.";
            }
            foreach(var other in d.placedPlants)
            {
                if(other.instanceId==plant.instanceId)continue;
                Vector3 at=other.position;float facing=other.rotationY;
                if(!other.onFloor)
                {
                    var host=d.Piece(other.parentFurnitureInstanceId);if(host==null)continue;
                    bool same=host.instanceId==parent.instanceId;facing=same?rotation:host.rotationY;
                    Vector3 offset;
                    if(other.onSurface)offset=other.position;
                    else{if(!StudioRules.SocketIndex(other.socketId,out int i)||i>=defs[host.itemId].sockets.Length)continue;offset=defs[host.itemId].sockets[i];}
                    at=(same?position:host.position)+Quaternion.Euler(0,facing,0)*offset;facing+=other.rotationY;
                }
                float top=at.y+defs[other.plantId].height+(other.onFloor?.364f:0);
                if(top<root.y-.05f || at.y>root.y+defs[plant.plantId].height)continue;
                if(StudioRules.Overlap(XZ(root-at),size,leafYaw,defs[other.plantId].footprint,facing))return "The mature canopies of these plants overlap.";
            }
            return null;
        }
        public string FloorConflict(DesignDocument d,Dictionary<string,ItemDefinition> defs,string item,Vector3 p,float yaw,string moving,string slot=null)
        {
            var size=Size(defs[item],slot);
            foreach(var piece in d.placedFurniture)
                if(piece.instanceId!=moving && defs[item].floorCover==defs[piece.itemId].floorCover && (string.IsNullOrEmpty(piece.wallId)||p.y+defs[item].height>=piece.position.y+defs[piece.itemId].mountHeights.x) &&
                    StudioRules.Overlap(XZ(p-(string.IsNullOrEmpty(piece.wallId)?piece.position:SurfaceCollection.World(piece,new Vector3(0,0,defs[piece.itemId].footprint.y*.5f)))),size,yaw,Size(defs[piece.itemId],piece.VisualSlot),piece.rotationY))return "Overlapping existing furniture.";
            if(defs[item].floorCover)return null;
            foreach(var plant in d.placedPlants)
                if(plant.onFloor && plant.instanceId!=moving && StudioRules.Overlap(XZ(p-plant.position),size,yaw,defs[plant.plantId].footprint,plant.rotationY))return "Overlapping an existing plant.";
            float top=defs[item].height+(defs[item].IsPlant?.364f:0);
            foreach(var plant in d.placedPlants)
            {
                if(plant.onFloor || plant.instanceId==moving || plant.parentFurnitureInstanceId==moving)continue;
                var host=d.Piece(plant.parentFurnitureInstanceId);
                if(host==null)continue;
                Vector3 at;
                if(plant.onSurface)at=SurfaceCollection.World(host,plant.position);
                else{if(!StudioRules.SocketIndex(plant.socketId,out int i)||i>=defs[host.itemId].sockets.Length)continue;at=StudioRules.Socket(host,defs[host.itemId],i);}
                if(top>=at.y-.05f && StudioRules.Overlap(XZ(p-at),size,yaw,defs[plant.plantId].footprint,host.rotationY+plant.rotationY))return "Leave canopy space for the attached plants.";
            }
            return null;
        }
    }
}
