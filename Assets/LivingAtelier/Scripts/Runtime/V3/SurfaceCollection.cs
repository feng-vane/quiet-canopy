using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Atelier.V2
{
    [Serializable] public sealed class TopPatch {public float y;public Vector2[] outline;}
    [Serializable] public sealed class TopProfile
    {
        public string item;public TopPatch[] patches;public Vector3[] occupied;
        public Rect bounds;
        public bool Near(Vector3 p,float radius)=>p.x>=bounds.xMin-radius&&p.x<=bounds.xMax+radius&&p.z>=bounds.yMin-radius&&p.z<=bounds.yMax+radius;
        static float EdgeDistance(Vector2 p,Vector2 a,Vector2 b)
        {
            Vector2 d=b-a;float f=d.sqrMagnitude>0?Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude):0;
            return Vector2.Distance(p,a+d*f);
        }
        public bool Fits(Vector3 point,float radius)
        {
            var p=new Vector2(point.x,point.z);
            foreach(var patch in patches)
            {
                if(Mathf.Abs(point.y-patch.y)>.003f)continue;float distance=float.MaxValue;bool inside=false;
                for(int i=0,j=patch.outline.Length-1;i<patch.outline.Length;j=i++)
                {
                    var a=patch.outline[j];var b=patch.outline[i];distance=Mathf.Min(distance,EdgeDistance(p,a,b));
                    if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
                }
                if(inside&&distance>=radius+.003f)return true;
            }
            return false;
        }
    }
    [Serializable] public sealed class MountWall
    {
        public string id;public int room;public Vector3 center,normal;public float width,minY,maxY;
        public Vector3 Right=>Vector3.Cross(Vector3.up,normal);
        public float Angle=>Quaternion.LookRotation(normal).eulerAngles.y;
        public float U(Vector3 p)=>Vector3.Dot(p-center,Right);
        public Vector3 At(float offset,float y){var v=center+Right*offset+normal*.003f;v.y=y;return v;}
    }
    [Serializable] public sealed class RoomPiece
    {
        public string id,item,slot,wall;public int room;public Vector3 pos;public float yaw,age;
        public Vector2 coverSize;
    }
    [Serializable] public sealed class RoomObject
    {
        public string host,label;public GameObject model;public Vector2 center,size;public bool onBody;
        public bool Occupies(Vector3 p,float radius)
        {
            float x=Mathf.Max(0,Mathf.Abs(p.x-center.x)-size.x*.5f);
            float z=Mathf.Max(0,Mathf.Abs(p.z-center.y)-size.y*.5f);
            return x*x+z*z<(radius+.005f)*(radius+.005f);
        }
    }
    [Serializable] public sealed class WallArt
    {
        public string wall,title;public float offset,height,width,spanY;
    }
    public sealed class SurfaceCollection : ScriptableObject
    {
        public const string Shelf="A01";
        public const int LayoutVersion=7;
        public SpatialPlan legacyPlan;
        public Material rugProjection;
        public static readonly Vector3 OriginalEndTable=new Vector3(-6.55f,0,-2.80f);
        public static bool OriginalTable(string item,string slot,Vector3 at,float yaw)=>item=="F02"&&slot=="L-table"&&
            Vector3.Distance(at,OriginalEndTable)<.025f&&Mathf.Abs(Mathf.DeltaAngle(yaw,0))<.15f;
        public static bool FormerTarget(string item,string slot,Vector3 at,float yaw)
        {
            if(OriginalTable(item,slot,at,yaw))return true;
            Vector3 old;float angle;
            if(slot=="S-shelf"&&item=="F11"){old=new Vector3(-4.28f,0,5.94f);angle=0;}
            else if(slot=="B-shelf"&&item=="H01"){old=new Vector3(7.68f,0,3.9f);angle=90;}
            else if(slot=="B-screen"&&item=="F04"){old=new Vector3(5.45f,0,.42f);angle=0;}
            else return false;
            return Vector3.Distance(at,old)<.025f&&Mathf.Abs(Mathf.DeltaAngle(yaw,angle))<.15f;
        }
        public TopProfile[] tops;public MountWall[] walls;public RoomPiece[] dressing;public RoomObject[] objects;public WallArt[] art;
        public TopProfile Top(string id)=>tops.FirstOrDefault(t=>t.item==id);
        public MountWall Wall(string id)=>string.IsNullOrEmpty(id)?null:walls.FirstOrDefault(w=>w.id==id);
        public RoomPiece Fixed(string id)=>dressing.FirstOrDefault(s=>s.id==id);
        public string DetailOwner(string slot)=>string.IsNullOrEmpty(slot)?null:dressing.FirstOrDefault(s=>s.slot==slot)?.id;
        public void AddDetails(GameObject root,string slot,string item)
        {
            string owner=DetailOwner(slot);if(owner==null)return;
            foreach(var detail in objects.Where(o=>o.host==owner&&o.model))
            {
                var obj=DesignView.Spawn(detail.model,root.transform);obj.name=detail.label;
                obj.transform.localPosition=new Vector3(detail.center.x,detail.onBody?0:Top(item).patches[0].y,detail.center.y);
            }
        }
        public static float Radius(ItemDefinition plant)=>.345f*.66f*BotanicalCycle.Pot(plant);
        public static Vector3 World(Piece p,Vector3 local)=>p.position+Quaternion.Euler(0,p.rotationY,0)*local;
        public static Vector3 Local(Piece p,Vector3 at)=>Quaternion.Euler(0,-p.rotationY,0)*(at-p.position);
        public int Room(SpatialPlan plan,Piece host)=>Wall(host.wallId)?.room??plan.RoomAt(host.position);
        public string Landing(DesignDocument doc,Dictionary<string,ItemDefinition> defs,Piece host,ItemDefinition plant,Vector3 local,string moving)
        {
            var surface=Top(host.itemId);float radius=Radius(plant);
            if(surface==null||!surface.Fits(local,radius))
                return host.itemId=="X03"?"The pot overlaps the table edge or planting gap. Move it onto a solid surface.":host.itemId==Shelf?"This shelf section is too narrow. Move to a wider part.":"The pot extends beyond the surface. Move it inward.";
            foreach(var occupied in surface.occupied)
                if(Vector2.Distance(new Vector2(local.x,local.z),new Vector2(occupied.x,occupied.z))<radius+occupied.y+.008f)return "Cups occupy this spot. Choose another position.";
            string owner=DetailOwner(host.VisualSlot);
            if(owner!=null)foreach(var o in objects)
                if(o.host==owner&&!o.onBody&&o.Occupies(local,radius))return "This spot is occupied. Leave space to use the object.";
            foreach(var p in doc.placedPlants)
                if(p.onSurface&&p.parentFurnitureInstanceId==host.instanceId&&p.instanceId!=moving&&
                    Vector2.Distance(SpatialPlan.XZ(local),SpatialPlan.XZ(p.position))<radius+Radius(defs[p.plantId])+.014f)return "Another pot is here. Leave space between their bases.";
            if(!string.IsNullOrEmpty(host.wallId))
            {
                var center=World(host,local);var wall=Wall(host.wallId);
                float height=BotanicalCycle.Soil(plant)+plant.height;
                if(doc.placedFurniture.Any(q=>q.itemId==Shelf&&q.wallId==host.wallId&&q.position.y>center.y&&q.position.y-.22f<center.y+height&&
                    Mathf.Abs(wall.U(center)-wall.U(q.position))<.72f+radius))return "The shelf above is too low. Allow more plant clearance.";
            }
            return null;
        }
        public string MountError(DesignDocument doc,Dictionary<string,ItemDefinition> defs,MountWall wall,Vector3 p,string moving,string item=Shelf)
        {
            if(wall==null)return "Aim at a mountable solid wall, away from windows, doors and glass.";
            var mount=defs[item];float half=mount.footprint.x*.5f+.025f,low=p.y+mount.mountHeights.x,high=p.y+mount.mountHeights.y;
            if(Mathf.Abs(Vector3.Dot(p-wall.center,wall.normal)-.003f)>.017f||
                Mathf.Abs(wall.U(p))+half>wall.width*.5f-.04f)return "Not enough mounting width near this edge or opening.";
            if(low<Mathf.Max(.15f,wall.minY)||high>Mathf.Min(item==Shelf?2.26f:2.75f,wall.maxY))return "The mounting height is outside the usable wall.";
            if(art!=null)foreach(var frame in art)
                if(frame.wall==wall.id&&Mathf.Abs(wall.U(p)-frame.offset)<half+frame.width*.5f&&low<frame.height+frame.spanY*.5f&&high>frame.height-frame.spanY*.5f)
                    return "A wall piece is already here. Choose a clear section.";
            foreach(var q in doc.placedFurniture)
            {
                if(q.instanceId==moving)continue;
                var other=defs[q.itemId];
                if(q.wallId==wall.id&&Mathf.Abs(wall.U(p)-wall.U(q.position))<half+other.footprint.x*.5f+.015f)
                {
                    float otherLow=q.position.y+other.mountHeights.x,otherHigh=q.position.y+other.mountHeights.y;
                    if(low<otherHigh+.028f&&high>otherLow-.028f)return "Overlapping a wall piece or shelf. Move sideways or change height.";
                    if(item==Shelf&&q.itemId==Shelf)
                    {
                        string lower=p.y<q.position.y?moving:q.instanceId;float gap=p.y<q.position.y?otherLow-high:low-otherHigh;
                        foreach(var plant in doc.placedPlants.Where(v=>v.onSurface&&v.parentFurnitureInstanceId==lower))
                            if(gap<defs[plant.plantId].height+BotanicalCycle.Soil(defs[plant.plantId])+.02f)return "Overlapping a shelf plant. Allow more clearance.";
                    }
                }
                else if(string.IsNullOrEmpty(q.wallId)&&q.position.y+other.height>low&&
                    StudioRules.Overlap(SpatialPlan.XZ(p+wall.normal*(mount.footprint.y*.5f)-q.position),mount.footprint,wall.Angle,other.footprint,q.rotationY))
                    return "Furniture is in front of the wall. Leave room for mounting.";
            }
            return null;
        }
        // Previous editions wrote the showroom itself into the save. Keep user work and
        // inventories while removing only those automatic instances from the physical layout.
        public void InstallFixtures(DesignDocument doc,SpatialPlan plan)
        {
            foreach(var slot in plan.slots.Where(s=>s.installed))
            {
                if(doc.placedFurniture.Any(p=>p?.targetSlot==slot.id))continue;
                var wall=Wall(slot.wallId);
                var p=wall==null?null:doc.placedFurniture.Where(q=>q!=null&&q.itemId==slot.itemId&&q.wallId==slot.wallId&&string.IsNullOrEmpty(q.targetSlot)&&
                    Mathf.Abs(q.position.y-slot.position.y)<.25f&&Mathf.Abs(wall.U(q.position)-wall.U(slot.position))<.73f)
                    .OrderBy(q=>(q.position-slot.position).sqrMagnitude).FirstOrDefault();
                if(p==null)
                {
                    p=doc.reservedRoomPieces.FirstOrDefault(q=>q.targetSlot==slot.id);
                    if(p!=null)doc.reservedRoomPieces.Remove(p);
                    else p=new Piece{itemId=slot.itemId,instanceId="installed-"+slot.id};
                    doc.placedFurniture.Add(p);
                }
                p.targetSlot=slot.id;p.wallId=slot.wallId;p.position=slot.position;p.rotationY=slot.yaw;p.showroom=false;
            }
        }
        public void UpgradeShowroom(DesignDocument doc,SpatialPlan plan,Dictionary<string,ItemDefinition> defs)
        {
            if(doc.schemaVersion!=3||doc.roomLayout>=LayoutVersion)return;
            bool beforeFixedShelves=doc.roomLayout<6;
            if(beforeFixedShelves)
            {
                var oldGroups=new[]{new[]{"L-sofa","L-table","L-light","L-leaf"},new[]{"S-desk","S-chair","S-shelf","S-leaf"},new[]{"B-screen","B-shelf","B-seat","B-reed"}};
                if(doc.roomLayout==5)
                    oldGroups=Enumerable.Range(0,3).Select(room=>plan.slots.Where(s=>s.room==room&&s.id!="room-tv-shelf"&&s.id!="room-tv-flower").Select(s=>s.id)
                        .Concat(room==0?new[]{"room-living-chair"}:Array.Empty<string>()).ToArray()).ToArray();
                int open=doc.previouslyOpened;
                while(open>=0&&open<oldGroups.Length&&oldGroups[open].All(id=>SpatialPlan.Done(doc,id)))open++;
                doc.previouslyOpened=open;
                doc.reservedRoomPieces.RemoveAll(p=>p.targetSlot=="room-living-chair");
                doc.completedPortableTargets.RemoveAll(id=>id=="room-living-wall"||id=="L-leaf");
            }
            var retired=new HashSet<string>();
            foreach(var p in doc.placedFurniture.ToArray())
            {
                if(p==null)continue;
                if(p.targetSlot=="room-tv-shelf"&&p.itemId==Shelf)
                {
                    var front=plan.Slot(p.targetSlot);p.position=front.position;p.rotationY=front.yaw;
                }
                var preset=p.showroom?Fixed(p.instanceId):null;
                bool removed=p.itemId=="F02"&&p.targetSlot=="L-table"||p.itemId=="F01"&&(p.targetSlot=="room-living-chair"||p.showroom&&p.instanceId=="room-living-chair");
                if(removed||preset!=null&&preset.item==p.itemId)
                {
                    retired.Add(p.instanceId);doc.placedFurniture.Remove(p);
                    if(!removed){p.showroom=false;p.targetSlot=preset.slot;doc.reservedRoomPieces.Add(p);}
                }
                else if(FormerTarget(p.itemId,p.targetSlot,p.position,p.rotationY)&&plan.Slot(p.targetSlot) is TargetSlot newSlot)
                {p.position=newSlot.position;p.rotationY=newSlot.yaw;}
            }
            InstallFixtures(doc,plan);
            // A new fixed shelf can take the wall space used by an older custom hanging.
            // Keep that instance available from the existing library, including its finish.
            foreach(var fixture in doc.placedFurniture.Where(p=>p!=null&&!string.IsNullOrEmpty(p.wallId)&&plan.Slot(p.targetSlot)?.installed==true).ToArray())
            {
                var wall=Wall(fixture.wallId);
                foreach(var hanging in doc.placedFurniture.Where(p=>p!=null&&p.wallId==wall.id&&string.IsNullOrEmpty(p.targetSlot)).ToArray())
                {
                    var pair=new DesignDocument{placedPlants=doc.placedPlants};pair.placedFurniture.Add(hanging);
                    if(MountError(pair,defs,wall,fixture.position,fixture.instanceId)==null)continue;
                    doc.placedFurniture.Remove(hanging);retired.Add(hanging.instanceId);hanging.wallId=null;hanging.position=Vector3.zero;
                    doc.reservedRoomPieces.Add(hanging);
                }
            }
            var goal=plan.Slot("L-leaf");var rear=doc.placedFurniture.Single(p=>p.targetSlot==goal.parentSlot);
            var contact=Local(rear,goal.position);
            foreach(var p in doc.placedPlants.ToArray())
            {
                if(p==null)continue;
                bool wasFloor=p.targetSlot==goal.id&&p.onFloor;
                bool atRear=p.plantId==goal.itemId&&p.onSurface&&p.parentFurnitureInstanceId==rear.instanceId&&Vector3.Distance(p.position,contact)<.055f;
                if(beforeFixedShelves&&(wasFloor||atRear)&&!doc.placedPlants.Any(v=>v!=p&&v.targetSlot==goal.id)&&BotanicalCycle.Furthest(p.cultivation)>=defs[goal.itemId].botany.days-.000001&&Landing(doc,defs,rear,defs[goal.itemId],contact,p.instanceId)==null)
                {
                    p.targetSlot=goal.id;p.parentFurnitureInstanceId=rear.instanceId;p.socketId=null;p.onSurface=true;p.onFloor=false;p.position=contact;p.rotationY=Mathf.DeltaAngle(rear.rotationY,goal.yaw);
                    doc.completedPortableTargets.Add(goal.id);continue;
                }
                bool orphan=retired.Contains(p.parentFurnitureInstanceId)&&(doc.Piece(p.parentFurnitureInstanceId)==null||p.instanceId=="room-violet");
                if(wasFloor||orphan)
                {
                    p.targetSlot=null;p.parentFurnitureInstanceId=null;p.socketId=null;p.onSurface=false;p.onFloor=false;
                    p.position=Vector3.zero;doc.placedPlants.Remove(p);doc.reservedRoomPlants.Add(p);
                }
            }
            doc.surfaceEdition=true;doc.roomLayout=LayoutVersion;
        }
    }
}
