using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Atelier.V2
{
    public sealed partial class SpatialDrag
    {
        bool surfaceMode,onTop,retryClick;
        string wallId;
        Vector3 surfaceLocal;
        GameObject guide;
        int guideRoom=-1;
        float lessonUntil;
        public bool GuideVisible=>guide&&guide.activeSelf;
        bool CanArrangeFreely(int room)
        {
            var plan=app.plan;if(!plan.Residence||room!=2)return false;
            if(plan.Count(app.State,room)==plan.Required(room))return true;
            var plant=app.State.Plant(moving);var host=app.State.Piece(moving)??app.State.Piece(plant?.parentFurnitureInstanceId);
            return host!=null?plan.surfaces.Room(plan,host)==room:plant!=null&&plant.onFloor&&plan.RoomAt(plant.position)==room;
        }
        string Access(int room,bool furniture=false)
        {
            var plan=app.plan;var viewer=app.visitor.transform.position;
            if(room>=0)
            {
                if(plan.ViewOnly(room))return "This room is for viewing. Use the Family Room or Creative Studio.";
                if(plan.RoomAt(viewer)!=room)return "Step inside this sample room to place items.";
                if(plan.Unlocked(app.State)<room)return "Complete the previous practice room first.";
                return null;
            }
            if(!SpatialPlan.Inside(plan.freeFloor,viewer))return "Step inside the Creative Studio or a sample room to place items.";
            if(plan.Unlocked(app.State)<3)return "Finish all three rooms to unlock the Creative Studio.";
            if(furniture)
            {
                var p=app.State.Piece(moving);
                if((p==null||!plan.FreePiece(p))&&app.FreePieces>=StudioRules.MaxPieces)return "Creative Studio limit: 14 furniture pieces";
            }
            else
            {
                var p=app.State.Plant(moving);
                if((p==null||!plan.FreePlant(p,app.State))&&app.FreePlants>=StudioRules.MaxPlants)return "Creative Studio limit: 8 plants";
            }
            return null;
        }
        void Mount(Ray ray,RaycastHit hit)
        {
            surfaceMode=true;var profiles=app.plan.surfaces;
            var e=hit.collider?hit.collider.GetComponentInParent<Exhibit>():null;
            var piece=e?app.State.Piece(e.instanceId)??app.State.Piece(app.State.Plant(e.instanceId)?.parentFurnitureInstanceId):null;
            var wall=profiles.Wall(piece?.wallId);
            if(wall==null&&hit.collider)
                wall=profiles.walls.Where(w=>Vector3.Dot(hit.normal,w.normal)>.93f&&Mathf.Abs(Vector3.Dot(hit.point-w.center,w.normal))<.035f&&
                    Mathf.Abs(w.U(hit.point))<w.width*.5f+.04f).OrderBy(w=>Mathf.Abs(Vector3.Dot(hit.point-w.center,w.normal))).FirstOrDefault();
            if(wall==null)
            {
                if(hit.collider)destination=hit.point;
                Feedback="Aim at a solid wall, away from glass, doors and openings.";return;
            }
            var face=new Plane(wall.normal,wall.center);
            if(!face.Raycast(ray,out float distance)||distance>SpatialPlan.Reach){Feedback="Move closer to the wall before mounting.";return;}
            var at=ray.GetPoint(distance);destination=wall.At(wall.U(at),at.y);wallId=wall.id;yaw=wall.Angle;
            string reason=Access(wall.room,true);
            if(reason==null&&wall.room>=0&&!CanArrangeFreely(wall.room))
            {
                var target=app.plan.slots.FirstOrDefault(s=>!s.installed&&s.wallId==wall.id&&s.itemId==def.id&&app.plan.NeedsPlacement(app.State,s)&&Vector3.Distance(s.position,destination)<=s.magnet);
                if(target!=null)
                {
                    candidate=target;
                    if(Vector3.Distance(destination,target.position)>target.tolerance)reason="Move closer to the matching wall outline.";
                    else destination=target.position;
                }
                else if(app.plan.Residence)reason="Aim at the matching shelf outline in the Family Room.";
                else if(def.id=="F14")reason="Aim at the TV outline facing the Living Room sofa.";
            }
            reason=reason??profiles.MountError(app.State,app.Catalog,wall,destination,moving,def.id);
            valid=reason==null;Feedback=reason??(def.id==SurfaceCollection.Shelf?"Shelf aligned · Release to mount":"Wall aligned · Release to hang");
        }
        bool Surface(Ray ray,RaycastHit hit)
        {
            var profiles=app.plan.surfaces;var front=hit.collider?hit.collider.GetComponentInParent<Exhibit>():null;
            var frontPlant=front?app.State.Plant(front.instanceId):null;
            var frontId=frontPlant!=null?(frontPlant.onSurface?frontPlant.parentFurnitureInstanceId:null):front?.instanceId;
            float radius=SurfaceCollection.Radius(def),best=SpatialPlan.Reach+.001f;
            Piece chosen=null;Vector3 point=Vector3.zero;
            foreach(var host in app.State.placedFurniture)
            {
                var top=profiles.Top(host.itemId);if(top==null)continue;
                float y=host.position.y+top.patches[0].y;
                if(Mathf.Abs(ray.direction.y)<.002f||ray.direction.y>0&&host.itemId!=SurfaceCollection.Shelf)continue;
                float along=(y-ray.origin.y)/ray.direction.y;
                if(along<=0||along>=best||along>SpatialPlan.Reach)continue;
                if(hit.collider&&hit.distance+.012f<along&&frontId!=host.instanceId)continue;
                var local=SurfaceCollection.Local(host,ray.GetPoint(along));
                if(!top.Near(local,radius))continue;
                chosen=host;point=local;best=along;
            }
            if(chosen==null)
            {
                // A rim, fascia or a pot can stop the ray before the top. Keep feedback on that host.
                chosen=app.State.Piece(frontId);var top=chosen==null?null:profiles.Top(chosen.itemId);
                if(top==null)
                {
                    var missing=app.plan.slots.FirstOrDefault(s=>s.onSupport&&s.itemId==def.id&&s.room==app.plan.RoomAt(ray.origin)&&
                        !SpatialPlan.Occupied(app.State,s.parentSlot)&&!SpatialPlan.Done(app.State,s.id)&&NearGhost(s.position,ray,hit));
                    if(missing==null)return false;
                    surfaceMode=true;destination=missing.position;Feedback="Install this shelf first, then place the pot on it.";return true;
                }
                point=SurfaceCollection.Local(chosen,hit.point);point.y=top.patches[0].y;
            }
            surfaceMode=onTop=true;parentId=chosen.instanceId;surfaceLocal=point;destination=SurfaceCollection.World(chosen,point);
            string reason=Access(profiles.Room(app.plan,chosen));
            var target=app.plan.slots.FirstOrDefault(s=>!s.installed&&s.onSupport&&s.itemId==def.id&&s.parentSlot==chosen.targetSlot&&!SpatialPlan.Done(app.State,s.id)&&Vector3.Distance(s.position,destination)<=s.tolerance);
            if(reason==null&&target!=null)
            {
                if((int)carriedStage<(int)target.plantStage)reason="This plant outline needs a mature specimen.";
                else{candidate=target;destination=target.position;point=surfaceLocal=SurfaceCollection.Local(chosen,destination);}
            }
            if(reason==null&&frontPlant!=null&&frontPlant.onSurface&&frontPlant.parentFurnitureInstanceId==chosen.instanceId&&frontPlant.instanceId!=moving)
                reason="A pot is already here. Choose another position.";
            reason=reason??profiles.Landing(app.State,app.Catalog,chosen,def,point,moving);
            valid=reason==null;Feedback=reason??"Base aligned · Scroll to rotate; Release to place";
            return true;
        }
        static bool NearGhost(Vector3 foot,Ray ray,RaycastHit hit)
        {
            float along=Vector3.Dot(foot-ray.origin,ray.direction);
            return along>0&&along<=SpatialPlan.Reach&&(!hit.collider||along<=hit.distance+.02f)&&Vector3.Distance(ray.GetPoint(along),foot)<.23f;
        }
        void StartSurfaceGuide()
        {
            int room=app.plan.RoomAt(app.visitor.transform.position);
            if(room<0||app.plan.ViewOnly(room)||app.State.surfaceLessonDone||room==0&&app.plan.slots.Any(s=>s.room==room&&s.itemId==def.id&&s.onSupport&&!SpatialPlan.Done(app.State,s.id)))return;
            if(!app.State.placedFurniture.Any(p=>app.plan.surfaces.Top(p.itemId)!=null&&app.plan.surfaces.Room(app.plan,p)==room))return;
            var surfaces=app.plan.surfaces;guideRoom=room;guide=new GameObject("摆放引导 · 承托面");
            foreach(var host in app.State.placedFurniture)
            {
                var top=surfaces.Top(host.itemId);
                if(top==null||surfaces.Room(app.plan,host)!=room)continue;
                foreach(var patch in top.patches)
                {
                    var loop=new GameObject("可承托边线");loop.transform.SetParent(guide.transform,false);
                    var line=loop.AddComponent<LineRenderer>();line.useWorldSpace=true;line.loop=true;
                    line.sharedMaterial=app.targetGlass;line.widthMultiplier=.009f;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;
                    line.positionCount=patch.outline.Length;
                    line.SetPositions(patch.outline.Select(p=>SurfaceCollection.World(host,new Vector3(p.x,patch.y+.004f,p.y))).ToArray());
                }
            }
            if(!app.State.surfaceGuideSeen){app.State.surfaceGuideSeen=true;lessonUntil=Time.unscaledTime+4;}
        }
        void UpdateSurfaceGuide()
        {
            if(!guide)return;
            bool visible=app.plan.RoomAt(app.visitor.transform.position)==guideRoom;guide.SetActive(visible);
            if(visible&&Time.unscaledTime<lessonUntil)Feedback="Try placing this plant on a shelf or tabletop. "+Feedback;
        }
        void StopSurfaceGuide(){if(guide)DesignView.Retire(guide);guide=null;guideRoom=-1;lessonUntil=0;retryClick=false;}
    }
}
