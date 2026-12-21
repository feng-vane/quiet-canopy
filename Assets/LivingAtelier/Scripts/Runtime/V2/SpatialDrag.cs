using System;
using System.Linq;
using UnityEngine;

namespace Atelier.V2
{
    public enum SpatialMode { Explore, Panel, CollectDrag, Depositing, Placement }
    public sealed partial class SpatialDrag
    {
        readonly SpatialAtelier app;
        GameObject ghost,container,original;Transform foliage;Vector3 foliageBase;
        ItemDefinition def;
        string moving,parentId,socket;
        float yaw,born,depositAt;
        Vector3 origin,destination,depositStart;
        TargetSlot candidate;
        bool attach,valid;
        GrowthStage carriedStage;
        Plant libraryPlant;
        Piece libraryWork;
        Cultivation collectedGrowth;
        bool workshopOnly;
        Material lastMat;
        public string Feedback{get;private set;}
        public bool Valid=>valid;
        public TargetSlot Candidate=>candidate;
        public Vector3 Position=>destination;
        public float Angle=>yaw;
        public bool HasGhost=>ghost;
        public string Item=>def?def.id:null;
        public SpatialDrag(SpatialAtelier owner){app=owner;}
        public void Collect(ItemDefinition item,Vector3 start)
        {
            if(app.nursery&&!app.nursery.ReadyToCollect(item)&&!app.nursery.CanTakeForWorkshop(item)){app.Say(NurseryGallery.GrowFirst);return;}
            app.Foley?.Contact(item,start,true);Clear();def=item;origin=start;born=Time.unscaledTime;
            float age=item.fusion==FusionForm.None?0:(float)(app.State.garden.Find(item.id)?.age??0)/item.botany.days;
            int stage=app.nursery&&item.IsPlant?app.nursery.StageOf(item.id):2;
            ghost=SpatialVisual.Copy(item,app.Catalog["F06"],false,out container,stage,age);
            ghost.transform.position=start;ghost.transform.localScale=Vector3.one*.35f;Style(app.validGlass,true);
            app.SetMode(SpatialMode.CollectDrag);app.Panel.Open(PanelPage.Receive,true);
        }
        void Style(Material m,bool collecting=false)
        {
            if(m==lastMat)return;
            SpatialVisual.Glass(ghost,m,def);
            if(collecting)HoloForeground.Assign(ghost.transform);
            lastMat=m;
        }
        public void CollectTick(Ray ray,HoloHit hit,bool release)
        {
            valid=hit && hit.key=="receive";var to=ray.GetPoint(Mathf.Max(.36f,Vector3.Distance(ray.origin,app.Panel.Anchor.position)*.74f));
            if(valid)to=Vector3.Lerp(to,hit.Point,.66f);
            float scale=.36f/Mathf.Max(.45f,Mathf.Max(def.height,def.footprint.x,def.footprint.y));
            ghost.transform.position=Vector3.Lerp(ghost.transform.position,to,1-Mathf.Exp(-18*Time.unscaledDeltaTime));
            ghost.transform.localScale=Vector3.one*scale;ghost.transform.rotation=Quaternion.Euler(0,app.eye.transform.eulerAngles.y+150,0);
            Style(valid?app.activeGlass:app.validGlass,true);Feedback=valid?
                (app.nursery&&app.nursery.CanTakeForWorkshop(def)?"Release to collect a growing sample · Creative Studio only":"Tray aligned · Release to collect"):"Keep holding left. Aim at the collection tray.";
            if(!release)return;
            if(!valid){app.Cancel("Released outside the tray. The copy was returned.");return;}
            depositStart=ghost.transform.position;destination=hit.Point;depositAt=Time.unscaledTime;app.SetMode(SpatialMode.Depositing);
        }
        public void DepositTick()
        {
            float t=Mathf.Clamp01((Time.unscaledTime-depositAt)/.23f);
            ghost.transform.position=Vector3.Lerp(depositStart,destination,Mathf.SmoothStep(0,1,t));
            float scale=.36f/Mathf.Max(.45f,Mathf.Max(def.height,def.footprint.x,def.footprint.y));
            ghost.transform.localScale=Vector3.one*Mathf.Lerp(scale,.012f,t);
            if(t<1)return;
            if(app.nursery&&!app.nursery.ReadyToCollect(def))
            {
                if(!app.nursery.CanTakeForWorkshop(def)){app.Cancel(NurseryGallery.GrowFirst);return;}
                var item=def;Clear();app.ClosePanel();
                app.Commit(s=>s.garden.StoreWorkshop(item.id,s.garden.Find(item.id)??new Cultivation(),false));
                app.Say(item.title+" added as a growing sample. Place it in the Creative Studio to keep growing.");return;
            }
            string id=def.id;bool has=app.State.selectedCatalogIds.Contains(id);
            bool certify=app.nursery&&def.HasCultivation&&!NurseryGallery.Earned(app.State,def);
            Clear();app.ClosePanel();
            if((!has||certify)&&!app.Commit(s=>{
                if(!s.selectedCatalogIds.Contains(id))s.selectedCatalogIds.Add(id);
                if(certify)s.garden.Find(id).collectedMature=true;
            }))return;
            if(!has||certify)app.Foley?.Play("page",app.eye.transform.position,.24f);
            app.Say(has&&!certify?"This exhibit is already in your collection.":app.Catalog[id].title+" added to your library.");
        }
        static bool Adult(Cultivation growth,ItemDefinition item)=>BotanicalCycle.Stage(growth,item.botany.days)==GrowthStage.Mature;
        internal Plant MatureReservePlant(ItemDefinition item)=>app.State.reservedRoomPlants.FirstOrDefault(p=>
            p.plantId==item.id&&p.stage==GrowthStage.Mature&&Adult(p.cultivation,item));
        internal Piece MatureReserveWork(ItemDefinition item)=>app.State.reservedRoomPieces.FirstOrDefault(p=>
            p.itemId==item.id&&string.IsNullOrEmpty(p.targetSlot)&&Adult(p.cultivation,item));
        internal Cultivation LibraryGrowth(ItemDefinition item,bool workshopSample=false)
        {
            if(!app.nursery||!item.HasCultivation)return null;
            if(workshopSample)return app.State.garden.WorkshopSample(item.id);
            var stored=item.IsPlant?MatureReservePlant(item)?.cultivation:MatureReserveWork(item)?.cultivation;
            if(stored!=null)return stored;
            var gallery=app.State.garden.Find(item.id);
            return app.nursery.ReadyToCollect(item)?gallery:app.State.garden.WorkshopSample(item.id,true)??gallery;
        }
        internal string LibraryRestriction(ItemDefinition item)
        {
            if(!app.nursery||!item.HasCultivation)return null;
            if(!NurseryGallery.Earned(app.State,item))return "Collect a fully mature specimen first.";
            if(app.nursery.ReadyToCollect(item)||app.State.garden.WorkshopSample(item.id,true)!=null||(item.IsPlant?MatureReservePlant(item)!=null:MatureReserveWork(item)!=null))return null;
            return "This specimen was rewound. Use the hourglass to grow it back to maturity.";
        }
        string RoomPlantRestriction(ItemDefinition item,Cultivation growth)
        {
            if(!Adult(growth,item))return "Sample rooms need mature specimens. Finish growing this one first.";
            return NurseryGallery.Earned(app.State,item)?null:"Collect a mature specimen of this type first.";
        }
        string RoomRestriction()
        {
            if(!app.nursery)return null;
            int room=candidate?.room??(onTop?app.plan.surfaces.Room(app.plan,app.State.Piece(parentId)):app.plan.RoomAt(destination));
            if(room<0)return null;
            if(workshopOnly)return "Growing samples belong in the Creative Studio. Sample rooms need mature collections.";
            if(app.plan.Residence&&def.wing==CatalogueWing.Hybrid&&!def.HasCultivation&&
                (moving==null||!app.State.placedPlants.Exists(p=>p.parentFurnitureInstanceId==moving)))
                return "This older planter has no plant. Add a collected mature plant in the Creative Studio first.";
            if(def.HasCultivation)
            {
                var growth=moving!=null?(def.IsPlant?app.State.Plant(moving)?.cultivation:app.State.Piece(moving)?.cultivation):
                    collectedGrowth;
                var reason=RoomPlantRestriction(def,growth);if(reason!=null)return reason;
            }
            if(moving!=null&&!def.IsPlant)
                foreach(var p in app.State.placedPlants)
                    if(p.parentFurnitureInstanceId==moving)
                    {
                        var reason=RoomPlantRestriction(app.Catalog[p.plantId],p.cultivation);if(reason!=null)return reason;
                    }
            return null;
        }
        public void BeginPlace(ItemDefinition item,string instance,Vector3 start,bool fromWorkshopSample=false)
        {
            if(app.LockedInstance(instance)){app.Say("This room is for viewing. Furnish the Family Room instead.");return;}
            var stock=fromWorkshopSample?app.State.garden.WorkshopSample(item.id):null;
            if(fromWorkshopSample&&(stock==null||app.plan.Unlocked(app.State)<3||app.plan.RoomAt(app.visitor.transform.position)>=0))
            {app.Say("Take growing samples into the Creative Studio. Sample rooms need mature collections.");return;}
            var restriction=instance==null&&!fromWorkshopSample?LibraryRestriction(item):null;
            if(restriction!=null){app.Say(restriction);return;}
            app.Foley?.Contact(item,start,true);Clear();def=item;moving=instance;original=app.View.Get(instance);
            workshopOnly=fromWorkshopSample;
            if(workshopOnly)collectedGrowth=stock.CopyGrowth();
            else if(instance==null&&app.nursery&&item.HasCultivation)
            {
                if(item.IsPlant)libraryPlant=MatureReservePlant(item);else libraryWork=MatureReserveWork(item);
                collectedGrowth=LibraryGrowth(item).CopyGrowth();
            }
            origin=start;born=Time.unscaledTime;
            if(original && !item.IsPlant)ghost=UnityEngine.Object.Instantiate(original);
            else
            {
                carriedStage=app.State.Plant(instance)?.stage??libraryPlant?.stage??(app.nursery&&item.IsPlant?
                    BotanicalCycle.Stage(collectedGrowth,item.botany.days):GrowthStage.Seedling);
                int stage=(int)carriedStage;
                float age=item.fusion==FusionForm.None?0:(float)(app.State.Piece(instance)?.cultivation?.age??collectedGrowth?.age??0)/item.botany.days;
                ghost=SpatialVisual.Copy(item,app.Catalog["F06"],item.IsPlant,out container,stage,age);
                if(container){foliage=ghost.transform.GetChild(0);foliageBase=foliage.localPosition-Vector3.up*BotanicalCycle.Soil(item);}
            }
            if(original)original.SetActive(false);
            var p=app.State.Piece(instance);var v=app.State.Plant(instance);
            yaw=p?.rotationY??(v!=null?v.rotationY+(app.State.Piece(v.parentFurnitureInstanceId)?.rotationY??0):0);ghost.transform.position=start;Style(app.validGlass);
            app.Panel.Close();app.SetMode(SpatialMode.Placement);
            if(app.plan.surfaces&&item.IsPlant)StartSurfaceGuide();
        }
        public void Rotate(float scroll)
        {
            if(Mathf.Abs(scroll)<.01f||def.wallMounted)return;
            int clicks=Mathf.Max(1,Mathf.RoundToInt(Mathf.Abs(scroll)/120f));
            yaw=Mathf.Repeat(yaw+Mathf.Sign(scroll)*15f*Mathf.Min(clicks,4),360);
        }
        bool FindSocket(Ray ray,float obstruction,Exhibit obstructed,out Piece best,out int index)
        {
            best=null;index=-1;float distance=.34f;
            foreach(var p in app.State.placedFurniture)
            {
                var host=app.Catalog[p.itemId];
                for(int i=0;i<host.sockets.Length;i++)
                {
                    Vector3 soil=StudioRules.Socket(p,host,i);float along=Vector3.Dot(soil-ray.origin,ray.direction);
                    if(along<=0 || along>SpatialPlan.Reach || (along>obstruction+.10f && (!obstructed||obstructed.instanceId!=p.instanceId)))continue;
                    float off=Vector3.Distance(soil,ray.GetPoint(along));
                    if(off<distance){distance=off;best=p;index=i;}
                }
            }
            return best!=null;
        }
        void Evaluate(Ray ray)
        {
            valid=false;candidate=null;parentId=null;socket=null;attach=false;surfaceMode=false;onTop=false;wallId=null;
            bool hit=Physics.Raycast(ray,out var h,SpatialPlan.Reach,1<<0|1<<8|1<<9|1<<SpatialPlan.FloorLayer,QueryTriggerInteraction.Ignore);
            bool floor=hit&&h.collider.gameObject.layer==SpatialPlan.FloorLayer&&h.normal.y>.82f;
            destination=floor?new Vector3(h.point.x,0,h.point.z):ray.GetPoint(hit?Mathf.Clamp(h.distance-.2f,.50f,2.5f):2.50f);
            // A rug can be laid after its furniture. Project through that room's placed
            // furniture only, never through a wall or an unrelated display.
            if(def.floorCover&&!floor&&hit&&ray.direction.y<-.01f)
            {
                var front=h.collider.GetComponentInParent<Exhibit>();float along=-ray.origin.y/ray.direction.y;
                if(front&&!front.isSample&&along>0&&along<=SpatialPlan.Reach)
                {
                    var at=ray.GetPoint(along);int area=app.plan.RoomAt(at);
                    if(area>=0&&app.plan.RoomAt(app.visitor.transform.position)==area&&
                        app.plan.slots.Any(s=>s.room==area&&s.itemId==def.id&&!SpatialPlan.Done(app.State,s.id)&&OnRug(s,at)))
                    {floor=true;destination=at;}
                }
            }
            if(app.plan.surfaces)
            {
                if(def.wallMounted){Mount(ray,h);return;}
                if(def.IsPlant&&Surface(ray,h))return;
            }
            if(def.IsPlant && FindSocket(ray,hit?h.distance:SpatialPlan.Reach,hit?h.collider.GetComponentInParent<Exhibit>():null,out var host,out int index))
            {
                attach=true;parentId=host.instanceId;socket="S"+index;destination=StudioRules.Socket(host,app.Catalog[host.itemId],index);
            }
            if(!floor&&!attach){Feedback=app.plan.surfaces&&def.IsPlant?"Aim at a tabletop, shelf, planter or open floor.":"Aim at open floor or a planter · Reach: 4.65 m";return;}
            var plan=app.plan;int room=plan.RoomAt(destination);
            if(plan.ViewOnly(room)){Feedback="This room is furnished. Place items in the Family Room or Creative Studio.";return;}
            if(plan.Residence&&room==2)
            {
                if(plan.RoomAt(app.visitor.transform.position)!=2){Feedback="Step inside the Family Room first.";return;}
            }
            if(room>=0&&!CanArrangeFreely(room))
            {
                if(plan.RoomAt(app.visitor.transform.position)!=room){Feedback="Step inside the matching practice room first.";return;}
                if(plan.Unlocked(app.State)<room){Feedback="Complete the previous practice room first.";return;}
                if(def.floorCover)
                {
                    candidate=plan.slots.FirstOrDefault(s=>s.room==room&&s.itemId==def.id&&!SpatialPlan.Done(app.State,s.id)&&OnRug(s,destination));
                    if(candidate!=null)destination=candidate.position;
                }
                else candidate=plan.NearestTarget(app.State,room,def.id,destination);
                if(candidate==null||Vector3.Distance(candidate.position,destination)>candidate.magnet){candidate=null;Feedback=room==0&&def.id=="P02"?"Aim at the shelf behind the sofa.":room==0&&def.id=="P12"?"Aim at the shelf to the right of the TV.":"Move closer to the matching outline.";return;}
                if(SpatialPlan.Done(app.State,candidate.id)){Feedback="This target is already complete.";return;}
                if(candidate.itemId!=def.id){Feedback="This outline needs: "+app.Catalog[candidate.itemId].title;return;}
                if(app.nursery&&def.IsPlant&&(int)carriedStage<(int)candidate.plantStage){Feedback="This target needs a mature plant.";return;}
                if(candidate.onSupport){Feedback=plan.Slot(candidate.parentSlot)?.installed==true?"The shelf is in place. Aim at the plant outline on it.":"Install the shelf first, then aim at its surface.";return;}
                if(string.IsNullOrEmpty(candidate.parentSlot)!=!attach){Feedback=attach?"This target belongs on the floor.":"Place the matching furniture first, then aim at its planter.";return;}
                if(attach && (app.State.Piece(parentId).targetSlot!=candidate.parentSlot || socket!="S"+candidate.socket)){Feedback="Aim at the planter in the matching furniture.";return;}
                if(Mathf.Abs(Mathf.DeltaAngle(yaw,candidate.yaw))>candidate.angle){Feedback=$"Scroll to rotate · Current {yaw:0}° · Target {candidate.yaw:0}°";return;}
                if(Vector3.Distance(destination,candidate.position)>candidate.tolerance){Feedback="Angle matched. Move a little closer.";return;}
                destination=candidate.position;
            }
            else if(room<0)
            {
                if(!SpatialPlan.Inside(plan.freeFloor,destination)||!SpatialPlan.Inside(plan.freeFloor,app.visitor.transform.position))
                {Feedback="Carry the model into a practice room or Creative Studio to place it.";return;}
                if(plan.Unlocked(app.State)<3){Feedback="Finish all three rooms to unlock the Creative Studio.";return;}
                bool alreadyHere=moving!=null&&(def.IsPlant?plan.FreePlant(app.State.Plant(moving),app.State):plan.FreePiece(app.State.Piece(moving)));
                if(!alreadyHere && (def.IsPlant?app.FreePlants>=StudioRules.MaxPlants:app.FreePieces>=StudioRules.MaxPieces))
                {Feedback=def.IsPlant?"Creative Studio limit: 8 plants":"Creative Studio limit: 14 furniture pieces";return;}
                var size=plan.Size(def,app.State.Piece(moving)?.VisualSlot);
                if(!attach && (!SpatialPlan.Fits(plan.freeFloor,destination,size,yaw)||plan.NearDoor(destination,size,yaw)))
                {Feedback="Outside the placement area or blocking an entrance.";return;}
            }
            if(attach)
            {
                if(app.State.placedPlants.Exists(p=>p.instanceId!=moving && p.parentFurnitureInstanceId==parentId && p.socketId==socket)){Feedback="This planter is occupied.";return;}
            }
            else
            {
                if(plan.Residence&&room==2)
                {
                    var reason=plan.PracticeFloorError(destination,plan.Size(def,candidate?.id??app.State.Piece(moving)?.VisualSlot),candidate?.yaw??yaw,def.floorCover);
                    if(reason!=null){Feedback=reason;return;}
                }
                string conflict=plan.FloorConflict(app.State,app.Catalog,def.id,destination,candidate!=null?candidate.yaw:yaw,moving,candidate?.id??app.State.Piece(moving)?.VisualSlot);
                if(conflict!=null){Feedback=conflict;return;}
                float height=Mathf.Max(.22f,def.height);Vector3 half=new Vector3(def.footprint.x*.48f,(height-.06f)*.5f,def.footprint.y*.48f);
                if(!def.floorCover&&Physics.CheckBox(destination+Vector3.up*(height*.5f+.035f),half,Quaternion.Euler(0,candidate!=null?candidate.yaw:yaw,0),1<<0,QueryTriggerInteraction.Ignore))
                {Feedback="Overlapping the building or visitor. Try another position.";return;}
            }
            if(attach)
            {
                var holder=app.State.Piece(parentId);
                var plant=new Plant{instanceId=moving,plantId=def.id,socketId=socket,rotationY=Mathf.DeltaAngle(holder.rotationY,yaw)};
                string blocked=plan.CanopyConflict(app.State,app.Catalog,plant,holder,holder.position,holder.rotationY);
                if(blocked!=null){Feedback=blocked;return;}
            }
            else if(!def.IsPlant && moving!=null)
            {
                var holder=app.State.Piece(moving);
                foreach(var plant in app.State.placedPlants.Where(p=>p.parentFurnitureInstanceId==moving))
                {
                    string blocked=plan.CanopyConflict(app.State,app.Catalog,plant,holder,destination,yaw);
                    if(blocked!=null){Feedback=blocked;return;}
                }
            }
            valid=true;Feedback=candidate!=null?"Snapped · Release to confirm":attach?"Planter ready · Release to plant":$"Ready · {yaw:0}° · Scroll to rotate; Release to place";
        }
        static bool OnRug(TargetSlot s,Vector3 point)
        {
            var local=Quaternion.Euler(0,-s.yaw,0)*(point-s.position);
            return Mathf.Abs(local.x)<=s.coverSize.x*.5f&&Mathf.Abs(local.z)<=s.coverSize.y*.5f;
        }
        public void PlacementTick(Ray ray,bool release)
        {
            Evaluate(ray);
            if(valid)
            {
                string restriction=RoomRestriction();
                if(restriction!=null){valid=false;Feedback=restriction;}
            }
            if(container){container.SetActive(!attach);foliage.localPosition=foliageBase+(attach?Vector3.zero:Vector3.up*BotanicalCycle.Soil(def));}
            Vector3 to=destination;
            if(candidate!=null && !valid && candidate.itemId==def.id && !SpatialPlan.Done(app.State,candidate.id))
                to=Vector3.Lerp(to,candidate.position,.18f*(1-Mathf.Clamp01(Vector3.Distance(to,candidate.position)/candidate.magnet)));
            float t=Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-born)/.22f));
            ghost.transform.SetPositionAndRotation(surfaceMode?to:Vector3.Lerp(origin,to,t),Quaternion.Euler(0,valid&&candidate!=null?candidate.yaw:yaw,0));
            if(!original)ghost.transform.localScale=Vector3.one*(surfaceMode?1:Mathf.Lerp(.22f,1,t));
            if(def.floorCover)ghost.transform.localScale=SpatialVisual.CoverScale(def,app.plan.Size(def,candidate?.id??app.State.Piece(moving)?.VisualSlot))*(original?1:Mathf.Lerp(.22f,1,t));
            if(retryClick&&valid)Feedback=Feedback.Replace("Release","Click");
            UpdateSurfaceGuide();
            Style(valid?(candidate!=null?app.activeGlass:app.validGlass):app.invalidGlass);
            if(!release)return;
            if(!valid){if(surfaceMode||retryClick){retryClick=true;return;}string info=Feedback;app.Cancel(info+" Placement canceled.");return;}
            var slot=candidate;string key=def.id;
            var recoveredPlant=libraryPlant;
            var recoveredPiece=libraryWork;
            if(!def.HasCultivation&&moving==null)
            {
                if(slot!=null)recoveredPiece=app.State.reservedRoomPieces.FirstOrDefault(v=>v.targetSlot==slot.id);
                if(recoveredPiece==null&&(app.plan.Residence||def.wallMounted))recoveredPiece=app.State.reservedRoomPieces.FirstOrDefault(v=>v.itemId==key&&string.IsNullOrEmpty(v.targetSlot));
            }
            string id=moving??recoveredPlant?.instanceId??recoveredPiece?.instanceId??Guid.NewGuid().ToString("N");float angle=slot?.yaw??yaw;
            Vector3 pos=destination;string parent=parentId,soil=socket;
            bool landed=onTop,lesson=landed&&app.plan.surfaces.Room(app.plan,app.State.Piece(parent))>=0;
            Vector3 local=surfaceLocal;string wall=wallId;
            var growth=collectedGrowth;
            Clear();app.ClosePanel();
            int unlockedBefore=app.plan.Unlocked(app.State);
            bool ok=app.Commit(s=>{
                if(slot?.portable==true&&!s.completedPortableTargets.Contains(slot.id))s.completedPortableTargets.Add(slot.id);
                if(app.Catalog[key].IsPlant)
                {
                    var plant=s.Plant(id);
                    if(plant==null&&recoveredPlant!=null){plant=s.reservedRoomPlants.Single(v=>v.instanceId==id);s.reservedRoomPlants.Remove(plant);s.placedPlants.Add(plant);}
                    if(plant==null)
                    {
                        plant=new Plant{instanceId=id,plantId=key};
                        if(app.nursery)
                        {
                            plant.cultivation=growth.CopyGrowth();
                            plant.stage=BotanicalCycle.Stage(plant.cultivation,app.Catalog[key].botany.days);
                        }
                        s.placedPlants.Add(plant);
                    }
                    plant.targetSlot=slot?.id;plant.onSurface=landed;plant.onFloor=string.IsNullOrEmpty(parent);plant.parentFurnitureInstanceId=parent;plant.socketId=soil;plant.position=landed?local:plant.onFloor?pos:Vector3.zero;plant.rotationY=plant.onFloor?angle:Mathf.DeltaAngle(s.Piece(parent).rotationY,angle);
                    if(lesson)s.surfaceLessonDone=true;
                    if(app.plan.Residence&&landed&&app.plan.surfaces.Room(app.plan,s.Piece(parent))==2)s.practicePlanted=true;
                }
                else
                {
                    var piece=s.Piece(id);
                    if(piece==null&&recoveredPiece!=null){piece=s.reservedRoomPieces.Single(v=>v.instanceId==id);s.reservedRoomPieces.Remove(piece);s.placedFurniture.Add(piece);}
                    if(piece==null)
                    {
                        piece=new Piece{instanceId=id,itemId=key};
                        if(app.Catalog[key].fusion!=FusionForm.None)
                        {
                            piece.cultivation=growth.CopyGrowth();
                        }
                        s.placedFurniture.Add(piece);
                    }
                    if(!string.IsNullOrEmpty(piece.targetSlot)&&piece.targetSlot!=slot?.id)
                        foreach(var child in s.placedPlants.Where(p=>p.onSurface&&p.parentFurnitureInstanceId==id&&app.plan.Slot(p.targetSlot)?.parentSlot==piece.targetSlot))
                        {if(!s.completedPortableTargets.Contains(child.targetSlot))s.completedPortableTargets.Add(child.targetSlot);child.targetSlot=null;}
                    if(app.plan.Residence&&app.plan.RoomAt(pos)==2&&(key=="F01"||key=="F02"||key=="F10")&&
                        (Vector3.Distance(piece.position,pos)>.08f||Mathf.Abs(Mathf.DeltaAngle(piece.rotationY,angle))>5))s.practiceMoved=true;
                    if(app.plan.Residence&&slot!=null)piece.designSlot=slot.id;
                    piece.position=pos;piece.rotationY=angle;piece.targetSlot=slot?.id;piece.wallId=wall;
                }
            });
            if(ok)app.Foley?.Contact(app.Catalog[key],pos,false);
            if(ok && app.plan.Unlocked(app.State)==unlockedBefore)app.Say(slot!=null?"Target complete: "+app.Catalog[key].title:"Placed "+app.Catalog[key].title+".");
        }
        public void Clear()
        {
            if(original)original.SetActive(true);StopSurfaceGuide();
            DesignView.Retire(ghost);ghost=null;container=null;foliage=null;original=null;def=null;moving=null;candidate=null;libraryPlant=null;libraryWork=null;collectedGrowth=null;workshopOnly=false;valid=false;lastMat=null;Feedback=null;
        }
    }
}
