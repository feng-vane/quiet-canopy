using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Atelier
{
    // Learning records belong to the save, not to wall-clock time or a fixed route.
    [Serializable] public sealed class GuidanceJournal
    {
        public bool moved,looked,collected,placed,openedLibrary,studied,watered,matureCollected;
        public bool visitedLounge,visitedStudy;
        public List<string> observedPlantSlots=new List<string>();
    }
}

namespace Atelier.V2
{
    public enum GuidanceStep { Move, Look, Collect, ReturnToRoom, OpenLibrary, Place, Study, TakeCan, Water, TakeClock, Grow, CollectPlant, Practice, Complete }

    public struct GuidanceContext
    {
        public bool moved,looked,collected,placed,openedLibrary,careNearby,studied,watered,mature,matureCollected;
        public bool canUnlocked,clockUnlocked,inPractice,hasPlaceableCollection,practiceComplete;
    }

    public enum PracticeAction { Install, Collect, Study, Water, Grow, CollectMature }
    public readonly struct PracticeRecommendation
    {
        public readonly TargetSlot target;
        public readonly PracticeAction action;
        public PracticeRecommendation(TargetSlot target,PracticeAction action){this.target=target;this.action=action;}
    }

    public sealed class GuidanceFocus
    {
        public string Current{get;private set;}
        string pending;float since;
        public void Select(string id){Current=id;pending=null;}
        public string Observe(string id,float now)
        {
            if(id==null||id==Current){pending=null;return Current;}
            if(pending!=id){pending=id;since=now;}
            else if(now-since>=.6f)Select(id);
            return Current;
        }
    }

    public sealed class GuidanceFeedback
    {
        int previous=-1;string message;float remaining;
        public string Message=>remaining>0?message:null;
        public void Reset(){previous=-1;message=null;remaining=0;}
        public void Observe(int milestones,int count)
        {
            var learned=previous<0?null:GuidanceRules.SuccessMessage(previous,milestones);
            if(learned!=null){message=learned+"    ·    "+count+" / 6";remaining=3;}
            previous=milestones;
        }
        public void AdvanceVisibleTime(float seconds){remaining=Mathf.Max(0,remaining-Mathf.Max(0,seconds));}
    }

    public sealed class GuidanceVisibility
    {
        float toolLastSeen=float.NegativeInfinity;
        public bool ShowAfterTool(bool focused,float now)
        {
            if(focused){toolLastSeen=now;return false;}
            return now-toolLastSeen>=.2f;
        }
    }

    public readonly struct GuidanceCopy
    {
        public readonly string title,action,detail;
        public GuidanceCopy(string title,string action,string detail){this.title=title;this.action=action;this.detail=detail;}
        public static GuidanceCopy Practice(PracticeRecommendation next,ItemDefinition item,int count,int required,bool canUnlocked,bool clockUnlocked)
        {
            string title=$"Family Room    ·    {count} / {required}";
            string name=item.id+" "+item.title;
            switch(next.action)
            {
                case PracticeAction.Install:return new GuidanceCopy(title,"Place "+name,"Middle click: library. Drag to its outline.");
                case PracticeAction.Collect:return new GuidanceCopy(title,"Collect "+name,"Furniture gallery · Hold, then drag to the tray.");
                case PracticeAction.Study:return new GuidanceCopy(title,"Grow "+name,GuidanceRules.SpecimenLocation(item)+" · Click this piece to read its profile.");
                case PracticeAction.Water:return new GuidanceCopy(title,"Next: "+name,canUnlocked?"Q: take the can. Aim and hold left for 4s.":"Take the can at the care bench, then water it.");
                case PracticeAction.Grow:return new GuidanceCopy(title,"Next: "+name,clockUnlocked?"Aim away, press E. Aim at it and scroll forward.":"Take the hourglass, then aim and scroll forward.");
                default:return new GuidanceCopy(title,"Collect "+name,"Mature · Hold, then drag to the collection tray.");
            }
        }
        public static GuidanceCopy For(GuidanceStep step,string plantName,string location,string candidate,string target,int count,int required,bool inWorkshop=false)
        {
            switch(step)
            {
                case GuidanceStep.Move:return new GuidanceCopy("Enter the gallery","W A S D  Walk around","Explore rooms 1 and 2. Furnish room 3.");
                case GuidanceStep.Look:return new GuidanceCopy("Look around the room","Move the mouse to look around","Shift: walk faster · Esc: handbook");
                case GuidanceStep.Collect:return new GuidanceCopy("Collect your first piece","Aim at a gallery piece. Hold left.",candidate!=null?"Try: "+candidate:"Choose a piece in the furniture gallery.");
                case GuidanceStep.ReturnToRoom:return new GuidanceCopy("Return to the Family Room","Find the matching outline in room 3.","Your copy is in the library. The exhibit stays.");
                case GuidanceStep.OpenLibrary:return new GuidanceCopy("Open your collection","Middle click to open the library","Family Room · Q / E: change category");
                case GuidanceStep.Place:return new GuidanceCopy("Place your collected piece","Open the library. Hold and drag a model.",target!=null?"Aim at: "+target:"Scroll to rotate. Release when snapped.");
                case GuidanceStep.Study:return new GuidanceCopy("Grow your first plant","Click a young plant to read its profile.",location);
                case GuidanceStep.TakeCan:return new GuidanceCopy("Prepare to water","Click the can on the care bench.","West nursery · Pick it up to unlock Q.");
                case GuidanceStep.Water:return new GuidanceCopy("Water the plant you studied","Press Q for the can, then aim at it.",plantName+" · Hold left for 4s");
                case GuidanceStep.TakeClock:return new GuidanceCopy("Watered and ready to grow","Click the hourglass on the care bench.","After first pickup: aim away and press E.");
                case GuidanceStep.Grow:return new GuidanceCopy("Watch it grow","Aim away and press E, then aim at it.",plantName+" · Scroll forward or back");
                case GuidanceStep.CollectPlant:return new GuidanceCopy("Collect your mature piece","Put the tool away. Hold the mature piece.","Release over the tray to add it to your library.");
                case GuidanceStep.Practice:return new GuidanceCopy("Finish the Family Room",$"{count} / {required} pieces placed","Start with the plant outlines and their supports.");
                default:return new GuidanceCopy(inWorkshop?"Create your own space":"Creative Studio unlocked",inWorkshop?"Middle click: library. Arrange freely.":"Head east to design your own space.","Esc → Save & System to save your work.");
            }
        }
    }

    public static class GuidanceTypography
    {
        public const float Width=540,Height=236,TextWidth=Width-40;
        public const float TitleSize=26,TitleHeight=48,ActionSize=23,ActionHeight=44,DetailSize=17,DetailHeight=34;
        public const float HeaderSize=16,HeaderHeight=30,FooterSize=15,FooterHeight=30;
    }

    public static class GuidanceRules
    {
        public static bool HasLibraryEntry(DesignDocument state,string id)=>state.selectedCatalogIds.Contains(id)||
            state.reservedRoomPlants.Any(p=>p.plantId==id)||state.reservedRoomPieces.Any(p=>p.itemId==id&&string.IsNullOrEmpty(p.targetSlot));
        public static PracticeRecommendation? Recommend(SpatialPlan plan,DesignDocument state,IDictionary<string,ItemDefinition> catalog,Func<ItemDefinition,bool> canTake)
        {
            // A completed portable support may have moved away. Its dependent plant still needs a real surface.
            var missing=plan.slots.Where(s=>s.room==2&&!s.installed&&plan.NeedsPlacement(state,s)).ToArray();
            bool Supported(TargetSlot s)=>!s.onSupport||SpatialPlan.Occupied(state,s.parentSlot);
            bool SupportsAnother(TargetSlot s)=>missing.Any(p=>p.onSupport&&p.parentSlot==s.id);
            // A wall pot is the first matching lesson. Only introduce its support when the
            // specimen is ready to install, then return directly to the pot.
            var pot=missing.Where(s=>catalog[s.itemId].IsPlant)
                .OrderByDescending(s=>!string.IsNullOrEmpty(plan.Slot(s.parentSlot)?.wallId)).FirstOrDefault();
            if(pot!=null)
            {
                if(!canTake(catalog[pot.itemId]))return Cultivate(pot,state,catalog[pot.itemId]);
                var next=Supported(pot)?pot:plan.Slot(pot.parentSlot);
                if(next!=null)return new PracticeRecommendation(next,canTake(catalog[next.itemId])?PracticeAction.Install:PracticeAction.Collect);
            }
            var ordered=missing.OrderByDescending(SupportsAnother).ToArray();
            var target=ordered.FirstOrDefault(s=>Supported(s)&&canTake(catalog[s.itemId]));
            if(target!=null)return new PracticeRecommendation(target,PracticeAction.Install);
            target=ordered.FirstOrDefault(s=>Supported(s)&&!catalog[s.itemId].HasCultivation);
            if(target!=null)return new PracticeRecommendation(target,PracticeAction.Collect);
            target=ordered.FirstOrDefault(s=>Supported(s)&&catalog[s.itemId].HasCultivation);
            if(target==null)return null;
            return Cultivate(target,state,catalog[target.itemId]);
        }
        static PracticeRecommendation Cultivate(TargetSlot target,DesignDocument state,ItemDefinition item)
        {
            var care=state.garden.Find(item.id);
            var action=care?.studied!=true?PracticeAction.Study:
                BotanicalCycle.Stage(care,item.botany.days)==GrowthStage.Mature?PracticeAction.CollectMature:
                BotanicalCycle.WateredToMaturity(care,item.botany.days)?PracticeAction.Grow:PracticeAction.Water;
            return new PracticeRecommendation(target,action);
        }

        public static int Milestones(GuidanceJournal s)=>
            (s.moved&&s.looked||s.collected||s.studied?1:0)|(s.collected?2:0)|(s.placed?4:0)|(s.studied?8:0)|(s.watered?16:0)|(s.matureCollected?32:0);
        public static string SuccessMessage(int previous,int current)
        {
            int learned=current&~previous;
            if((learned&32)!=0)return "Mature piece collected";
            if((learned&16)!=0)return "Fully watered";
            if((learned&8)!=0)return "Profile read";
            if((learned&4)!=0)return "First piece placed";
            if((learned&2)!=0)return "Piece collected";
            return (learned&1)!=0?"Movement learned":null;
        }

        public static GuidanceStep Next(GuidanceContext s)
        {
            if(s.practiceComplete)return GuidanceStep.Complete;
            // Existing accomplishments skip basic movement instructions on resumed saves.
            bool experienced=s.collected||s.placed||s.studied||s.hasPlaceableCollection;
            if(!experienced&&!s.moved)return GuidanceStep.Move;
            if(!experienced&&!s.looked)return GuidanceStep.Look;
            if(!s.placed&&s.inPractice&&s.hasPlaceableCollection)return s.openedLibrary?GuidanceStep.Place:GuidanceStep.OpenLibrary;
            if(!s.matureCollected&&(s.careNearby||s.placed||s.studied))
            {
                if(!s.studied)return GuidanceStep.Study;
                if(s.mature)return GuidanceStep.CollectPlant;
                if(!s.watered)return s.canUnlocked?GuidanceStep.Water:GuidanceStep.TakeCan;
                return s.clockUnlocked?GuidanceStep.Grow:GuidanceStep.TakeClock;
            }
            if(!s.placed)
            {
                if(!s.hasPlaceableCollection)return GuidanceStep.Collect;
                if(!s.inPractice)return GuidanceStep.ReturnToRoom;
                return s.openedLibrary?GuidanceStep.Place:GuidanceStep.OpenLibrary;
            }
            return GuidanceStep.Practice;
        }

        public static bool HasMatureCollection(DesignDocument state,IEnumerable<ItemDefinition> catalog)=>
            catalog.Any(item=>item.HasCultivation&&NurseryGallery.Earned(state,item));

        public static string SpecimenLocation(ItemDefinition item)=>item.IsPlant?"West nursery":"Furniture gallery";

        // All three stages must describe one specimen; another plant's water is not credit.
        public static void ReadPlant(ref GuidanceContext state, Cultivation care, int days)
        {
            state.studied=care?.studied==true;
            state.watered=BotanicalCycle.WateredToMaturity(care,days);
            state.mature=BotanicalCycle.Stage(care,days)==GrowthStage.Mature;
        }
    }

    internal sealed class OnboardingGuide
    {
        const string Preference="Atelier.Residence.GuidanceHidden";
        readonly SpatialAtelier app;
        readonly SpatialCues cues;
        readonly Dictionary<string,Exhibit> samples;
        Vector3? destination;
        string command;
        InputSymbol control;
        Vector3 previousPosition;
        Quaternion previousView;
        float walked,turned,nextRefresh;
        int currentVisit=-1;
        GuidanceStep current;
        float watchSince;
        string watching;
        readonly GuidanceVisibility visibility=new GuidanceVisibility();
        PracticeRecommendation? recommendation;
        bool initialized,captureHidden,hidden,castRequested;
        internal Vector3? Destination=>destination;
        public bool Enabled=>!hidden;
        public bool ProvidesActions=>Enabled&&current!=GuidanceStep.Complete;

        public OnboardingGuide(SpatialAtelier owner)
        {
            app=owner;hidden=!app.TestRun&&PlayerPrefs.GetInt(Preference,0)!=0;
            previousPosition=app.visitor.transform.position;previousView=app.eye.transform.rotation;
            samples=UnityEngine.Object.FindObjectsOfType<Exhibit>().Where(e=>e.isSample)
                .GroupBy(e=>e.itemId).ToDictionary(g=>g.Key,g=>g.First());
            cues=new SpatialCues(app);
        }

        public void Toggle()
        {
            hidden=!hidden;
            if(!app.TestRun){PlayerPrefs.SetInt(Preference,hidden?1:0);PlayerPrefs.Save();}
            if(hidden)cues.Hide();else cues.Pulse();
            app.Say(hidden?"Guide hidden. Press H or use the main menu to restore it.":"Guide enabled. Continue from your current progress.",3);
        }
        public void RequestFlight()
        {
            if(hidden)Toggle();
            castRequested=true;
        }
        public void CaptureVisibility(bool show){captureHidden=!show;if(!show)cues.Hide();}
        public void RestoreProgress()
        {
            cues.ResetFlight();castRequested=false;watching=null;walked=turned=0;nextRefresh=0;initialized=false;currentVisit=-1;
            previousPosition=app.visitor.transform.position;previousView=app.eye.transform.rotation;
        }

        public void Tick(bool inputAllowed)
        {
            if(app.State?.garden==null)return;
            var journal=app.State.garden.guidance??(app.State.garden.guidance=new GuidanceJournal());
            var pos=app.visitor.transform.position;var rotation=app.eye.transform.rotation;
            float distance=Vector3.Distance(pos,previousPosition),angle=Quaternion.Angle(rotation,previousView);
            // Only physical player input counts. Camera previews and teleporting do not.
            var keys=Keyboard.current;var mouse=Mouse.current;
            if(inputAllowed&&app.Mode==SpatialMode.Explore&&!app.Panel.IsOpen)
            {
                bool walking=keys!=null&&(keys.wKey.isPressed||keys.aKey.isPressed||keys.sKey.isPressed||keys.dKey.isPressed);
                if(walking&&distance<.6f)walked+=distance;
                if(mouse!=null&&mouse.delta.ReadValue().sqrMagnitude>.01f&&angle<40)turned+=angle;
                journal.moved|=walked>=1.25f;journal.looked|=turned>=35;
            }
            previousPosition=pos;previousView=rotation;
            if(app.Panel.Page==PanelPage.Library&&app.Panel.IsOpen)journal.openedLibrary=true;
            if(Time.unscaledTime>=nextRefresh)
            {
                nextRefresh=Time.unscaledTime+.2f;Refresh(journal);
            }
            bool clearOfTool=visibility.ShowAfterTool(app.nursery.FocusedStation()!=null,Time.unscaledTime);
            bool guideMode=app.Mode==SpatialMode.Explore||app.Mode==SpatialMode.Placement;
            if(captureHidden||!inputAllowed||!guideMode||app.Panel.IsOpen||app.Before||current==GuidanceStep.Complete||!app.doors[2].activeSelf)
            {cues.Hide();return;}
            if(keys!=null&&keys.gKey.wasPressedThisFrame)RequestFlight();
            if(hidden){cues.Hide();return;}
            if(castRequested){cues.Pulse(true);castRequested=false;}
            bool showKeys=clearOfTool&&!app.Drag.HasGhost&&!app.nursery.HasCan&&!app.nursery.HasClock&&!app.nursery.DialActive;
            cues.Draw(current,destination,command,control,showKeys);
        }

        void Refresh(GuidanceJournal journal)
        {
            var state=app.State;var garden=state.garden;int room=app.plan.RoomAt(app.visitor.transform.position);
            if(currentVisit>=0&&(currentVisit!=room||app.Panel.IsOpen&&app.Panel.Page==PanelPage.Inspect))currentVisit=-1;
            if(app.Mode==SpatialMode.Explore&&!app.Panel.IsOpen&&!app.Before&&!captureHidden)
            {
                if(room==0&&!journal.visitedLounge||room==1&&!journal.visitedStudy)currentVisit=room;
                journal.visitedLounge|=room==0;journal.visitedStudy|=room==1;
            }
            journal.collected|=app.Catalog.Keys.Any(id=>GuidanceRules.HasLibraryEntry(state,id));
            journal.placed|=app.plan.Count(state,2)>0;
            journal.studied|=garden.specimens.Any(c=>c.studied);
            journal.watered|=garden.specimens.Any(c=>app.Catalog.TryGetValue(c.id,out var item)&&item.HasCultivation&&BotanicalCycle.WateredToMaturity(c,item.botany.days));
            journal.matureCollected|=GuidanceRules.HasMatureCollection(state,app.Catalog.Values);
            recommendation=GuidanceRules.Recommend(app.plan,state,app.Catalog,item=>GuidanceRules.HasLibraryEntry(state,item.id)&&app.Drag.LibraryRestriction(item)==null);
            var lastCommand=command;
            Vector3? SamplePosition(string id)
            {
                if(id==null||!samples.TryGetValue(id,out var sample)||!sample)return null;
                var bounds=sample.GetComponent<Collider>().bounds;
                return new Vector3(bounds.center.x,bounds.max.y+.24f,bounds.center.z)+
                    (app.Catalog[id].wallMounted?sample.transform.forward*.22f:Vector3.zero);
            }
            Vector3 OverSlot(TargetSlot slot)
            {
                var item=app.Catalog[slot.itemId];
                var outwards=Quaternion.Euler(0,slot.yaw,0)*Vector3.forward;
                return slot.position+Vector3.up*(item.wallMounted?item.mountHeights.y+.24f:item.height+.24f)+
                    (item.wallMounted?outwards*(item.footprint.y*.70f+.20f):Vector3.zero);
            }
            Vector3 ToolTop(GameObject tool)
            {
                var bounds=SpatialVisual.BoundsOf(tool);
                return new Vector3(bounds.center.x,bounds.max.y+.22f,bounds.center.z);
            }
            current=GuidanceStep.Practice;control=InputSymbol.None;
            var remainingPot=app.plan.slots.Where(s=>s.room==2&&!s.installed&&app.Catalog[s.itemId].IsPlant&&app.plan.NeedsPlacement(state,s))
                .OrderByDescending(s=>!string.IsNullOrEmpty(app.plan.Slot(s.parentSlot)?.wallId)).FirstOrDefault();
            bool tour=(journal.observedPlantSlots==null||journal.observedPlantSlots.Count==0)&&!journal.collected&&!journal.studied&&!journal.placed&&room!=2&&
                (currentVisit>=0||!journal.visitedLounge||!journal.visitedStudy);
            if(app.plan.Unlocked(state)>=3||!recommendation.HasValue){
                destination=null;current=GuidanceStep.Complete;command=null;
            }
            else if(tour){
                int nextRoom=currentVisit>=0?currentVisit:journal.visitedLounge?1:0;
                var exhibit=nextRoom==0?app.plan.Slot("L-sofa"):app.plan.slots.First(s=>s.room==1&&s.itemId=="F09");
                destination=OverSlot(exhibit);
                command=nextRoom==0?"Visit the Living Room":"Visit the Window Study";
                if(currentVisit>=0&&app.Mode==SpatialMode.Explore&&app.LookAtExhibit() is Exhibit viewed&&
                   !viewed.isSample&&Dwelled("tour:"+currentVisit))currentVisit=-1;
                else if(!app.LookAtExhibit())watching=null;
            }
            else if(remainingPot!=null&&!(journal.observedPlantSlots??=new List<string>()).Contains(remainingPot.id)){
                current=GuidanceStep.ReturnToRoom;destination=OverSlot(remainingPot);
                command=room==2?"Remember the leaves, then find a match":"Study the plant outlines in the Family Room";
                if(room==2&&app.Mode==SpatialMode.Explore&&app.Targets.HintTarget==remainingPot.id){
                    if(Dwelled(remainingPot.id)){
                        journal.observedPlantSlots.Add(remainingPot.id);watching=null;

                    }
                }else watching=null;
            }
            else{
                var rec=recommendation.Value;var item=app.Catalog[rec.target.itemId];
                destination=rec.action==PracticeAction.Install?OverSlot(rec.target):SamplePosition(item.id);
                command=GuidanceCopy.Practice(rec,item,app.plan.Count(state,2),app.plan.Required(2),garden.canUnlocked,garden.clockUnlocked).action;
                switch(rec.action){
                    case PracticeAction.Study:command="Compare mature specimen  ·  "+item.title;control=InputSymbol.Left;break;
                    case PracticeAction.Water:
                        if(!garden.canUnlocked){destination=ToolTop(app.nursery.can.gameObject);command="Pick up the can at the care bench";}
                        else{command="Water  ·  "+item.title;control=app.nursery.HasCan?InputSymbol.HoldLeft:InputSymbol.Q;}
                        break;
                    case PracticeAction.Grow:
                        if(!garden.clockUnlocked){destination=ToolTop(app.nursery.clock.gameObject);command="Pick up the hourglass at the care bench";}
                        else{command="Grow  ·  "+item.title;control=app.nursery.HasClock?InputSymbol.Wheel:InputSymbol.E;}
                        break;
                    case PracticeAction.Install:control=InputSymbol.Middle;break;
                    default:control=InputSymbol.HoldLeft;break;
                }
            }
            if(!initialized||command!=lastCommand){cues.Pulse();initialized=true;}
            if(app.Mode==SpatialMode.Placement&&app.Drag.Item!=null)
            {
                var slot=app.plan.slots.FirstOrDefault(s=>s.room==2&&!s.installed&&s.itemId==app.Drag.Item&&app.plan.NeedsPlacement(state,s));
                if(slot!=null)destination=OverSlot(slot);
            }
        }
        bool Dwelled(string id)
        {
            if(watching!=id){watching=id;watchSince=Time.unscaledTime;}
            return Time.unscaledTime-watchSince>=1.25f;
        }
        public void Dispose()=>cues.Dispose();
    }
}
