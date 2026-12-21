using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Atelier.V2
{
    public enum PanelPage { Closed, Home, Inspect, Library, Receive, Environment, Progress, Summary, Pause, Guide, FusionArchive }
    public sealed class HoloHit : MonoBehaviour
    {
        public string key;public TMP_Text label;public Image face;public Color baseColor;
        public Camera observer;public Collider[] modelSurfaces;
        public Vector3 Point
        {
            get
            {
                if(modelSurfaces==null)return transform.TransformPoint(GetComponent<BoxCollider>().center);
                Vector3 eye=observer.transform.position;
                foreach(var surface in modelSurfaces)
                {
                    var b=surface.bounds;
                    for(int i=0;i<5;i++)
                    {
                        Vector3 target=b.center+(i==0?Vector3.zero:i==1?Vector3.up*b.extents.y*.4f:i==2?Vector3.down*b.extents.y*.4f:i==3?observer.transform.right*b.extents.magnitude*.17f:-observer.transform.right*b.extents.magnitude*.17f);
                        if(surface.Raycast(new Ray(eye,(target-eye).normalized),out var hit,5))return hit.point;
                    }
                }
                return modelSurfaces[0].bounds.center;
            }
        }
    }
    public sealed partial class HoloPanel
    {
        const float Unit=.00125f;
        const int W=1120,H=720;
        readonly SpatialAtelier app;
        readonly Transform anchor;
        readonly HoloForeground foreground;
        readonly TMP_FontAsset headingFace;
        RectTransform canvas;CanvasGroup reveal;Renderer diffuser;readonly MaterialPropertyBlock glassFade=new MaterialPropertyBlock();
        readonly Dictionary<string,HoloHit> targets=new Dictionary<string,HoloHit>();
        readonly RaycastHit[] clearanceHits=new RaycastHit[48];
        readonly Collider[] clearanceOverlaps=new Collider[48];
        readonly Color pale=new Color(.94f,.95f,.86f),sage=new Color(.70f,.80f,.65f),button=new Color(.22f,.32f,.27f,.93f);
        HoloHit highlighted;
        float openedAt,pageAt,offAxis,baseScale=1,inspectYaw=152,inspectZoom=1;string previewFinish="Natural";
        GameObject departing;
        public float GlassOpacity {get;private set;}
        public float ContentOpacity=>reveal?reveal.alpha:0;
        Transform inspectModel;
        public PanelPage Page{get;private set;}
        public CatalogueWing Category=CatalogueWing.Furniture;public int PageIndex;
        public bool IsOpen=>Page!=PanelPage.Closed;
        public Transform Anchor=>anchor;
        public HoloHit Get(string key)=>targets.TryGetValue(key,out var h)?h:null;
        public HoloPanel(SpatialAtelier owner)
        {
            app=owner;headingFace=Resources.Load<TMP_FontAsset>("GalleryFonts/SourceSans3-Semibold")??app.typeface;
            foreground=new HoloForeground(app.eye);anchor=new GameObject("空间面板 / 视线锚点").transform;
            if(app.nursery){pale=new Color(.105f,.17f,.15f);sage=new Color(.14f,.22f,.18f);button=new Color(.77f,.82f,.76f,.89f);}
            anchor.gameObject.SetActive(false);
        }
        void Locate(bool immediate)
        {
            var cam=app.eye.transform;
            Quaternion rotation=Quaternion.LookRotation(cam.forward,Vector3.up);
            float aspect=app.nursery?Mathf.Clamp(app.eye.aspect/1.55f,.70f,1):1;
            float distance=ClearPanelDistance(cam.position,cam.forward,rotation,aspect);
            Vector3 position=cam.position+cam.forward*distance;
            float scale=distance/1.68f*aspect;
            if(immediate){anchor.SetPositionAndRotation(position,rotation);baseScale=scale;}
            else{float f=1-Mathf.Exp(-9*Time.unscaledDeltaTime);anchor.position=Vector3.Lerp(anchor.position,position,f);anchor.rotation=Quaternion.Slerp(anchor.rotation,rotation,f);baseScale=Mathf.Lerp(baseScale,scale,f);}
        }
        bool BlocksPanel(Collider collider)=>collider&&collider!=app.visitor&&
            !collider.transform.IsChildOf(app.visitor.transform)&&!collider.transform.IsChildOf(app.eye.transform)&&
            !collider.transform.IsChildOf(anchor);
        float ClearPanelDistance(Vector3 origin,Vector3 forward,Quaternion rotation,float aspect)
        {
            const float far=1.68f,margin=.018f;const int slices=8;
            const int mask=1<<0|1<<8|1<<9|1<<SpatialPlan.FloorLayer;
            float near=Mathf.Max(.01f,app.eye.nearClipPlane),minimum=Mathf.Max(.12f,app.eye.nearClipPlane*1.6f);
            float magnification=aspect*(Page==PanelPage.Receive?1.13f:1);
            // Eight expanding swept rectangles conservatively enclose the whole viewing
            // pyramid. Unlike a ray grid they cannot miss a plinth edge between samples.
            // The sheet keeps its angular size when moved closer; depth tests stay intact.
            for(int slice=0;slice<slices;slice++)
            {
                float start=Mathf.Lerp(near,far,slice/(float)slices),end=Mathf.Lerp(near,far,(slice+1f)/slices);
                float size=end/far*magnification;
                var half=new Vector3(W*Unit*.5f*size+.008f,H*Unit*.5f*size+.008f,.004f);
                var at=origin+forward*start;
                int overlap=Physics.OverlapBoxNonAlloc(at,half,clearanceOverlaps,rotation,mask,QueryTriggerInteraction.Ignore);
                if(overlap==clearanceOverlaps.Length)return Mathf.Max(minimum,start-margin);
                for(int i=0;i<overlap;i++)if(BlocksPanel(clearanceOverlaps[i]))return Mathf.Max(minimum,start-margin);
                int count=Physics.BoxCastNonAlloc(at,half,forward,clearanceHits,rotation,end-start,mask,QueryTriggerInteraction.Ignore);
                if(count==clearanceHits.Length)return Mathf.Max(minimum,start-margin);
                float hitDistance=float.PositiveInfinity;
                for(int i=0;i<count;i++)if(BlocksPanel(clearanceHits[i].collider))hitDistance=Mathf.Min(hitDistance,clearanceHits[i].distance);
                if(!float.IsPositiveInfinity(hitDistance))return Mathf.Max(minimum,start+hitDistance-margin);
            }
            return far;
        }
        public void Open(PanelPage page,bool reanchor=false)
        {
            bool was=IsOpen;if(!was||Page!=page||reanchor)pageAt=Time.unscaledTime;
            if(departing)DesignView.Retire(departing);
            Page=page;anchor.gameObject.SetActive(true);foreground.View.enabled=true;
            if(!was||reanchor){Locate(true);openedAt=Time.unscaledTime;offAxis=0;}
            anchor.localScale=Vector3.one*baseScale*(Page==PanelPage.Receive?1.13f:1);
            Draw();
        }
        public void Close()
        {
            Page=PanelPage.Closed;highlighted=null;targets.Clear();inspectModel=null;
            if(canvas)
            {
                if(app.nursery&&reveal&&diffuser&&GlassOpacity>.01f)
                {departing=canvas.gameObject;canvas.SetParent(null,true);departing.AddComponent<FrostDeparture>().Begin(reveal,diffuser,GlassOpacity);}
                else DesignView.Retire(canvas.gameObject);
            }
            canvas=null;anchor.gameObject.SetActive(false);
        }
        public void CaptureVisibility(bool show)
        {
            anchor.gameObject.SetActive(show&&IsOpen);
            if(departing)departing.SetActive(show);
            foreground.View.enabled=show&&(IsOpen||departing);
        }
        public void Dispose()
        {
            if(departing)DesignView.Retire(departing);
            if(anchor)DesignView.Retire(anchor.gameObject);
            foreground.Dispose();
        }
        void ApplyReveal()
        {
            float elapsed=Time.unscaledTime-openedAt;
            GlassOpacity=app.nursery?Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.34f)):Mathf.SmoothStep(.10f,1,Mathf.Clamp01(elapsed/.19f));
            if(reveal)reveal.alpha=app.nursery?Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-pageAt-.055f)/.26f)):GlassOpacity;
            if(diffuser){glassFade.SetFloat("_Reveal",GlassOpacity);diffuser.SetPropertyBlock(glassFade);}
        }
        public void Tick(Ray ray,bool pressed)
        {
            if(!IsOpen){foreground.View.enabled=departing&&departing.activeInHierarchy;return;}
            
            var dir=(anchor.position-ray.origin).normalized;
            if(pressed || Hit(ray)!=null)offAxis=0;
            else if(Page!=PanelPage.Receive && Vector3.Dot(ray.direction,dir)<.43f)offAxis+=Time.unscaledDeltaTime;else if(offAxis<=.50f)offAxis=0;
            if(offAxis>.50f && !pressed && Page!=PanelPage.Receive)
            {
                Locate(false);
                if(Vector3.Dot(ray.direction,(anchor.position-ray.origin).normalized)>.995f)offAxis=0;
            }
            anchor.localScale=Vector3.one*baseScale*(Page==PanelPage.Receive?1.13f:1);
            ApplyReveal();if(GlassOpacity<1 || offAxis>.50f)Physics.SyncTransforms();
            highlight(Hit(ray));
        }
        public HoloHit Hit(Ray ray)
        {
            if(!IsOpen)return null;
            if(Physics.Raycast(ray,out var hit,4f,1<<SpatialPlan.PanelLayer,QueryTriggerInteraction.Collide))return hit.collider.GetComponentInParent<HoloHit>();
            // A narrow spatial tolerance helps with thin chair arms and leaf edges.
            if(Physics.SphereCast(ray,.007f,out hit,4f,1<<SpatialPlan.PanelLayer,QueryTriggerInteraction.Collide))
            {var near=hit.collider.GetComponentInParent<HoloHit>();if(near && near.modelSurfaces!=null)return near;}
            return null;
        }
        void highlight(HoloHit hit)
        {
            if(highlighted==hit)return;
            if(highlighted && highlighted.face)highlighted.face.color=highlighted.baseColor;
            highlighted=hit;if(hit && hit.face)hit.face.color=Color.Lerp(hit.baseColor,new Color(.63f,.71f,.50f),.42f);
        }
        RectTransform Rect(string name,float x,float y,float width,float height,Transform parent=null)
        {
            var o=new GameObject(name,typeof(RectTransform));var r=(RectTransform)o.transform;r.SetParent(parent?parent:canvas,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.sizeDelta=new Vector2(width,height);r.anchoredPosition=new Vector2(x,-y);return r;
        }
        TextMeshProUGUI Text(string text,float x,float y,float w,float h,float size,Color color,bool center=false)
        {
            var t=Rect("字 / "+text,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();t.font=app.typeface;t.text=text;t.fontSize=size;t.enableAutoSizing=true;t.fontSizeMin=size*.78f;t.fontSizeMax=size;t.color=color;
            t.alignment=center?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineJustified;t.wordWrappingRatios=.08f;t.raycastTarget=false;t.enableWordWrapping=true;return t;
        }
        void SectionHeading(string copy,float x,float y,float width)
        {
            var t=Text(copy,x,y,width,42,32,new Color(.08f,.13f,.11f));
            t.font=headingFace;t.fontSizeMin=29;t.alignment=TextAlignmentOptions.TopLeft;
        }

        TextMeshProUGUI Paragraph(string copy,float x,float y,float width,float height,float size)
        {
            var t=Text(copy,x,y,width,height,size,pale);
            t.alignment=TextAlignmentOptions.TopJustified;
            t.wordWrappingRatios=.08f;
            return t;
        }

        static Image Paint(RectTransform r,Color c){var im=r.gameObject.AddComponent<Image>();im.color=c;im.raycastTarget=false;return im;}
        HoloHit Control(string key,string label,float x,float y,float w,float h,bool primary=false)
        {
            var r=Rect(key,x,y,w,h);var color=primary?(app.nursery?new Color(.41f,.52f,.44f,.92f):new Color(.32f,.45f,.34f,.98f)):button;var face=Paint(r,color);
            r.gameObject.layer=SpatialPlan.PanelLayer;var col=r.gameObject.AddComponent<BoxCollider>();col.isTrigger=true;col.size=new Vector3(w,h,8);col.center=new Vector3(w/2,-h/2,-5);
            var hit=r.gameObject.AddComponent<HoloHit>();hit.key=key;hit.face=face;hit.baseColor=color;targets[key]=hit;
            if(label!=null)hit.label=Text(label,x+6,y,w-12,h,app.nursery?27:29,app.nursery&&primary?new Color(.99f,.98f,.91f):pale,true);
            return hit;
        }
        Transform Mini(ItemDefinition d,float cx,float cy,float pixels,float yaw,int stage=2,double? fusionAge=null)
        {
            float age=d.fusion==FusionForm.None?0:(float)(fusionAge??app.State.garden.Find(d.id)?.age??0)/d.botany.days;
            var model=SpatialVisual.Copy(d,app.Catalog["F06"],d.IsPlant,out _,stage,age);
            var b=SpatialVisual.BoundsOf(model);
            var mount=new GameObject("三维展样 "+d.id).transform;model.transform.SetParent(mount,false);model.transform.localPosition=-b.center;
            mount.SetParent(canvas,false);mount.localPosition=new Vector3(cx-W/2,H/2-cy,-105);
            mount.localRotation=Quaternion.Euler(8,yaw,0);mount.localScale=Vector3.one*(pixels/Mathf.Max(.02f,Mathf.Max(b.size.x,b.size.y,b.size.z)));
            foreach(var t in model.GetComponentsInChildren<Transform>())t.gameObject.layer=2;
            return mount;
        }
        HoloHit Grabbable(string key,Transform mount,RectTransform backdrop)
        {
            // The background is decorative. Only the rendered mesh surfaces can
            // start an item grab; hitting an empty part of the shelf does nothing.
            var marker=mount.gameObject.AddComponent<HoloHit>();marker.key=key;marker.observer=app.eye;
            marker.baseColor=button;marker.face=Paint(backdrop,button);
            var geometry=new List<Collider>();
            foreach(var mesh in mount.GetComponentsInChildren<MeshFilter>())
            {
                if(!mesh.sharedMesh)continue;
                mesh.gameObject.layer=SpatialPlan.PanelLayer;
                var collider=mesh.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=mesh.sharedMesh;
                geometry.Add(collider);
            }
            Physics.SyncTransforms();marker.modelSurfaces=geometry.OrderByDescending(c=>c.bounds.size.sqrMagnitude).ToArray();
            targets[key]=marker;return marker;
        }
        void Header(string tag,string title)
        {if(app.nursery){ArchiveHeader(tag,title);return;}Text("LIVING ATELIER     /     "+tag,46,25,1025,40,22,sage);Text(title,44,68,1028,77,54,pale);Paint(Rect("细线",48,155,1024,2),sage);}
        void Footer(string msg="Right click: back   ·   Middle click: library")
        {Text(msg,45,645,1030,54,23,sage);}
        public void Zoom(float step)
        {if(Page==PanelPage.Inspect && inspectModel){float old=inspectZoom;inspectZoom=Mathf.Clamp(inspectZoom+step*.09f,.70f,1.28f);inspectModel.localScale*=inspectZoom/old;}}
        public void ResetStudy(){inspectYaw=app.InspectItem=="F01"?202:152;inspectZoom=1;previewFinish="Natural";viewIndex=0;swipeStart=null;}
        public void NextFinish(){previewFinish=previewFinish=="Natural"?"Smoked":previewFinish=="Smoked"?"Chalk":"Natural";Draw();}
        public void Turn(int side){inspectYaw+=side*30;Draw();}
        public void Draw()
        {
            if(!IsOpen)return;
            highlight(null);targets.Clear();inspectModel=null;if(canvas)DesignView.Retire(canvas.gameObject);
            var o=new GameObject("空间面板 / "+Page,typeof(RectTransform),typeof(Canvas));canvas=(RectTransform)o.transform;canvas.SetParent(anchor,false);
            canvas.sizeDelta=new Vector2(W,H);canvas.localScale=Vector3.one*Unit;var cv=o.GetComponent<Canvas>();cv.renderMode=RenderMode.WorldSpace;cv.worldCamera=foreground.View;
            var glass=GameObject.CreatePrimitive(PrimitiveType.Quad);glass.name="扩散玻璃";glass.transform.SetParent(canvas,false);glass.transform.localPosition=Vector3.forward*3;glass.transform.localScale=new Vector3(W,H,1);
            diffuser=glass.GetComponent<Renderer>();diffuser.sharedMaterial=app.panelGlass;glass.GetComponent<Collider>().enabled=false;
            reveal=o.AddComponent<CanvasGroup>();ApplyReveal();
            switch(Page)
            {
                case PanelPage.Home:
                    if(app.nursery){HomeArchive();break;}
                    Header("SPACE GUIDE","Design desk");Text("Aim at the panel and click. The sheet stays where you opened it.",48,169,1020,62,29,pale);
                    Control("library","Design library",48,255,486,102,true);Control("progress","Practice progress",557,255,515,102);
                    Control("environment","Light and plants",48,381,486,102);Control("summary","Show your design",557,381,515,102);
                    Control("guide","How to play",48,509,486,82);Control("pause","Save and settings",557,509,486,82);Footer();break;
                case PanelPage.Guide:
                    if(app.nursery){BotanicalGuide();break;}
                    Header("VISITOR GUIDE","Your first space");
                    Text("01  Click an exhibit to inspect it; hold to take a copy.\n02  Keep holding, aim at the collection box, then release.\n03  Middle click to open your library; drag out a model.\n04  Aim at the floor, scroll to rotate, then release.\n05  Complete the three rooms to unlock the east workshop.",48,187,1018,357,30,pale);
                    Control("progress","View current task",48,551,490,68,true);Footer("WASD: move   ·   Right click: cancel   ·   Esc: menu");break;
                case PanelPage.Receive:
                    Header("COLLECTION","Move into the box");
                    Text("Keep holding left click.\nAim at the box on the right, then release to collect.",55,230,478,234,34,pale);
                    Control("receive","↓  Release to collect",605,216,421,296,true);
                    Footer("Release outside or right click to cancel. The original stays on display.");break;
                case PanelPage.Library: Library();break;
                case PanelPage.FusionArchive: FusionArchive();break;
                case PanelPage.Inspect: Inspect();break;
                case PanelPage.Progress:
                    if(app.plan.Residence){ResidenceProgress();break;}
                    Header("SPACE PRACTICE","Practice progress");int unlock=app.plan.Unlocked(app.State);
                    for(int i=0;i<3;i++)
                    {
                        var missing=app.plan.slots.Where(s=>s.room==i && !SpatialPlan.Done(app.State,s.id)).Select(s=>app.Catalog[s.itemId].title).GroupBy(t=>t).Select(g=>g.Count()>1?g.Key+" ×"+g.Count():g.Key);
                        Text($"0{i+1}  {app.plan.rooms[i].title}  ·  {app.plan.Count(app.State,i)}/{app.plan.Required(i)}  {(!missing.Any()?"Complete":i<=unlock?"Available":"Locked")}",48,171+i*134,1020,47,32,pale);
                        Text(app.plan.rooms[i].lesson+"\nTo place: "+(missing.Any()?string.Join(", ",missing):"Everything is in place"),48,220+i*134,1030,78,22,sage);
                    }
                    Footer(unlock==3?"Workshop unlocked. Enter through the east door.":"Use the north entrance and follow the courtyard to the practice rooms.");break;
                case PanelPage.Environment:
                    Header("MATERIAL AND LIGHT","Set the atmosphere");
                    Control("morning","Morning",48,187,482,96,app.State.environmentPresetId=="Morning");Control("dusk","Dusk",555,187,516,96,app.State.environmentPresetId=="Dusk");
                    Control("plaster","Warm plaster",48,304,482,86);Control("stone","Light stone",555,304,516,86);
                    Control(app.nursery?"guide":"growth",app.nursery?"Plant care guide":"Preview growth",48,410,482,84,true);Control("volume","Volume  "+Mathf.RoundToInt(app.environment.volume*100)+"%",555,410,516,84);
                    Text(app.nursery?"Use the watering can and hourglass at the west nursery to grow plants. Morning and dusk only change the viewing light.":"Inspect a planted specimen and hold Water for 1.5 seconds. Viewing time does not change its long-term light exposure.",48,516,1015,93,26,sage);Footer();break;
                case PanelPage.Summary:
                    Header("DESIGN ARCHIVE","Workshop showcase");
                    Text($"Furniture {app.FreePieces} / 14    Plants {app.FreePlants} / 8\n{(app.Before?"Original studio":"Current design")}",48,178,1020,114,31,pale);
                    Control("lens","Next viewpoint",48,323,480,86);Control("compare",app.Before?"Show my design":"Compare with empty",555,323,516,86);
                    Control("photo","Export scene PNG",48,433,480,86,true);Control("photoUI","Export PNG with UI",555,433,516,86);Footer("Leave the showcase to return to your previous position.");break;
                case PanelPage.Pause:
                    Header("SETTINGS","Save your design");
                    Control("save","Save design and progress",48,180,482,83,true);Control("load","Load last save",555,180,516,83);
                    Control("undo","Undo last action",48,280,482,80);Control("reset",app.Confirm=="reset"?"Confirm reset":"Reset to the start",555,280,516,80);
                    Control("import","Import an older design",48,380,482,80);Control("quality",QualitySettings.GetQualityLevel()<2?"Quality: smooth":"Quality: gallery",555,380,516,80);
                    Control("resume","Return to the space",48,482,482,80);Control("exit",app.Confirm=="exit"?"Confirm exit":"Exit game",555,482,516,80);Footer();break;
            }
            HoloForeground.Assign(canvas);
            Physics.SyncTransforms();
        }
        public void SelectCategory(CatalogueWing category){Category=category;PageIndex=0;Draw();}
        void Library()
        {
            Header("YOUR COLLECTION","Design library");
            string[] cats={"Furniture","Plants","Living furniture"};
            for(int i=0;i<3;i++)Control("cat"+i,cats[i],48+i*346,177,330,68,(int)Category==i);
            var recovered=app.State.reservedRoomPieces.Where(p=>string.IsNullOrEmpty(p.targetSlot)).Select(p=>p.itemId);
            var ids=app.State.selectedCatalogIds.Concat(app.State.reservedRoomPlants.Select(p=>p.plantId)).Concat(recovered).Distinct();
            var items=ids.Select(id=>(item:app.Catalog[id],stock:false)).Where(entry=>entry.item.wing==Category).ToList();
            if(app.nursery&&app.State.garden.workshopSamples!=null)
                foreach(var s in app.State.garden.workshopSamples.Where(s=>!s.collectedMature&&app.Catalog[s.id].wing==Category))
                    items.Add((app.Catalog[s.id],true));
            PageIndex=Mathf.Clamp(PageIndex,0,Mathf.Max(0,(items.Count-1)/3));
            for(int j=0;j<3 && PageIndex*3+j<items.Count;j++)
            {
                var entry=items[PageIndex*3+j];var d=entry.item;int x=50+j*346;
                var backdrop=Rect("展样衬板",x+12,273,296,210);
                var care=app.Drag.LibraryGrowth(d,entry.stock);
                int stage=d.IsPlant&&app.nursery?(int)BotanicalCycle.Stage(care,d.botany.days):d.IsPlant?0:2;
                var model=Mini(d,x+160,376,182,d.id=="F01"?202:148,stage,care?.age);
                Grabbable((entry.stock?"grow:":"take:")+d.id,model,backdrop);
                Text(d.title,x,LibraryTypography.TitleY,LibraryTypography.TileWidth,LibraryTypography.TitleHeight,LibraryTypography.TitleSize,pale,true);
                bool cultivated=app.nursery&&d.HasCultivation;
                var status=LibraryGuidance.Status(new LibraryEntryContext{
                    cultivated=cultivated,workshopSample=entry.stock,workshopUnlocked=app.plan.Unlocked(app.State)>=3,
                    legacyHybrid=app.plan.Residence&&d.wing==CatalogueWing.Hybrid&&!d.HasCultivation,
                    earned=cultivated&&NurseryGallery.Earned(app.State,d),canTake=app.Drag.LibraryRestriction(d)==null,
                    mature=cultivated&&BotanicalCycle.Stage(care,d.botany.days)==GrowthStage.Mature,
                    wasMature=cultivated&&BotanicalCycle.Furthest(care)>=d.botany.days-.000001});
                var statusText=Text(LibraryGuidance.Label(status),x,LibraryTypography.StatusY,LibraryTypography.TileWidth,
                    LibraryTypography.StatusHeight,LibraryTypography.StatusSize,sage,true);
                statusText.enableWordWrapping=false;
            }
            if(items.Count==0)
            {
                var copy=LibraryGuidance.Empty(Category,app.nursery);
                Text(copy.title,76,LibraryTypography.EmptyTitleY,LibraryTypography.EmptyWidth,LibraryTypography.EmptyTitleHeight,LibraryTypography.EmptyTitleSize,pale,true);
                Text(copy.action,76,LibraryTypography.EmptyActionY,LibraryTypography.EmptyWidth,LibraryTypography.EmptyActionHeight,LibraryTypography.EmptyActionSize,pale,true);
                Text(copy.detail,76,LibraryTypography.EmptyDetailY,LibraryTypography.EmptyWidth,LibraryTypography.EmptyDetailHeight,LibraryTypography.EmptyDetailSize,sage,true);
            }
            if(items.Count>3){Control("prev","Previous",50,LibraryTypography.PageY,215,LibraryTypography.PageHeight);Control("next","Next",845,LibraryTypography.PageY,220,LibraryTypography.PageHeight);}
            Footer(app.nursery?"Q / E: category   ·   Hold to drag   ·   Scroll: rotate   ·   Release: place":"Hold a model to drag it out. Scroll to rotate, then release to place.");
        }
        void Inspect()
        {
            var d=app.Catalog[app.InspectItem];if(d.fusion!=FusionForm.None){FusionInfo(d);return;}
            if(app.nursery&&d.IsPlant){BotanicalInfo(d);return;}Header(d.wing==CatalogueWing.Hybrid?"LIVING FURNITURE":"MATERIAL STUDY",d.title);
            var backdrop=Rect("检查展样衬板",48,184,385,313);
            inspectModel=Mini(d,238,345,236*inspectZoom,inspectYaw);
            var p=app.State.Piece(app.InspectInstance);
            bool locked=app.LockedInstance(app.InspectInstance);
            if(!locked)Grabbable("grab",inspectModel,backdrop);
            DesignView.Tint(inspectModel.gameObject,p!=null?p.materialVariantId:previewFinish);
            Control("left","Turn left",48,512,180,65);Control("right","Turn right",248,512,185,65);
            if(ExhibitNotes.Objects.TryGetValue(d.id,out var note))
            {
                bool concept=string.IsNullOrEmpty(note.comparison);
                SectionHeading(concept?"Design concept":d.materials,471,179,607);
                Paragraph(note.text,471,229,607,132,26);
                SectionHeading(concept?"Materials":"US retail comparison",471,356,607);
                Paragraph(concept?d.materials:note.comparison,471,404,607,40,24);
            }
            else Text(d.description+"\n"+d.materials,471,182,607,201,27,pale);
            var plant=app.State.Plant(app.InspectInstance);
            if(app.InspectInstance==null)
            {
                if(!d.IsPlant)Control("previewFinish","Preview: "+StudioLanguage.Finish(previewFinish),472,447,277,62);
                if(app.State.selectedCatalogIds.Contains(d.id))Control("forget","Remove from library",765,447,300,62);
            }
            if(p!=null&&!locked)
            {
                Control("finish",StudioLanguage.Finish(p.materialVariantId),472,447,276,62);
                if(p.itemId=="F04")Control("openness","Slats  "+Mathf.RoundToInt(p.screenOpenness*100)+"%",765,447,300,62);
                if(p.itemId=="F05"||p.itemId=="H02")Control("lamp",p.lampEnabled?"Light: on":"Light: off",765,447,300,62);
            }
            if(plant!=null){Text(app.PlantInfo(plant),473,445,595,61,23,sage);Control("water","Hold to water",473,521,270,62,true);}
            if((p!=null||plant!=null)&&app.plan.CanPick(p?.targetSlot??plant?.targetSlot))Control("remove","Remove",791,526,276,58);
            Footer(locked?"Scroll: zoom   ·   Right click: return to room":"Scroll: zoom   ·   Hold the model to take it   ·   Right click: back");
        }
    }
}
