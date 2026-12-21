using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Atelier.V2
{
    public sealed partial class HoloPanel
    {
        int viewIndex;
        public int AdultViewIndex=>viewIndex;
        float? swipeStart;
        void ArchiveHeader(string tag,string title)
        {
            Text("LIVING ATELIER",50,23,650,34,20,sage);
            Text(tag,755,23,315,34,20,sage,true);
            Text(title,47,61,1030,83,53,pale);
            Paint(Rect("纸页分隔",50,154,1020,2),new Color(.28f,.38f,.33f,.46f));
        }
        void HomeArchive()
        {
            Header("VISITOR GUIDE","Quiet Canopy");
            Text("Inside the gallery",55,182,440,80,38,pale);
            Text("Follow the gold dust through the passage.\nVisit the Living Room and Window Study.",56,261,450,94,26,pale);
            if(app.plan.Residence&&app.plan.Unlocked(app.State)<3)Control("summonButterfly","Return to gallery  ·  G to guide",55,369,407,68,true);
            Control("progress","Explore and furnish",55,446,407,64);
            if(app.plan.Residence)Control("guidance",app.GuidanceEnabled?"Gallery guidance on  ·  H":"Gallery guidance hidden  ·  H",55,520,407,65);
            Control("library","Design library",531,183,532,71,true);
            Control("environment","Light and plants",531,266,532,71);
            Control("summary","Showcase",531,349,532,71);
            Control("guide","Plant care",531,432,532,71);
            Control("pause","Save and settings",531,515,532,71);
            Footer("WASD: move   ·   Shift: run   ·   Middle click: library   ·   Esc: close");
        }
        void ResidenceProgress()
        {
            Header("SPACE GUIDE","Explore and furnish");
            Text("Living Room",52,176,1000,46,30,pale);
            Text("The sofa, rug and split table share one axis. Explore at your own pace.",60,224,980,40,23,sage);
            Text("Window Study",52,275,1000,46,30,pale);
            Text("Aim at the desk, side table or plant shelf. Press E to study its layout.",60,323,980,40,23,sage);
            Text("Family Room",52,374,1000,46,30,pale);
            int count=app.plan.Count(app.State,2),total=app.plan.Required(2);
            Text($"Placed {count} / {total} pieces  ·  Start with the plants and their supports",60,421,998,38,23,sage);
            var next=GuidanceRules.Recommend(app.plan,app.State,app.Catalog,item=>
                (app.State.selectedCatalogIds.Contains(item.id)||app.State.reservedRoomPlants.Any(p=>p.plantId==item.id)||
                 app.State.reservedRoomPieces.Any(p=>p.itemId==item.id&&string.IsNullOrEmpty(p.targetSlot)))&&app.Drag.LibraryRestriction(item)==null);
            var suggestion=next.HasValue?GuidanceCopy.Practice(next.Value,app.Catalog[next.Value.target.itemId],count,total,
                app.State.garden.canUnlocked,app.State.garden.clockUnlocked):
                new GuidanceCopy("",count>=total?"The east workshop is open":"Match the remaining ghosts",count>=total?"Keep refining. Esc → Save and settings to save your work.":"Find the matching plant and its shelf, then place the other furniture.");
            Text(suggestion.action,60,463,HelpGuideCopy.RecommendationWidth,HelpGuideCopy.RecommendationHeight,HelpGuideCopy.RecommendationSize,pale);
            Text(suggestion.detail,60,507,HelpGuideCopy.RecommendationWidth,HelpGuideCopy.RecommendationDetailHeight,HelpGuideCopy.RecommendationDetailSize,sage);
            Control("library","Open design library",60,568,410,58,true);
            Footer("Middle click: library   ·   Q / E: category   ·   Right click: cancel");
        }
        void BotanicalGuide()
        {
            Header("CARE GUIDE","Grow and collect a piece");
            for(int i=0;i<HelpGuideCopy.Cultivation.Length;i++)
            {
                var row=HelpGuideCopy.Cultivation[i];float y=HelpGuideCopy.StartY+i*HelpGuideCopy.RowPitch;
                Text(row.title,54,y,192,HelpGuideCopy.TitleHeight,HelpGuideCopy.TitleSize,pale);
                Text(row.action,264,y,HelpGuideCopy.BodyWidth,HelpGuideCopy.ActionHeight,HelpGuideCopy.ActionSize,pale);
                Text(row.result,264,y+HelpGuideCopy.ActionHeight,HelpGuideCopy.BodyWidth,HelpGuideCopy.ResultHeight,HelpGuideCopy.ResultSize,sage);
            }
            Footer("Tools: west nursery   ·   Look away to pause time   ·   Right click: back");
        }
        void BotanicalInfo(ItemDefinition d)
        {
            var b=d.botany;Header("BOTANICAL COLLECTION",d.title);
            var images=b.adultViews;viewIndex=Mathf.Clamp(viewIndex,0,images.Length-1);
            var imageHit=Control("adultPhoto",null,50,191,466,275);
            var frame=Rect("成年实拍",51,192,464,273);var raw=frame.gameObject.AddComponent<RawImage>();
            raw.texture=images[viewIndex];raw.raycastTarget=false;
            Text(new[]{"Mature · Whole plant","Mature · Side view","Mature · Leaves and flowers"}[viewIndex],51,467,465,42,24,sage,true);
            Control("photoPrev","Previous",50,511,143,54);Control("photoNext","Next",371,511,145,54);
            Text((viewIndex+1)+"   /   "+images.Length,196,511,171,54,25,pale,true);
            var note=ExhibitNotes.Plants[d.id];
            Text("<i>"+b.latin+"</i>",548,173,524,46,29,sage);
            SectionHeading("Habitat",548,225,524);
            Paragraph(note.habitat,548,270,524,76,25);
            SectionHeading("Growth and flowering",548,352,524);
            Paragraph(note.cycle,548,397,524,96,25);
            SectionHeading("Propagation",548,500,524);
            Paragraph(note.propagation,548,545,524,88,25);
            var instance=app.State.Plant(app.InspectInstance);
            if(instance!=null&&app.plan.CanPick(instance.targetSlot))Control("remove","Remove",50,585,143,45);
            if(app.nursery.CanCertifyWorkshop(app.InspectInstance,d))Control("certifyWorkshop","Collect mature",207,585,270,45,true);
            if(app.InspectInstance==null && (app.FromLibrary?app.FromWorkshopSample||app.Drag.LibraryRestriction(d)==null:
                app.nursery.ReadyToCollect(d)||app.nursery.CanTakeForWorkshop(d)))
            {
                var backdrop=Rect("可抓取成年标本",243,568,124,76);
                var care=app.FromLibrary?app.Drag.LibraryGrowth(d,app.FromWorkshopSample):app.State.garden.Find(d.id);
                var mount=Mini(d,305,606,72,148,(int)BotanicalCycle.Stage(care,d.botany.days));Grabbable("grab",mount,backdrop);
            }
            Footer("Select an arrow or swipe the image   ·   Right click to return");
        }
        internal static readonly string[] LegacyFusion={"F03","F04","H01","H02"};
        void FusionArchive()
        {
            Header("LIVING FURNITURE","Legacy collection");
            Text("Earlier room and design pieces. Click a name to collect.",52,190,990,62,29,pale);
            for(int i=0;i<LegacyFusion.Length;i++)
            {
                var id=LegacyFusion[i];Control("archive:"+id,app.Catalog[id].title+(app.State.selectedCatalogIds.Contains(id)?" · Collected":""),
                    52+(i%2)*510,290+(i/2)*104,474,77);
            }
            Footer("Middle click or right click: back");
        }
        void FusionInfo(ItemDefinition d)
        {
            Header("LIVING FURNITURE",d.title);
            var c=app.InspectInstance==null?(app.FromLibrary?app.Drag.LibraryGrowth(d,app.FromWorkshopSample):app.State.garden.Find(d.id)):app.State.Piece(app.InspectInstance)?.cultivation;
            var backdrop=Rect("共生作品展样",50,184,395,284);
            bool locked=app.LockedInstance(app.InspectInstance);
            var mount=Mini(d,247,324,240,165,2,c?.age);
            if(!locked&&(app.InspectInstance!=null||(app.FromLibrary?app.FromWorkshopSample||app.Drag.LibraryRestriction(d)==null:
                app.nursery.ReadyToCollect(d)||app.nursery.CanTakeForWorkshop(d))))
                Grabbable("grab",mount,backdrop);
            var notes=ExhibitNotes.Objects[d.id];
            SectionHeading("Design concept",473,182,592);
            Paragraph(notes.text,473,232,592,155,27);
            SectionHeading("Materials",473,396,592);
            Paragraph(d.materials,473,447,592,55,25);
            Control("fusionArchive","Legacy collection",50,517,395,67);
            if(d.fusion==FusionForm.Lamp&&!locked)
            {
                bool on=app.State.Piece(app.InspectInstance)?.lampEnabled??!app.State.garden.fusionLampOff;
                Control("fusionLamp",on?"Light: on":"Light: off",474,517,350,67,on);
            }
            if(d.fusion==FusionForm.Washstand&&!locked)
            {
                bool on=app.State.Piece(app.InspectInstance)?.tapOn??app.State.garden.fusionTapOn;
                Control("fusionTap",on?"Turn tap off":"Turn tap on",474,517,350,67);
            }
            if(app.InspectInstance!=null&&app.plan.CanPick(app.State.Piece(app.InspectInstance)?.targetSlot))Control("remove","Remove",851,517,203,67);
            if(app.nursery.CanCertifyWorkshop(app.InspectInstance,d))Control("certifyWorkshop","Collect mature",474,588,345,48,true);
            Footer("Right click to return");
        }
        public bool BotanicalAction(string key)
        {
            if(key!="photoPrev"&&key!="photoNext"&&key!="adultPhoto")return false;
            if(key!="adultPhoto")
            {
                app.Foley?.Play("page",app.eye.transform.position,.23f);
                var views=app.Catalog[app.InspectItem].botany.adultViews;
                viewIndex=(viewIndex+(key=="photoPrev"?views.Length-1:1))%views.Length;Draw();
            }
            return true;
        }
        public void Swipe(Ray ray,Mouse mouse)
        {
            var hit=Get("adultPhoto");if(!hit)return;
            var rt=(RectTransform)hit.transform;
            if(!new Plane(rt.forward,rt.position).Raycast(ray,out float distance))return;
            float x=rt.InverseTransformPoint(ray.GetPoint(distance)).x;
            if(mouse.leftButton.wasPressedThisFrame)swipeStart=x;
            if(!mouse.leftButton.wasReleasedThisFrame)return;
            if(swipeStart.HasValue && Mathf.Abs(x-swipeStart.Value)>rt.rect.width*.14f)
                BotanicalAction(x<swipeStart.Value?"photoNext":"photoPrev");
            swipeStart=null;
        }
    }
}
