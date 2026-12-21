using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Atelier.V2
{
    public sealed partial class SpatialAtelier
    {
        public Dictionary<string,ItemDefinition> Catalog{get;private set;}
        public DesignDocument State{get;private set;}
        public DesignView View{get;private set;}
        public readonly DesignHistory History=new DesignHistory();
        public SpatialDrag Drag{get;private set;}
        public HoloPanel Panel{get;private set;}
        public SpatialTargets Targets{get;private set;}
        public SpatialMode Mode{get;private set;}
        public string InspectItem{get;private set;}public string InspectInstance{get;private set;}public bool FromLibrary{get;private set;}
        internal bool FromWorkshopSample{get;private set;}
        public string Confirm{get;private set;}
        public bool Before{get;private set;}
        public bool TestRun{get;private set;}
        public string SaveFile=>nursery?GardenStorage.PathFor(TestRun):SpatialStorage.PathFor(TestRun);
        public int FreePieces=>State.placedFurniture.Count(p=>plan.FreePiece(p));
        public int FreePlants=>State.placedPlants.Count(p=>plan.FreePlant(p,State));
        FocusCaption caption;
        ToolFocusGuide toolGuide;
        OnboardingGuide guidance;
        internal Vector3? GuidanceDestination=>guidance?.Destination;
        internal bool GuidanceEnabled=>guidance?.Enabled==true;
        internal GalleryFoley Foley{get;private set;}
        Vector3 InspectedPosition()
        {
            var placed=string.IsNullOrEmpty(InspectInstance)?null:View.Get(InspectInstance);
            if(placed)return placed.transform.position;
            var sample=FindObjectsOfType<Exhibit>().FirstOrDefault(e=>e.isSample&&e.itemId==InspectItem);
            return sample?sample.transform.position:eye.transform.position;
        }
        string notice;float noticeUntil,nextGrowth;
        float yaw,pitch,pressedAt,waterTime,slider=-1;
        int softStart,lastRoom=-2,lens;
        bool waterLatched,capturing,lensActive;
        string pressedUI;
        Exhibit pressedExhibit;
        Vector3 returnPosition;Quaternion returnView;
        public Ray Aim=>new Ray(eye.transform.position,eye.transform.forward);
        public bool LockedInstance(string id)
        {
            if(!plan.Residence||string.IsNullOrEmpty(id))return false;
            var plant=State.Plant(id);var holder=State.Piece(plant?.parentFurnitureInstanceId)??State.Piece(id);
            return holder!=null?plan.ViewOnly(plan.surfaces.Room(plan,holder)):plant!=null&&plant.onFloor&&plan.ViewOnly(plan.RoomAt(plant.position));
        }
        public string Observation(string id)=>plan.Residence?SpatialPlan.Observation(State.Piece(id)?.targetSlot??State.Plant(id)?.targetSlot):null;
        static bool EditingText()
        {
            var field=UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
            return field&&(field.GetComponent<TMPro.TMP_InputField>()?.isFocused==true||field.GetComponent<UnityEngine.UI.InputField>()?.isFocused==true);
        }
        bool ToolKey(Keyboard keys,CareStation station)
        {
            if(!nursery||!plan.Residence||Mode!=SpatialMode.Explore||Drag.HasGhost||Panel.IsOpen||Before||capturing)return false;
            if(!keys.qKey.wasPressedThisFrame&&!keys.eKey.wasPressedThisFrame)return false;
            if(EditingText())return false;

            if(keys.eKey.wasPressedThisFrame)
            {
                if(station){ClearPress();nursery.UseStation(station);return true;}
                var exhibit=LookAtExhibit();if(exhibit){ClearPress();Inspect(exhibit);return true;}
                if(nursery.HasClock)return false;
                nursery.Recall(false);
            }
            else{if(nursery.HasCan)return false;nursery.Recall(true);}
            ClearPress();return true;
        }
        internal const float WalkSpeed=2.65f,SprintSpeed=4.4f;
        void Start()
        {
            TestRun=Array.IndexOf(System.Environment.GetCommandLineArgs(),nursery?"-v3qa":"-v2qa")>=0;
            EnglishWorld.Apply(this);
            Catalog=catalogItems.ToDictionary(d=>d.id);State=NewStudy();View=new DesignView(Catalog,plan);View.Show(State);
            Drag=new SpatialDrag(this);Panel=new HoloPanel(this);Targets=new SpatialTargets(this);Targets.Apply();
            if(nursery){nursery.Bind(this);toolGuide=new ToolFocusGuide(this);}
            caption=new FocusCaption(eye,typeface);if(nursery)Foley=new GalleryFoley(transform);
            environment.Apply(State,true);ReadAngles();softStart=4;SetMode(SpatialMode.Explore);ApplyCursor();
            Physics.IgnoreLayerCollision(0,SpatialPlan.PanelLayer,true);QualitySettings.vSyncCount=0;Application.targetFrameRate=90;
            if(plan.Residence)PlaceVisitor(plan.arrival,new Vector3(plan.gallery.center.x,plan.arrival.y+1.65f,plan.gallery.yMax));
            else Say(nursery?"Living Atelier · View mature plants in the north lounge, then explore the west nursery.":"Welcome · Middle-click opens the design library · Hold an exhibit to collect a copy",6);
            if(nursery&&plan.Residence)guidance=new OnboardingGuide(this);
            Debug.Log($"V2_READY items={Catalog.Count}; slots={plan.slots.Length}; scene={gameObject.scene.name}");
            if(TestRun)gameObject.AddComponent<SpatialVerification>().Begin(this);
        }
        void ReadAngles(){var a=eye.transform.eulerAngles;yaw=a.y;pitch=Mathf.DeltaAngle(0,a.x);}
        DesignDocument NewStudy()
        {
            var doc=nursery?GardenStorage.Empty():SpatialPlan.Empty();
            if(plan.Residence)plan.PrepareResidence(doc,Catalog);
            else if(nursery&&plan.surfaces)plan.surfaces.InstallFixtures(doc,plan);
            return doc;
        }
        public void PlaceVisitor(Vector3 p,Vector3 look)
        {
            visitor.enabled=false;visitor.transform.position=p;eye.transform.localPosition=Vector3.up*1.65f;
            eye.transform.LookAt(look);ReadAngles();visitor.enabled=true;Physics.SyncTransforms();softStart=2;
        }
        void ApplyCursor(){bool lockMouse=Application.isFocused;Cursor.lockState=lockMouse?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!lockMouse;}
        void OnApplicationFocus(bool focus)
        {
            if(Panel==null)return;softStart=3;ClearPress();if(!focus&&!TestRun){toolGuide?.Hide();if(nursery)nursery.PauseGesture();if(Drag.HasGhost)Cancel("Unfinished action cancelled.");}ApplyCursor();
        }
        public void Say(string message,float seconds=2.7f){notice=message;noticeUntil=Time.unscaledTime+seconds;}
        public void SetMode(SpatialMode value){Mode=value;ClearPress();if(value!=SpatialMode.Explore)toolGuide?.Hide();}
        void ClearPress()
        {
            pressedExhibit=null;pressedUI=null;waterTime=0;waterLatched=false;
            if(slider>=0 && View!=null){var p=State.Piece(InspectInstance);if(p!=null)DesignView.Louvers(View.Get(p.instanceId),p.screenOpenness);slider=-1;}
        }
        public bool Commit(Action<DesignDocument> edit,bool grow=false)
        {
            if(Before)return false;var next=State.Copy();edit(next);
            string json=JsonUtility.ToJson(next);if(json==JsonUtility.ToJson(State))return false;
            try{SpatialStorage.Parse(json,plan,Catalog);}catch(Exception e){Say("Action not applied: "+StudioLanguage.FileProblem(e));return false;}
            int oldUnlock=plan.Unlocked(State);History.Record(State);var old=State;State=next;
            Refresh(grow?old:null);
            if(plan.Unlocked(State)>oldUnlock){notice="Room complete · "+(oldUnlock==2?"Creative Studio unlocked":"Next room unlocked");noticeUntil=Time.unscaledTime+4;Debug.Log("V2_UNLOCK "+plan.Unlocked(State));}
            if(!nursery&&joinery)AudioSource.PlayClipAtPoint(joinery,eye.transform.position,.32f);return true;
        }
        void Refresh(DesignDocument old=null)
        {
            View.Show(State,old);environment.Apply(State);Targets.Apply();
            if(nursery)nursery.Restore();
            if(Panel.IsOpen)Panel.Draw();
        }
        void EnsureAccessible()
        {
            int room=plan.RoomAt(visitor.transform.position),open=plan.Unlocked(State);
            var pos=visitor.transform.position;
            if(room>open||open<3&&SpatialPlan.Inside(plan.freeFloor,pos) || Physics.CheckCapsule(pos+Vector3.up*.29f,pos+Vector3.up*1.43f,.24f,1<<9,QueryTriggerInteraction.Ignore))
                {PlaceVisitor(new Vector3(0,.04f,-5.3f),new Vector3(-3.4f,1,-3.4f));if(Panel.IsOpen)Panel.Open(Panel.Page,true);}
        }
        public void Cancel(string message=null)
        {
            Drag?.Clear();ClosePanel();if(message!=null)Say(message);
        }
        public void ClosePanel()
        {
            FinishReview();Panel.Close();Confirm=null;SetMode(SpatialMode.Explore);
        }
        void Open(PanelPage page,bool anchor=false)
        {
            if(nursery)nursery.PauseGesture();
            if(Panel.Page==PanelPage.Summary&&page!=PanelPage.Summary){anchor|=lensActive;FinishReview();}
            Confirm=null;SetMode(SpatialMode.Panel);Panel.Open(page,anchor);
        }
        public void Inspect(Exhibit e)
        {Foley?.Play("page",e.transform.position,.28f);FromLibrary=false;FromWorkshopSample=false;InspectItem=e.itemId;InspectInstance=e.isSample?null:e.instanceId;if(nursery&&Catalog[e.itemId].HasCultivation)nursery.Study(e);Panel.ResetStudy();Open(PanelPage.Inspect,true);}
        readonly RaycastHit[] focusHits=new RaycastHit[32];
        public Exhibit LookAtExhibit(float reach=SpatialPlan.Reach)
        {
            int count=Physics.RaycastNonAlloc(Aim,focusHits,reach,1<<0|1<<8|1<<9|1<<SpatialPlan.FloorLayer,QueryTriggerInteraction.Ignore);
            int nearest=-1;for(int i=0;i<count;i++)
            {if(focusHits[i].collider==visitor||focusHits[i].collider.transform.IsChildOf(eye.transform))continue;if(nearest<0||focusHits[i].distance<focusHits[nearest].distance)nearest=i;}
            if(nearest<0)return null;
            var front=focusHits[nearest].collider.GetComponentInParent<Exhibit>();
            if(!front || front.isSample || State.Piece(front.instanceId)==null)return front;
            // A rectangular furniture collider encloses the air between its slats.
            // A plant inside its own host pocket remains pickable through that envelope.
            float block=reach,childDistance=reach;Exhibit child=null;
            for(int i=0;i<count;i++)
            {
                if(focusHits[i].collider==visitor||focusHits[i].collider.transform.IsChildOf(eye.transform))continue;
                var e=focusHits[i].collider.GetComponentInParent<Exhibit>();if(e==front)continue;
                if(e && State.Plant(e.instanceId)?.parentFurnitureInstanceId==front.instanceId)
                {if(focusHits[i].distance<childDistance){child=e;childDistance=focusHits[i].distance;}}
                else block=Mathf.Min(block,focusHits[i].distance);
            }
            return child && childDistance<block?child:front;
        }
        void LookMove(Mouse m,Keyboard k)
        {
            Vector2 delta=m.delta.ReadValue();
            if(softStart>0){softStart--;delta=Vector2.zero;}
            delta=Vector2.ClampMagnitude(delta,180);yaw+=delta.x*.13f;pitch=Mathf.Clamp(pitch-delta.y*.13f,-78,78);
            eye.transform.rotation=Quaternion.Euler(pitch,yaw,0);
            if(Mode!=SpatialMode.Explore && Mode!=SpatialMode.Placement)return;
            var move=new Vector3((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),0,(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
            float speed=k.leftShiftKey.isPressed||k.rightShiftKey.isPressed?SprintSpeed:WalkSpeed;
            visitor.Move((Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(move,1)*speed+Vector3.down*2.8f)*Mathf.Min(.065f,Time.deltaTime));
        }
        void Update()
        {
            if(Panel==null)return;var m=Mouse.current;var k=Keyboard.current;
            if(m==null||k==null||(!Application.isFocused&&!TestRun)){toolGuide?.Hide();return;}
            if(k.hKey.wasPressedThisFrame&&!EditingText()){guidance?.Toggle();if(Panel.Page==PanelPage.Home&&Panel.IsOpen)Panel.Draw();}
            LookMove(m,k);Ray ray=Aim;Panel.Tick(ray,m.leftButton.isPressed);
            if(nursery&&k.escapeKey.wasPressedThisFrame)
            {
                toolGuide.Hide();
                if(Drag.HasGhost)Cancel("Cancelled. Your arrangement has been restored.");
                else if(Panel.Page==PanelPage.Home)ClosePanel();
                else Open(PanelPage.Home,true);
                return;
            }
            if(m.rightButton.wasPressedThisFrame||k.escapeKey.wasPressedThisFrame)
            {
                toolGuide?.Hide();
                if(Drag.HasGhost)Cancel("Cancelled. Your arrangement has been restored.");
                else if(!Panel.IsOpen && nursery && nursery.Interrupt())Say("Care tools put away.");
                else if(Panel.Page==PanelPage.Inspect && FromLibrary && m.rightButton.wasPressedThisFrame)Open(PanelPage.Library);
                else if(Panel.IsOpen && Panel.Page!=PanelPage.Home && Panel.Page!=PanelPage.Pause && Panel.Page!=PanelPage.Inspect && m.rightButton.wasPressedThisFrame)Open(PanelPage.Home);
                else if(Panel.IsOpen)ClosePanel();else if(k.escapeKey.wasPressedThisFrame)Open(PanelPage.Pause,true);
                return;
            }
            if(m.middleButton.wasPressedThisFrame)
            {
                toolGuide?.Hide();
                if(nursery)nursery.PauseGesture();
                if(Drag.HasGhost){Cancel("Drag cancelled.");return;}
                if(nursery){if(Panel.Page==PanelPage.Library)ClosePanel();else Open(PanelPage.Library,true);}
                else if(Panel.IsOpen)ClosePanel();else Open(PanelPage.Home,true);
                return;
            }
            if(nursery&&Mode==SpatialMode.Panel&&Panel.Page==PanelPage.Library&&
               (k.qKey.wasPressedThisFrame||k.eKey.wasPressedThisFrame)&&!EditingText())
            {
                ClearPress();
                if(k.qKey.wasPressedThisFrame!=k.eKey.wasPressedThisFrame)
                    Panel.SelectCategory((CatalogueWing)(((int)Panel.Category+(k.eKey.wasPressedThisFrame?1:2))%3));
                return;
            }
            var station=nursery&&Mode==SpatialMode.Explore&&!Panel.IsOpen&&!Drag.HasGhost&&!Before?nursery.FocusedStation():null;
            if(Mode==SpatialMode.CollectDrag)Drag.CollectTick(ray,Panel.Hit(ray),m.leftButton.wasReleasedThisFrame);
            else if(Mode==SpatialMode.Depositing)Drag.DepositTick();
            else if(Mode==SpatialMode.Placement){Drag.Rotate(m.scroll.y.ReadValue());Drag.PlacementTick(ray,m.leftButton.wasReleasedThisFrame);}
            else if(Panel.IsOpen)PanelInput(m,ray);
            else if(!ToolKey(k,station)&&(!nursery || !nursery.Handle(m,LookAtExhibit(),station)))ExploreInput(m);
            toolGuide?.Show(Mode==SpatialMode.Explore&&!Panel.IsOpen?station:null);
            Targets.Highlight(Mode==SpatialMode.Placement?Drag.Candidate:null);
            int room=plan.RoomAt(visitor.transform.position);
            if(room!=lastRoom){lastRoom=room;if(room>=0&&!(room==2&&guidance?.ProvidesActions==true))Say(plan.Residence&&room==0?"Living Room":plan.Residence&&room==2?"Study the plant outline, then find the matching mature specimen in the gallery.":plan.rooms[room].title+"  ·  "+plan.rooms[room].lesson,room==2?7:3.4f);}
            string hint=Drag.HasGhost && Drag.Feedback!=null?Catalog[Drag.Item].title+"  /  "+Drag.Feedback:null;
            if(string.IsNullOrEmpty(hint)&&Time.unscaledTime<noticeUntil)hint=notice;
            if(string.IsNullOrEmpty(hint)&&Mode==SpatialMode.Explore && nursery)hint=nursery.Hint;
            if(string.IsNullOrEmpty(hint)&&Mode==SpatialMode.Explore&&guidance?.ProvidesActions!=true){var e=LookAtExhibit();if(e)hint=Catalog[e.itemId].title+(LockedInstance(e.instanceId)?(Observation(e.instanceId)!=null?" · E: explore the arrangement":" · E: inspect"):nursery&&Catalog[e.itemId].IsPlant?" · Click to read the plant profile":plan.Residence?" · E: inspect / Hold left mouse: pick up":" · Click: inspect / Hold: pick up");}
            if(nursery && nursery.Progress>0 && Mode==SpatialMode.Explore)hint=nursery.Hint;
            if(pressedUI=="water"&&waterTime>0)hint=$"Watering {Mathf.Clamp01(waterTime/1.5f):P0}";
            caption.Set(hint??"",nursery&&Mode==SpatialMode.Explore?nursery.Progress:0,nursery&&hint==nursery.Hint?nursery.HintKey:InputSymbol.None);
        }
        void ExploreInput(Mouse m)
        {
            var e=LookAtExhibit();
            if(m.leftButton.wasPressedThisFrame){pressedExhibit=e;pressedAt=Time.unscaledTime;}
            if(pressedExhibit && e!=pressedExhibit){pressedExhibit=null;return;}
            if(!pressedExhibit)return;
            if(m.leftButton.isPressed && Time.unscaledTime-pressedAt>=.19f)
            {
                if(e.isSample){pressedExhibit=null;Drag.Collect(Catalog[e.itemId],e.transform.position);return;}
                var p=State.Piece(e.instanceId);var plant=State.Plant(e.instanceId);
                if(LockedInstance(e.instanceId)){Say("These rooms are for viewing. Arrange furniture in the Family Room.");pressedExhibit=null;return;}
                if(p!=null&&plan.Slot(p.targetSlot)?.installed==true){Say(Catalog[p.itemId].floorCover?"The rug is ready. Place furniture on top.":"The shelf is ready. Place a potted plant on it.");pressedExhibit=null;return;}
                if(!plan.CanPick(p?.targetSlot??plant?.targetSlot)){Say("This target is complete. Undo is available in Save & Settings.");pressedExhibit=null;return;}
                Drag.BeginPlace(Catalog[e.itemId],e.instanceId,e.transform.position);return;
            }
            if(m.leftButton.wasReleasedThisFrame){pressedExhibit=null;Inspect(e);}
        }
        void PanelInput(Mouse m,Ray ray)
        {
            var hit=Panel.Hit(ray);string key=hit?hit.key:null;
            if(Panel.Page==PanelPage.Inspect && m.scroll.y.ReadValue()!=0)Panel.Zoom(Mathf.Sign(m.scroll.y.ReadValue()));
            if(m.leftButton.wasPressedThisFrame){pressedUI=key;pressedAt=Time.unscaledTime;waterTime=0;waterLatched=false;}
            if(pressedUI==null)return;
            if(pressedUI=="adultPhoto"){Panel.Swipe(ray,m);if(m.leftButton.wasReleasedThisFrame)ClearPress();return;}
            if(pressedUI=="openness")
            {
                // Capture the original track for the gesture, even if the ray
                // passes its left/right edge. Clamp to the endpoint until release.
                var trackHit=Panel.Get("openness");if(!trackHit){ClearPress();return;}
                var track=(RectTransform)trackHit.transform;var plane=new Plane(track.forward,trackHit.Point);
                if(plane.Raycast(ray,out float distance))
                {
                    slider=Mathf.Clamp01(track.InverseTransformPoint(ray.GetPoint(distance)).x/track.rect.width);
                    DesignView.Louvers(View.Get(InspectInstance),slider);
                    if(trackHit.label)trackHit.label.text="Slats  "+Mathf.RoundToInt(slider*100)+"%";
                }
                if(m.leftButton.wasReleasedThisFrame)
                {
                    float value=slider;slider=-1;ClearPress();
                    if(value>=0&&Commit(s=>s.Piece(InspectInstance).screenOpenness=value))Foley?.Play("wood",InspectedPosition(),.24f);
                }
                return;
            }
            if(pressedUI!=key){ClearPress();return;}
            if(pressedUI=="water"&&m.leftButton.isPressed&&!waterLatched)
            {
                waterTime+=Time.unscaledDeltaTime;if(waterTime>=1.5f){waterLatched=true;Water();}
            }
            if(m.leftButton.isPressed && Time.unscaledTime-pressedAt>=.14f)
            {
                if(pressedUI.StartsWith("take:")||pressedUI.StartsWith("grow:"))
                {var d=Catalog[pressedUI.Substring(5)];bool stock=pressedUI.StartsWith("grow:");ClearPress();Drag.BeginPlace(d,null,hit.Point,stock);return;}
                if(pressedUI=="grab")
                {
                    ClearPress();
                    if(FromLibrary)Drag.BeginPlace(Catalog[InspectItem],null,hit.Point,FromWorkshopSample);
                    else if(InspectInstance==null)Drag.Collect(Catalog[InspectItem],hit.Point);
                    else if(plan.CanPick(State.Piece(InspectInstance)?.targetSlot??State.Plant(InspectInstance)?.targetSlot))Drag.BeginPlace(Catalog[InspectItem],InspectInstance,hit.Point);
                    else{Say("This target is already complete.");ClearPress();}
                    return;
                }
            }
            if(!m.leftButton.wasReleasedThisFrame)return;
            string action=pressedUI;ClearPress();
            Activate(action);
        }
        public string PlantInfo(Plant p)
        {
            float light=plan.PlantLight(p,State,Catalog);return $"{StudioLanguage.Stage(p.stage)}   Light {light:0.00}   {(StudioRules.Suitable(light,Catalog[p.plantId].preferredLight)?"Suitable":"Unsuitable")}   {(p.wateredSinceLastGrowth?"Watered":"Needs water")}";
        }
        void Water()
        {
            var p=State.Plant(InspectInstance);if(p==null)return;
            if(p.stage==GrowthStage.Mature||p.wateredSinceLastGrowth){Say("This plant is mature or already watered.");return;}
            Commit(s=>s.Plant(InspectInstance).wateredSinceLastGrowth=true);
            if(waterSound)AudioSource.PlayClipAtPoint(waterSound,View.Get(InspectInstance).transform.position,.45f);
            var drops=new GameObject("水滴");drops.transform.position=View.Get(InspectInstance).transform.position+Vector3.up*.6f;
            var ps=drops.AddComponent<ParticleSystem>();ps.Stop();var main=ps.main;main.loop=false;main.startLifetime=.38f;main.startSpeed=.28f;main.startSize=.026f;main.gravityModifier=1.1f;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=validGlass;ps.Play();Destroy(drops,1.0f);Say("Watered. Open Environment to preview growth.");
        }
        void Activate(string key)
        {
            if(LockedInstance(InspectInstance)&&Panel.Page==PanelPage.Inspect&&(key=="finish"||key=="openness"||key=="lamp"||key=="fusionLamp"||key=="fusionTap"||key=="remove"||key=="water"))return;
            if(nursery&&key=="fusionArchive"){Open(PanelPage.FusionArchive);return;}
            if(nursery&&key.StartsWith("archive:"))
            {
                string id=key.Substring(8);if(!HoloPanel.LegacyFusion.Contains(id))return;
                if(!State.selectedCatalogIds.Contains(id))Commit(d=>d.selectedCatalogIds.Add(id));
                Say(Catalog[id].title+" is already in your library.");return;
            }
            if(nursery&&key=="fusionLamp"){if(Commit(d=>{var p=d.Piece(InspectInstance);if(p==null)d.garden.fusionLampOff=!d.garden.fusionLampOff;else p.lampEnabled=!p.lampEnabled;}))Foley?.Play("switch",InspectedPosition(),.38f);return;}
            if(nursery&&key=="fusionTap"){if(Commit(d=>{var p=d.Piece(InspectInstance);if(p==null)d.garden.fusionTapOn=!d.garden.fusionTapOn;else p.tapOn=!p.tapOn;}))Foley?.Play("steel",InspectedPosition(),.38f);return;}
            if(nursery && Panel.BotanicalAction(key))return;
            if(key.StartsWith("cat")){Panel.SelectCategory((CatalogueWing)int.Parse(key.Substring(3)));return;}
            if(key.StartsWith("take:")||key.StartsWith("grow:"))
            {InspectItem=key.Substring(5);InspectInstance=null;FromLibrary=true;FromWorkshopSample=key.StartsWith("grow:");Panel.ResetStudy();Open(PanelPage.Inspect);return;}
            if(key=="certifyWorkshop"&&nursery)
            {
                var id=InspectInstance;var item=Catalog[InspectItem];
                if(!nursery.CanCertifyWorkshop(id,item))return;
                if(Commit(s=>{
                    var care=s.Plant(id)?.cultivation??s.Piece(id).cultivation;
                    s.garden.StoreWorkshop(item.id,care,true);
                    if(!s.selectedCatalogIds.Contains(item.id))s.selectedCatalogIds.Add(item.id);
                }))Say("Mature specimen collected. It is ready for the sample rooms.");
                return;
            }
            if(key=="grab"){Say("Keep holding left mouse to drag the model.");return;}
            switch(key)
            {
                case "library":Open(PanelPage.Library);break;case "guide":Open(PanelPage.Guide);break;
                case "summonButterfly":ClosePanel();break;
                case "guidance":guidance?.Toggle();Panel.Draw();break;
                case "progress":Open(PanelPage.Progress);break;case "environment":Open(PanelPage.Environment);break;
                case "summary":Open(PanelPage.Summary);break;case "pause":Open(PanelPage.Pause);break;
                case "resume":ClosePanel();break;case "prev":Panel.PageIndex--;Panel.Draw();break;case "next":Panel.PageIndex++;Panel.Draw();break;
                case "previewFinish":Panel.NextFinish();break;
                case "forget":Commit(s=>s.selectedCatalogIds.Remove(InspectItem));Open(PanelPage.Library);Say("Removed from the library. Placed items are kept.");break;
                case "left":Panel.Turn(-1);break;case "right":Panel.Turn(1);break;
                case "morning":case "dusk":Commit(s=>{s.environmentPresetId=key=="morning"?"Morning":"Dusk";if(s.schemaVersion==3)s.garden.lightOrigin=s.garden.days;});break;
                case "plaster":Commit(s=>s.wallFinishId="Warm Plaster");break;case "stone":Commit(s=>s.wallFinishId="Soft Stone");break;
                case "volume":environment.volume=environment.volume>=.99f?0:Mathf.Min(1,environment.volume+.2f);Panel.Draw();break;
                case "growth":
                    if(nursery){Say("Use the hourglass in the west nursery. Aim at one plant: scroll forward to grow, back to rewind.");break;}
                    if(Time.unscaledTime<nextGrowth)return;int grew=0,dry=0,dim=0;
                    Commit(s=>grew=StudioRules.GrowWithLight(s,Catalog,p=>plan.PlantLight(p,s,Catalog),out dry,out dim),true);
                    nextGrowth=Time.unscaledTime+.60f;Say($"{grew} plants grew · {dry} need water · {dim} need suitable light");break;
                case "finish":if(Commit(s=>{var p=s.Piece(InspectInstance);p.materialVariantId=p.materialVariantId=="Natural"?"Smoked":p.materialVariantId=="Smoked"?"Chalk":"Natural";}))Foley?.Contact(Catalog[InspectItem],InspectedPosition(),true);break;
                case "lamp":if(Commit(s=>{var p=s.Piece(InspectInstance);p.lampEnabled=!p.lampEnabled;}))Foley?.Play("switch",InspectedPosition(),.38f);break;
                case "remove":string id=InspectInstance;
                    if(State.placedPlants.Any(p=>p.onSurface&&p.parentFurnitureInstanceId==id)){Say("Move the plants off this furniture before removing it.");break;}
                    if(!plan.CanPick(State.Piece(id)?.targetSlot??State.Plant(id)?.targetSlot)){Say("This practice item is already in place.");break;}
                    ClosePanel();Commit(s=>s.Remove(id));Say("Removed. You can undo this in Save & Settings.");break;
                case "undo":var previous=History.Pop();if(previous==null){Say("There is nothing to undo.");break;}if(nursery){nursery.Interrupt();previous.garden.canUnlocked|=State.garden.canUnlocked;previous.garden.clockUnlocked|=State.garden.clockUnlocked;}State=previous;Refresh();EnsureAccessible();guidance?.RestoreProgress();Say("Last action undone.");break;
                case "save":case "load":case "import":Storage(key);break;
                case "reset":if(Confirm!=key){Confirm=key;Panel.Draw();break;}History.Record(State);if(nursery)nursery.Interrupt();State=NewStudy();Confirm=null;Refresh();EnsureAccessible();guidance?.RestoreProgress();Say("Practice and studio reset. Your saved file is unchanged.");break;
                case "quality":QualitySettings.SetQualityLevel(QualitySettings.GetQualityLevel()<2?QualitySettings.names.Length-1:0,true);QualitySettings.vSyncCount=0;Panel.Draw();break;
                case "exit":if(Confirm!=key){Confirm=key;Panel.Draw();}else Application.Quit();break;
                case "compare":Before=!Before;var show=State.Copy();if(Before){show.placedPlants.RemoveAll(p=>plan.FreePlant(p,show));show.placedFurniture.RemoveAll(p=>plan.FreePiece(p));}View.Show(show);Panel.Draw();break;
                case "lens":ReviewLens();break;case "photo":case "photoUI":UserCapture(key=="photoUI");break;
            }
        }
        void Storage(string cmd)
        {
            try
            {
                if(cmd=="save"){SpatialStorage.Save(State,plan,Catalog,SaveFile);Say("Design and progress saved.");return;}
                var next=cmd=="load"?SpatialStorage.Parse(File.ReadAllText(SaveFile),plan,Catalog):
                    nursery?GardenStorage.Import(this):SpatialStorage.ImportV1(File.ReadAllText(DesignStorage.SavePath),plan,Catalog);
                if(nursery && next.schemaVersion!=3)throw new IOException("Use Import Legacy Design to upgrade an older save.");
                if(nursery)nursery.Interrupt();
                State=next;History.Clear();Refresh();EnsureAccessible();guidance?.RestoreProgress();Say(cmd=="load"?"Design and progress restored.":"Legacy design imported. Complete the practice to view it in the Creative Studio.");
            }catch(Exception e){Say("Save operation failed: "+StudioLanguage.FileProblem(e));}
        }
        void ReviewLens()
        {
            if(!lensActive){returnPosition=visitor.transform.position;returnView=eye.transform.rotation;lensActive=true;}
            lens=(lens+1)%3;
            if(plan.Unlocked(State)<3&&lens==2)lens=0;
            Vector3[] pos={plan.arrival,new Vector3(0,.035f,-5.75f),new Vector3(23.65f,.035f,-22.8f)};
            Vector3[] aims={new Vector3(0,1.45f,-11),new Vector3(0,1.50f,1.6f),new Vector3(18,1.0f,-16)};
            PlaceVisitor(pos[lens],aims[lens]);Panel.Open(PanelPage.Summary,true);
        }
        void FinishReview()
        {
            if(Before){Before=false;View.Show(State);}
            if(lensActive){lensActive=false;PlaceVisitor(returnPosition,returnPosition+Vector3.up*1.65f+returnView*Vector3.forward);}
        }
        internal void ShowCaptureInterface(bool visible){Panel.CaptureVisibility(visible);caption.Hide(!visible);toolGuide?.CaptureVisibility(visible);guidance?.CaptureVisibility(visible);Targets?.CaptureVisibility(visible);}
        public IEnumerator Capture(string path,bool ui)
        {
            if(!ui)ShowCaptureInterface(false);
            yield return new WaitForEndOfFrame();Texture2D tex=null;
            try
            {
                tex=ScreenCapture.CaptureScreenshotAsTexture();
                float lo=1,hi=0;for(int j=1;j<10;j++)for(int i=1;i<14;i++){float v=tex.GetPixel(tex.width*i/14,tex.height*j/10).grayscale;lo=Mathf.Min(lo,v);hi=Mathf.Max(hi,v);}
                if(hi-lo<.017f)throw new IOException("No visible frame was captured.");
                Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,tex.EncodeToPNG());
                var meta=new FrameInfo{scene=gameObject.scene.path,version=Application.version,utc=DateTime.UtcNow.ToString("O"),position=eye.transform.position,rotation=eye.transform.eulerAngles,fov=eye.fieldOfView,environment=State.environmentPresetId,ui=ui,width=tex.width,height=tex.height};
                if(nursery){meta.gardenDays=State.garden.days;meta.lightOrigin=State.garden.lightOrigin;meta.sunIntensity=environment.sun.intensity;meta.sunAngles=environment.sun.transform.eulerAngles;}
                File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(meta,true));
            }
            finally{if(tex)Destroy(tex);if(!ui)ShowCaptureInterface(true);}
        }
        [Serializable] class FrameInfo {public string scene,version,utc,environment,source=Application.isEditor?"Editor Game View final frame":"Windows Player final frame";public bool ui;public Vector3 position,rotation,sunAngles;public int width,height;public float fov,sunIntensity;public double gardenDays,lightOrigin;}
        void UserCapture(bool ui)
        {
            if(capturing)return;capturing=true;
            var path=Path.Combine(Application.persistentDataPath,TestRun?"Verification/V2/Captures":"Captures","V2_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".png");
            StartCoroutine(Export(path,ui));
        }
        IEnumerator Export(string path,bool ui)
        {
            var it=Capture(path,ui);while(true){bool next=false;Exception err=null;try{next=it.MoveNext();}catch(Exception e){err=e;}
                if(err!=null){capturing=false;Say("Capture failed: "+StudioLanguage.FileProblem(err));yield break;}
                if(!next)break;yield return it.Current;}
            capturing=false;Say("Image saved to "+path,5);
        }
        void LateUpdate(){guidance?.Tick((Application.isFocused||TestRun)&&!capturing&&Mouse.current!=null&&Keyboard.current!=null);}
        void OnDestroy(){Drag?.Clear();guidance?.Dispose();Panel?.Dispose();}
    }
}
