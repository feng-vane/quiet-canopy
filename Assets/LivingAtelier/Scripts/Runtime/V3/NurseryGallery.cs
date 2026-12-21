using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Atelier.V2
{
    public sealed class NurseryGallery : MonoBehaviour
    {
        public NurseryPlot[] plots;
        public FusionGrowth[] works=Array.Empty<FusionGrowth>();
        public CareStation can,clock;
        public CareStation[] docks=Array.Empty<CareStation>();
        public Material waterMaterial,groundInk,hourglassVeil;
        public Vector3 nozzleLocal,nozzleDirection;
        public Vector3[] showerPorts;
        public ItemDefinition[] legacyItems;
        SpatialAtelier app;
        GameObject held;
        Transform clockParent;
        Vector3 clockHome;Quaternion clockRotation;
        Transform canParent;Vector3 canHome;Quaternion canRotation;
        public HourglassMotion ClockMotion {get;private set;}
        Vector3 visitorPrior;
        float stride,walkWeight;
        bool clockWorking;
        sealed class Stroke {public int sign;public double remaining;public bool recorded;}
        readonly Queue<Stroke> strokes=new Queue<Stroke>();
        Stroke tail;
        LineRenderer stream,focusRing;
        LineRenderer[] jets;
        public LineRenderer[] WaterJets=>jets;
        string dialTarget;bool dialSample;
        public LineRenderer WaterPath=>stream;
        public GameObject HeldInstrument=>held;
        public const float DialReach=12f;
        Exhibit pouring;
        CareStation pressedStation;
        float began,progress;
        bool latched,activeDial;
        public bool HasCan {get;private set;}
        public bool HasClock {get;private set;}
        public float Progress=>progress;
        public bool DialActive=>activeDial;
        public string Hint {get;private set;}
        internal InputSymbol HintKey {get;private set;}
        void Cue(InputSymbol key,string message){HintKey=key;Hint=message;}
        public int StageOf(string id)=>(int)BotanicalCycle.Stage(app.State.garden.Find(id),app.Catalog[id].botany.days);
        public void Bind(SpatialAtelier owner)
        {
            app=owner;clockHome=clock.transform.position;clockRotation=clock.transform.rotation;clockParent=clock.transform.parent;
            canParent=can.transform.parent;canHome=can.transform.position;canRotation=can.transform.rotation;
            ClockMotion=clock.gameObject.AddComponent<HourglassMotion>();ClockMotion.Bind(hourglassVeil);
            visitorPrior=app.visitor.transform.position;
            jets=new LineRenderer[showerPorts.Length];
            for(int i=0;i<jets.Length;i++)
            {
                var line=new GameObject("花洒水束 "+i).AddComponent<LineRenderer>();jets[i]=line;
                line.transform.SetParent(transform,false);line.useWorldSpace=true;line.positionCount=33;line.numCapVertices=2;
                line.startWidth=i==0?.0059f:.0052f;line.endWidth=i==0?.0049f:.0042f;
                line.sharedMaterial=waterMaterial;line.shadowCastingMode=ShadowCastingMode.Off;line.enabled=false;
                var optics=new MaterialPropertyBlock();optics.SetFloat("_JetPhase",Mathf.Repeat(i*.618034f,1));line.SetPropertyBlock(optics);
            }
            stream=jets[0];
            focusRing=new GameObject("沙漏 · 当前单株").AddComponent<LineRenderer>();
            focusRing.useWorldSpace=true;focusRing.loop=true;focusRing.positionCount=40;focusRing.widthMultiplier=.013f;
            focusRing.sharedMaterial=groundInk;focusRing.shadowCastingMode=ShadowCastingMode.Off;focusRing.enabled=false;
            Restore();
        }
        public void Restore()
        {
            var journal=app.State.garden;
            foreach(var plot in plots)plot.Present(journal.Find(plot.definition.id),true);
            foreach(var work in works)
            {
                var id=work.GetComponent<Exhibit>().itemId;
                work.Present((float)(journal.Find(id)?.age??0)/app.Catalog[id].botany.days);
                work.SetLive(work.form==FusionForm.Washstand?journal.fusionTapOn:!journal.fusionLampOff);
            }
            if(!HasClock)RestClock();
            app.environment.Apply(app.State);
            Physics.SyncTransforms();
        }
        public CareStation FindDock(int savedId)
        {
            foreach(var dock in docks)
                if(dock&&dock.isActiveAndEnabled&&dock.index==savedId)return dock;
            return null;
        }
        void RestClock()
        {
            var journal=app.State.garden;
            var dock=FindDock(journal.dock);
            Vector3 rest=clockHome;
            if(dock){rest=dock.transform.position;rest.y=dock.GetComponent<Collider>().bounds.max.y+.002f;}
            else if(journal.dock>=0){journal.dock=-1;journal.clockUnlocked=true;}
            clock.transform.SetPositionAndRotation(rest,clockRotation);
        }
        public bool Mature(string id)=>StageOf(id)==(int)GrowthStage.Mature;
        public bool ReadyToCollect(ItemDefinition item)
        {
            if(!item.HasCultivation)return true;
            if(!Mature(item.id))return false;
            foreach(var plot in plots)if(plot.definition==item)return plot.MatureShapeOpen;
            foreach(var work in works)if(work.GetComponent<Exhibit>().itemId==item.id)return work.Fraction==1f&&work.Foliage&&work.Foliage.vertexCount>0;
            return false;
        }
        public static bool Earned(DesignDocument state,ItemDefinition item)
        {
            var record=state.garden.Find(item.id);
            // Previous releases already verified adulthood when an independent plant was collected.
            return state.selectedCatalogIds.Contains(item.id)&&(record?.collectedMature==true||state.garden.WorkshopSample(item.id,true)!=null||
                item.IsPlant&&BotanicalCycle.Furthest(record)>=item.botany.days-.000001);
        }
        internal bool CanTakeForWorkshop(ItemDefinition item)=>app.plan.Residence&&app.plan.Unlocked(app.State)>=3&&
            item.HasCultivation&&!Mature(item.id);
        internal bool CanCertifyWorkshop(string id,ItemDefinition item)
        {
            if(string.IsNullOrEmpty(id)||!item.HasCultivation||!app.plan.Residence)return false;
            var plant=app.State.Plant(id);var piece=app.State.Piece(id);
            if(plant!=null?!app.plan.FreePlant(plant,app.State):piece==null||!app.plan.FreePiece(piece))return false;
            return BotanicalCycle.Stage(plant?.cultivation??piece?.cultivation,item.botany.days)==GrowthStage.Mature;
        }
        public const string GrowFirst="Grow flowers or foliage to maturity, then hold the exhibit to collect it.";
        public void Study(Exhibit e)
        {
            if(!e.isSample&&app.LockedInstance(e.instanceId))return;
            if(e.isSample){if(app.State.garden.Find(e.itemId)?.studied!=true)app.Commit(d=>d.garden.Study(e.itemId));}
            else if(Record(e) is Cultivation c && !c.studied)
                app.Commit(d=>Record(e,d).studied=true);
        }
        void Held(CareStation station)
        {
            if(held==station.gameObject)return;
            PutAway();HasCan=station.kind==Instrument.Can;HasClock=!HasCan;
            app.Foley?.Play(HasCan?"steel":"glass",station.transform.position,.33f);
            held=station.gameObject;station.GetComponent<Collider>().enabled=false;held.transform.SetParent(app.eye.transform,false);
            held.transform.localPosition=HasCan?new Vector3(.34f,-.29f,.79f):new Vector3(.34f,-.31f,.76f);
            held.transform.localRotation=HasCan?CanPose(0):Quaternion.identity;
            var garden=app.State.garden;bool first=HasCan?!garden.canUnlocked:!garden.clockUnlocked;
            if(HasCan)garden.canUnlocked=true;else garden.clockUnlocked=true;
            app.Say(first?(HasCan?"Watering can unlocked · Press Q to recall":"Hourglass unlocked · Aim at empty space and press E to recall"):
                HasCan?"Aim at a plant you have studied. Hold left mouse for 4 seconds to water.":"Aim at one plant. Scroll forward to grow; back to rewind.",4);
        }
        public void Recall(bool watering)
        {
            if(watering?!app.State.garden.canUnlocked:!app.State.garden.clockUnlocked)
            {app.Say(watering?"First pick up the watering can at the west nursery care station.":"First pick up the hourglass at the west nursery care station.");return;}
            Held(watering?can:clock);
        }
        public void UseStation(CareStation station)
        {
            if(station.kind==Instrument.Dock)
            {
                if(!HasClock){app.Say("Pick up the hourglass, then place it on this time dock.");return;}
                PutAway();app.Foley?.Play("glass",station.transform.position,.38f);app.Commit(d=>d.garden.dock=station.index);activeDial=true;app.Say("Hourglass placed. Aim at one plant: scroll forward to grow, back to rewind.");
            }
            else if(station==clock&&FindDock(app.State.garden.dock))
            {PutAway();activeDial=true;app.Say("Time dock active. Aim at one plant: scroll forward to grow, back to rewind.");}
            else Held(station);
        }
        void PutAway()
        {
            StopPour();ClearDial();activeDial=false;pressedStation=null;
            if(HasCan){can.transform.SetParent(canParent,false);can.transform.SetPositionAndRotation(canHome,canRotation);can.gameObject.SetActive(true);can.GetComponent<Collider>().enabled=true;}
            if(HasClock)
            {
                clock.transform.SetParent(clockParent,false);clock.gameObject.SetActive(true);
                clock.GetComponent<Collider>().enabled=true;RestClock();
            }
            held=null;HasCan=HasClock=false;
        }
        public bool Interrupt()
        {
            bool busy=HasCan||HasClock||activeDial||pouring;
            if(busy)PutAway();return busy;
        }
        void ClearDial(){strokes.Clear();tail=null;clockWorking=false;dialTarget=null;if(focusRing)focusRing.enabled=false;}
        public void PauseGesture(){StopPour();ClearDial();pressedStation=null;}
        void StopPour()
        {pouring=null;progress=0;latched=false;StopJets();}
        void StopJets(){app?.Foley?.StopWater();if(jets!=null)foreach(var line in jets)line.enabled=false;}
        Quaternion CanPose(float tilt)
        {
            Vector3 local=Vector3.ProjectOnPlane(nozzleLocal,Vector3.up).normalized;
            var inward=Quaternion.FromToRotation(local,new Vector3(-.67f,0,.74f).normalized);
            return inward*Quaternion.AngleAxis(tilt,Vector3.Cross(local,Vector3.down));
        }
        readonly RaycastHit[] instrumentHits=new RaycastHit[40];
        CareStation Station(Ray ray)
        {
            int count=Physics.RaycastNonAlloc(ray,instrumentHits,SpatialPlan.Reach,1|1<<8|1<<9|1<<SpatialPlan.FloorLayer,QueryTriggerInteraction.Ignore);
            float front=SpatialPlan.Reach;Collider surface=null;
            for(int i=0;i<count;i++)
            {
                var h=instrumentHits[i];if(h.collider==app.visitor||h.collider.transform.IsChildOf(app.eye.transform)||h.distance>=front)continue;
                front=h.distance;surface=h.collider;
            }
            var instrument=surface?surface.GetComponentInParent<CareStation>():null;
            if(instrument||!HasClock)return instrument;
            // Intersect the visible top of the low disc. Respect nearer scene geometry.
            foreach(var dock in docks)
            {
                if(!dock||!dock.isActiveAndEnabled)continue;
                var bounds=dock.GetComponent<Collider>().bounds;var top=new Vector3(bounds.center.x,bounds.max.y,bounds.center.z);
                if(!new Plane(Vector3.up,top).Raycast(ray,out var distance)||distance>front+.012f)continue;
                var hit=ray.GetPoint(distance)-top;
                if(hit.x*hit.x+hit.z*hit.z<=bounds.extents.x*bounds.extents.x)return dock;
            }
            return null;
        }
        public CareStation FocusedStation()=>Station(app.Aim);
        public bool Handle(Mouse mouse,Exhibit target,CareStation station)
        {
            Hint=null;HintKey=InputSymbol.None;
            if(station&&dialTarget!=null)ClearDial();
            if(app.TestRun && (HasClock||station) && (mouse.leftButton.wasPressedThisFrame||mouse.leftButton.wasReleasedThisFrame))
                Debug.Log($"V3_INSTRUMENT target={station?.name} capture={pressedStation?.name} down={mouse.leftButton.wasPressedThisFrame} up={mouse.leftButton.wasReleasedThisFrame} heldClock={HasClock}");
            if(mouse.leftButton.wasPressedThisFrame && station)
            {pressedStation=station;began=Time.unscaledTime;StopPour();}
            if(pressedStation)
            {
                if(station!=pressedStation){pressedStation=null;return true;}
                if(station==clock && mouse.leftButton.isPressed && Time.unscaledTime-began>.28f)
                {Held(station);return true;}
                if(mouse.leftButton.wasReleasedThisFrame)
                {
                    pressedStation=null;
                    UseStation(station);
                }
                return true;
            }
            if(station&&station.kind==Instrument.Dock)Cue(HasClock?InputSymbol.Left:InputSymbol.None,HasClock?"Place hourglass":"Time stand");
            if(activeDial)
            {
                var dock=FindDock(app.State.garden.dock);
                if(!dock||Vector3.Distance(app.visitor.transform.position,dock.transform.position)>4.75f)
                {ClearDial();activeDial=false;}
            }
            if(HasClock||activeDial)Dial(mouse,app.LookAtExhibit(DialReach),station);
            if(HasClock)return true;
            if(!HasCan)return station!=null;
            if(target && app.Catalog[target.itemId].HasCultivation)
            {
                if(!target.isSample&&app.LockedInstance(target.instanceId)){StopPour();Cue(InputSymbol.Left,"Read plant profile");return false;}
                var def=app.Catalog[target.itemId];var c=Record(target);
                bool workshop=!target.isSample&&app.plan.Residence&&
                    (def.IsPlant?app.plan.FreePlant(app.State.Plant(target.instanceId),app.State):app.plan.FreePiece(app.State.Piece(target.instanceId)));
                bool topUp=workshop&&c!=null&&c.studied&&c.age<def.botany.days-.000001&&
                    BotanicalCycle.WateredToMaturity(c,def.botany.days)&&BotanicalCycle.Now>=c.availableUtc;
                bool canPour=topUp||BotanicalCycle.CanWater(c,def.botany.days,BotanicalCycle.Now);
                if(mouse.leftButton.wasPressedThisFrame){pouring=target;began=Time.unscaledTime;latched=!canPour;}
                if(pouring && pouring!=target)StopPour();
                if(mouse.leftButton.wasReleasedThisFrame)
                {
                    bool inspect=pouring==target && Time.unscaledTime-began<.20f;
                    StopPour();if(inspect)app.Inspect(target);return true;
                }
                double cooldown=Math.Max(0,(c?.availableUtc??0)-BotanicalCycle.Now);
                if(c==null||!c.studied)Cue(InputSymbol.Right,"Stow tool to read profile");
                else if(BotanicalCycle.Stage(c,def.botany.days)==GrowthStage.Mature)Cue(InputSymbol.Right,"Mature  ·  Stow tool to collect");
                else if(BotanicalCycle.Furthest(c)>=def.botany.days-.000001)Cue(InputSymbol.Right,"Stow can and use hourglass");
                else if(BotanicalCycle.WateredToMaturity(c,def.botany.days))Cue(topUp?InputSymbol.HoldLeft:InputSymbol.Right,topUp?"Water":"Fully watered  ·  Stow can");
                else if(cooldown>0)Hint=$"{def.title} · Water again in {Math.Ceiling(cooldown)} s";
                else Cue(InputSymbol.HoldLeft,"Hold to water  ·  4 s");
                if(pouring==target && mouse.leftButton.isPressed && !latched && canPour)
                {
                    progress=Mathf.Clamp01((Time.unscaledTime-began)/BotanicalCycle.PourSeconds);
                    Cue(InputSymbol.HoldLeft,$"Watering  {progress:P0}");PourLine(target);app.Foley?.Pour(Soil(target));
                    if(progress>=1)
                    {
                        latched=true;StopJets();double now=BotanicalCycle.Now;
                        bool done=app.Commit(d=>{
                            var record=Record(target,d);
                            if(!BotanicalCycle.Water(record,def.botany.days,now)&&topUp)
                                record.availableUtc=now+BotanicalCycle.CooldownSeconds;
                        });
                        if(done){if(app.waterSound)AudioSource.PlayClipAtPoint(app.waterSound,target.transform.position,.4f);app.Say("Fully watered. Aim the hourglass at this plant and scroll forward to maturity.",3);}
                    }
                }
            }
            else{StopPour();if(!station)Cue(InputSymbol.Right,"Stow can");}
            return true;
        }
        Cultivation Record(Exhibit e,DesignDocument d=null)
        {d=d??app.State;return e.isSample?(Cultivation)d.garden.Find(e.itemId):d.Plant(e.instanceId)?.cultivation??d.Piece(e.instanceId)?.cultivation;}
        void PourLine(Exhibit e)
        {
            var tool=held.transform;
            Vector3 soil=Soil(e)+Vector3.up*.008f,mouth=tool.TransformPoint(nozzleLocal);
            Vector3 axis=tool.TransformDirection(nozzleDirection);
            Vector3 downrange=Vector3.ProjectOnPlane(axis,Vector3.up).normalized;
            if(downrange.sqrMagnitude<.5f)downrange=Vector3.ProjectOnPlane(app.eye.transform.forward,Vector3.up).normalized;
            Vector3 across=Vector3.Cross(Vector3.up,downrange),roseUp=Vector3.Cross(axis,across).normalized;
            float radius=Mathf.Min(BotanicalCycle.Pot(app.Catalog[e.itemId])*.16f,.041f+.066f*Vector3.Distance(mouth,soil));
            if(!e.isSample&&app.State.Plant(e.instanceId)?.onFloor==false)radius=Mathf.Min(.053f,radius);
            for(int i=0;i<jets.Length;i++)
            {
                Vector3 start=tool.TransformPoint(showerPorts[i]),radial=i==0?Vector3.zero:(start-mouth).normalized;
                Vector3 end=soil+radius*(across*Vector3.Dot(radial,across)+downrange*Vector3.Dot(radial,roseUp));
                WriteJet(jets[i],start,end);
            }
        }
        static void WriteJet(LineRenderer line,Vector3 start,Vector3 end)
        {
            float duration=FlightTime(start,end);
            Vector3 velocity=(end-start-.5f*Physics.gravity*duration*duration)/duration;
            for(int j=0;j<line.positionCount;j++)
            {
                float t=duration*j/(line.positionCount-1);
                line.SetPosition(j,start+velocity*t+.5f*Physics.gravity*t*t);
            }
            line.SetPosition(line.positionCount-1,end);line.enabled=true;
        }
        static float FlightTime(Vector3 outlet,Vector3 soil)
        {
            float span=Vector3.ProjectOnPlane(soil-outlet,Vector3.up).magnitude;
            float drop=Mathf.Max(.001f,outlet.y-soil.y);
            // Leave the nozzle slightly downward. At close range, a nearly vertical pour needs less horizontal speed.
            float fallTime=Mathf.Sqrt(2*drop/-Physics.gravity.y);
            return Mathf.Max(.012f,Mathf.Min(.93f*fallTime,Mathf.Max(.55f*fallTime,span/1.85f)));
        }
        Vector3 Soil(Exhibit target)
        {
            var work=target.GetComponent<FusionGrowth>();if(work)return work.transform.TransformPoint(work.soilLocal);
            var plot=target.GetComponent<NurseryPlot>();if(plot)return plot.soil.position;
            var p=app.State.Plant(target.instanceId);
            return target.transform.position+Vector3.up*(p!=null&&(p.onFloor||p.onSurface)?BotanicalCycle.Soil(app.Catalog[p.plantId]):0);
        }
        void Dial(Mouse mouse,Exhibit target,CareStation station)
        {
            if(station||!target||!app.Catalog[target.itemId].HasCultivation||!target.isSample&&app.LockedInstance(target.instanceId))
            {
                ClearDial();if(!station)Cue(InputSymbol.Wheel,"Aim at a plant to grow or rewind");return;
            }
            string id=target.isSample?target.itemId:target.instanceId;
            if(dialTarget!=id||dialSample!=target.isSample)
            {ClearDial();dialTarget=id;dialSample=target.isSample;}
            var def=app.Catalog[target.itemId];var c=Record(target);
            Vector3 soil=Soil(target)+Vector3.up*.018f;
            float radius=target.isSample?BotanicalCycle.Pot(def)*.34f:.18f;
            for(int i=0;i<40;i++){float angle=i*Mathf.PI/20;focusRing.SetPosition(i,soil+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius));}
            focusRing.enabled=true;
            if(c==null||!c.studied){Cue(InputSymbol.Right,"Stow tool to read profile");return;}

            float wheel=mouse.scroll.y.ReadValue();
            if(wheel!=0)
            {
                int sign=wheel>0?1:-1;
                if(tail==null||tail.sign!=sign)
                {
                    // Preserve every change of direction, including changes during a toss.
                    // Don't finish a long forward backlog after the visitor asks to turn back.
                    if(tail!=null)tail.remaining=Math.Min(tail.remaining,1d/12);
                    tail=new Stroke{sign=sign};strokes.Enqueue(tail);
                }
                int notches=Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(wheel)/120),1,12*def.botany.days);
                tail.remaining=Math.Min(def.botany.days,tail.remaining+notches/12d);
            }
            var plant=target.isSample?null:app.State.Plant(id);
            bool suitable=plant==null||StudioRules.Suitable(app.plan.PlantLight(plant,app.State,app.Catalog),def.preferredLight);
            double retrace=Math.Max(0,BotanicalCycle.Furthest(c)-c.age);
            double forward=suitable?BotanicalCycle.ForwardRoom(c):retrace;
            bool mature=c.age>=def.botany.days-.000001;
            string status=mature?"Mature  ·  Stow tool to collect":forward>.000001?"Scroll up to grow, down to rewind":(!suitable?"Adjust light":"Water thoroughly first");
            Cue(mature?InputSymbol.Right:forward>.000001?InputSymbol.Wheel:InputSymbol.None,$"Day {c.age:0.0} / {def.botany.days}  ·  {status}");
            if(strokes.Count==0)return;
            var stroke=strokes.Peek();
            ClockMotion.TurnTo(stroke.sign);
            if(ClockMotion.Turning){Hint=def.title+" · Turning the hourglass";return;}
            double room=stroke.sign>0?Math.Min(def.botany.days-c.age,forward):c.age;
            double step=Math.Min(Math.Min(room,stroke.remaining),Time.unscaledDeltaTime*(strokes.Count>1?.72:.26));
            if(step>.0000001)
            {
                if(!stroke.recorded){app.Foley?.Play("sand",clock.transform.position,.25f);app.History.Record(app.State);stroke.recorded=true;}
                if(stroke.sign>0)BotanicalCycle.Advance(c,def.botany.days,step);else BotanicalCycle.Rewind(c,step);
                app.State.garden.days=Math.Max(0,app.State.garden.days+stroke.sign*step);
                app.State.garden.lightOrigin=Math.Min(app.State.garden.days,app.State.garden.lightOrigin);
                if(plant!=null && plant.stage!=BotanicalCycle.Stage(c,def.botany.days))
                {
                    var before=app.State.Copy();plant.stage=BotanicalCycle.Stage(c,def.botany.days);app.View.Show(app.State,before);
                }
                var work=target.GetComponent<FusionGrowth>();if(work)work.Present((float)c.age/def.botany.days);
                app.environment.Clock(app.State);clockWorking=true;stroke.remaining-=step;
                Hint=$"{def.title}  ·  {(stroke.sign>0?"Growing":"Rewinding")}   Day {c.age:0.00} / {def.botany.days}";
            }
            if(step<=.0000001||room-step<.000001||stroke.remaining<.000001)
            {strokes.Dequeue();if(strokes.Count==0)tail=null;}
        }
        void PoseHeld(float dt)
        {
            var camera=app.eye.transform;
            Vector3 rest=HasCan?new Vector3(.34f,-.29f,.79f):new Vector3(.34f,-.31f,.76f);
            var goal=HasCan?CanPose(0):Quaternion.identity;
            bool pouringNow=HasCan&&pouring&&progress>0&&!latched;
            if(HasClock)
            {
                Vector3 flat=Vector3.ProjectOnPlane(camera.forward,Vector3.up).normalized;
                goal=Quaternion.Slerp(Quaternion.identity,Quaternion.Inverse(camera.rotation)*Quaternion.LookRotation(flat),.68f);
            }
            float weight=walkWeight*(pouringNow?.22f:HasClock&&(ClockMotion.Turning||clockWorking)?.42f:1f);
            var wave=Mathf.Sin(stride);float rise=-Mathf.Cos(2*stride);
            rest+=new Vector3(wave*.012f,rise*.009f,Mathf.Sin(2*stride)*.005f)*weight;
            goal*=Quaternion.Euler(rise*.72f,wave*.48f,-wave*1.15f);
            if(pouringNow)
            {
                Vector3 end=Soil(pouring)+Vector3.up*.008f;
                // Aim the actual spout along the initial tangent of the gravity trajectory.
                Vector3 pivot=camera.TransformPoint(rest+new Vector3(.015f,.035f,-.12f));
                pivot.y=Mathf.Max(pivot.y,end.y+.41f);
                Vector3 away=pivot-end;
                if(away.magnitude<.61f)pivot=end+away.normalized*.61f;
                rest=camera.InverseTransformPoint(pivot);
                for(int i=0;i<7;i++)
                {
                    Vector3 tip=pivot+camera.rotation*(goal*nozzleLocal);
                    float seconds=FlightTime(tip,end);
                    Vector3 aim=camera.InverseTransformDirection((end-.5f*Physics.gravity*seconds*seconds-pivot).normalized);
                    goal=Quaternion.FromToRotation(goal*nozzleDirection,aim)*goal;
                }
            }
            float mix=1-Mathf.Exp(-12*dt);
            held.transform.localRotation=Quaternion.Slerp(held.transform.localRotation,goal,mix);
            held.transform.localPosition=Vector3.Lerp(held.transform.localPosition,rest,mix);
            if(pouringNow)
            {
                float lift=Soil(pouring).y+.065f-held.transform.TransformPoint(nozzleLocal).y;
                if(lift>0)held.transform.position+=Vector3.up*lift;
            }
        }
        void LateUpdate()
        {
            if(!app)return;
            float dt=Time.unscaledDeltaTime;
            var pos=app.visitor.transform.position;
            float travel=Vector3.ProjectOnPlane(pos-visitorPrior,Vector3.up).magnitude;visitorPrior=pos;
            if(travel>.35f)travel=0; // entering a room from a saved view is not a footstep
            float speed=dt>0?Mathf.Clamp01(travel/(dt*2.65f)):0;
            walkWeight=Mathf.Lerp(walkWeight,speed,1-Mathf.Exp(-9*dt));
            stride=Mathf.Repeat(stride+travel*(2*Mathf.PI/1.56f),2*Mathf.PI);
            if(held&&held.activeSelf==app.Panel.IsOpen)held.SetActive(!app.Panel.IsOpen);
            if(held&&!app.Panel.IsOpen)PoseHeld(dt);
            if(stream.enabled&&pouring)PourLine(pouring);
            ClockMotion.Tick(dt,clockWorking,strokes.Count,app.eye.transform);clockWorking=false;
            foreach(var plot in plots)plot.Present(app.State.garden.Find(plot.definition.id));
        }
    }
}
