using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Atelier
{
    public enum Mode { Explore, Inspect, Library, Arrange, Environment, Review, Pause }
    public sealed partial class StudioApp
    {
        public static readonly Vector3 Entry=new Vector3(-1.32f,.035f,-5.70f);
        public static readonly Vector3 GalleryPoint=new Vector3(-3.34f,.035f,-4.72f);
        public static readonly Vector3 CourtPoint=new Vector3(-1.18f,.035f,-1.66f);
        public Dictionary<string,ItemDefinition> Catalog{get;private set;}
        public DesignDocument State{get;private set;}
        public DesignDocument Baseline{get;private set;}
        public DesignDocument Displayed=>Before?Baseline:State;
        public DesignView View{get;private set;}
        public readonly DesignHistory History=new DesignHistory();
        public readonly InspectionRig Study=new InspectionRig();
        public StudioPlayer Player{get;private set;}
        public PlacementTool Placement{get;private set;}
        public StudioHud Hud{get;private set;}
        public Mode Mode{get;private set;}
        public bool Before{get;private set;}
        public int ReviewIndex{get;private set;}
        public bool ConfirmReset,ConfirmQuit,Help;
        public string Filter="Furniture",ActiveItem;
        public float OpenPreview{get;private set;}=-1;
        bool busy,capturing;float growthAt;int switched;
        AudioSource click;
        public readonly string[] Views={"入口","设计区","庭院","展区"};
        readonly Vector3[] lenses={new Vector3(-1.32f,1.685f,-5.70f),new Vector3(7.95f,2.18f,-4.56f),new Vector3(-.10f,1.02f,-1.22f),new Vector3(-3.30f,1.05f,-4.30f)};
        readonly Vector3[] aims={new Vector3(-.08f,1.60f,1.7f),new Vector3(4.0f,.72f,2.4f),new Vector3(-.95f,.71f,-.10f),new Vector3(-4.32f,.55f,-3.04f)};
        void Start()
        {
            Catalog=items.ToDictionary(d=>d.id);Baseline=Initial();State=Baseline.Copy();
            View=new DesignView(Catalog);View.Show(State);environment.Apply(State,true);
            mainCamera.cullingMask&=~(1<<30);Player=new StudioPlayer(this);Placement=new PlacementTool(this);
            click=gameObject.AddComponent<AudioSource>();click.playOnAwake=false;click.spatialBlend=0;
            Hud=new StudioHud(this);Switch(Mode.Explore);Application.targetFrameRate=90;
            Debug.Log($"ATELIER_READY catalog={items.Length} scenario={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} renderer={SystemInfo.graphicsDeviceName}");
            var qa=Array.IndexOf(System.Environment.GetCommandLineArgs(),"-atelierQA");
            if(qa>=0)gameObject.AddComponent<StudioVerification>().StartRun(this);
        }
        public DesignDocument Initial()
        {
            var s=new DesignDocument();
            void Piece(string id,float x,float z,float yaw)
            {if(Catalog.ContainsKey(id))s.placedFurniture.Add(new Piece{instanceId="initial-"+id,itemId=id,position=new Vector3(x,0,z),rotationY=yaw});}
            void Plant(string id,string tag,string parent,string slot,GrowthStage stage)
            {if(Catalog.ContainsKey(id)&&(parent==null||s.Piece("initial-"+parent)!=null))s.placedPlants.Add(new Plant{instanceId="initial-"+tag,plantId=id,parentFurnitureInstanceId=parent==null?null:"initial-"+parent,socketId=slot,stage=stage});}
            Piece("F01",4.2f,1.8f,156);Piece("F02",5.40f,1.80f,0);Piece("F03",6.45f,3.83f,0);
            Piece("F04",5.12f,-2.52f,0);Piece("F05",7.48f,1.30f,0);Piece("F06",7.54f,-2.65f,0);
            Plant("P01","south",null,"Court-South",GrowthStage.Developing);
            Plant("P02","west",null,"Court-West",GrowthStage.Mature);
            Plant("P03","bench","F03","S1",GrowthStage.Developing);
            Plant("P01","vane","F04","S0",GrowthStage.Seedling);
            Plant("P03","vessel","F06","S0",GrowthStage.Mature);
            return s;
        }
        public void Edit(Action<DesignDocument> change,bool growth=false)
        {
            if(busy || Before)return;
            var old=State.Copy();change(State);
            if(JsonUtility.ToJson(old)==JsonUtility.ToJson(State))return;
            History.Record(old);View.Show(State,growth?old:null);environment.Apply(State);RefreshUI();
            click.PlayOneShot(tap,.27f);
        }
        public void Undo()
        {
            Placement.Cancel();var prev=History.Pop();if(prev==null){Notice("还没有可撤销的操作。");return;}
            State=prev;View.Show(State);environment.Apply(State);OpenPreview=-1;RefreshUI();Notice("已撤销上一步操作。");
        }
        public void RefreshUI(){Hud?.Rebuild();}
        public void Notice(string text){Hud?.Toast(text);}
        public void Switch(Mode mode)
        {
            if(busy)return;
            if(Before){Before=false;View.Show(State);environment.Apply(State);}
            if(Mode==Mode.Inspect && mode!=Mode.Inspect)Study.Close();
            if((Mode==Mode.Arrange || Mode==Mode.Review) && mode!=Mode.Arrange && mode!=Mode.Review){Player.Restore();mainCamera.fieldOfView=59;}
            if(OpenPreview>=0)FinishOpenness(false);
            Placement?.Cancel();Player.Interrupt();ConfirmQuit=false;ConfirmReset=false;Help=false;
            Mode=mode;switched=Time.frameCount;
            mainCamera.cullingMask=~(1<<30);
            if(mode!=Mode.Explore)walker.enabled=false;
            if(mode==Mode.Explore)Player.Restore();
            if(mode==Mode.Arrange)
            {
                mainCamera.cullingMask&=~(1<<8);mainCamera.fieldOfView=53;
                mainCamera.transform.position=new Vector3(3.85f,10.50f,-5.35f);
                mainCamera.transform.LookAt(new Vector3(3.85f,0,.67f));
            }
            else if(mode==Mode.Review)FrameReview(true);
            else if(mode==Mode.Explore) mainCamera.fieldOfView=59;
            ApplyCursor();RefreshUI();
        }
        void ApplyCursor()
        {
            bool look=Mode==Mode.Explore && Application.isFocused;
            Cursor.lockState=look?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!look;
        }
        void OnApplicationFocus(bool focus){if(Player!=null){Player.Interrupt();ApplyCursor();}}
        public void Travel(string zone)
        {
            Switch(Mode.Explore);
            if(zone=="Gallery")Player.Travel(GalleryPoint,new Vector3(-4.32f,.54f,-3.04f));
            else if(zone=="Courtyard")Player.Travel(CourtPoint,new Vector3(-.95f,.68f,-.1f));
            else Player.Travel(new Vector3(2.72f,.035f,-3.86f),new Vector3(5,1,1.9f));
        }
        public void Inspect(string id){Switch(Mode.Inspect);Study.Open(Catalog[id]);RefreshUI();}
        public void Collect()
        {
            string id=Study.Definition.id;
            if(State.selectedCatalogIds.Contains(id)){Notice("这件展品已经在设计库中了。");return;}
            Edit(s=>s.selectedCatalogIds.Add(id));ActiveItem=id;Notice(Catalog[id].title+"已加入设计库。");
        }
        public void Place(string id)
        {
            if(string.IsNullOrEmpty(id)||!State.selectedCatalogIds.Contains(id)){Notice("请先查看展品，选择「加入设计库」，再摆放。");return;}
            Switch(Mode.Arrange);Placement.Begin(id);
        }
        public void Material(string name)
        {var id=Placement.Selected;if(State.Piece(id)!=null)Edit(s=>s.Piece(id).materialVariantId=name);}
        public void SetOpenness(float value)
        {
            var id=Placement.Selected;if(State.Piece(id)?.itemId!="F04")return;
            OpenPreview=value;DesignView.Louvers(View.Get(id),value);
        }
        public void FinishOpenness(bool commit)
        {
            if(OpenPreview<0)return;float value=OpenPreview;OpenPreview=-1;
            var p=State.Piece(Placement.Selected);if(p==null)return;
            if(commit)Edit(s=>s.Piece(p.instanceId).screenOpenness=value);else DesignView.Louvers(View.Get(p.instanceId),p.screenOpenness);
        }
        public void Growth()
        {
            if(Time.unscaledTime<growthAt)return;
            int grew=0,dry=0,shade=0;
            Edit(s=>grew=StudioRules.Grow(s,Catalog,out dry,out shade),true);growthAt=Time.unscaledTime+.55f;
            Notice($"本次成长：{grew} 株长大，{dry} 株缺水，{shade} 株采光不合适。");
        }
        public string PlantInfo(Plant p)
        {
            float light=StudioRules.PlantLight(p,State,Catalog);var d=Catalog[p.plantId];
            return $"{StudioLanguage.Stage(p.stage)}　/　采光 {light:0.00}（{(StudioRules.Suitable(light,d.preferredLight)?"合适":"不合适")}）　/　{(p.wateredSinceLastGrowth?"已浇水":p.stage==GrowthStage.Mature?"已成熟":"待浇水")}";
        }
        public void SaveLoad(bool load)
        {
            if(busy)return;Placement.Cancel();busy=true;
            try{
                if(load){var loaded=DesignStorage.Load(Catalog);State=loaded;Before=false;History.Clear();View.Show(State);environment.Apply(State);Notice("已读取保存的方案。");}
                else{DesignStorage.Save(State,Catalog);Notice("方案已保存到 "+DesignStorage.SavePath);}
            }catch(Exception e){Notice((load?"读取失败：":"保存失败：")+StudioLanguage.FileProblem(e));}
            finally{busy=false;RefreshUI();}
        }
        public void ResetLayout()
        {
            Placement.Cancel();
            if(!ConfirmReset){ConfirmReset=true;RefreshUI();return;}
            History.Record(State);State=Baseline.Copy();View.Show(State);environment.Apply(State);ConfirmReset=false;RefreshUI();
            Notice("已恢复初始布置。之前保存的方案仍可读取。");
        }
        public void Compare()
        {if(Mode!=Mode.Review)return;Before=!Before;View.Show(Displayed);environment.Apply(Displayed);RefreshUI();}
        public void ChooseView(int index,bool instant=false){ReviewIndex=(index+Views.Length)%Views.Length;FrameReview(instant);RefreshUI();}
        void FrameReview(bool instant)
        {
            ReviewPose(out var target,out var rotation);
            var t=mainCamera.transform;
            float a=instant?1:1-Mathf.Exp(-6.2f*Time.unscaledDeltaTime);
            t.position=Vector3.Lerp(t.position,target,a);t.rotation=Quaternion.Slerp(t.rotation,rotation,a);mainCamera.fieldOfView=59;
        }
        void ReviewPose(out Vector3 target,out Quaternion rotation){target=lenses[ReviewIndex];rotation=Quaternion.LookRotation(aims[ReviewIndex]-target);}
        public void Capture(bool withUI)
        {
            if(capturing)return;capturing=true;
            string file=Path.Combine(Application.persistentDataPath,"Captures","Atelier_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".png");
            StartCoroutine(CaptureService.Frame(this,file,withUI,e=>{capturing=false;Notice(e==null?"截图已保存到 "+file:"截图失败："+e);}));
        }
        public void Quit()
        {if(!ConfirmQuit){ConfirmQuit=true;RefreshUI();return;}Application.Quit();}
        public void WaterEffect(Vector3 at)
        {
            AudioSource.PlayClipAtPoint(water,at,.40f);
            var o=new GameObject("Water droplets");o.transform.position=at+new Vector3(.12f,.62f,0);
            var ps=o.AddComponent<ParticleSystem>();ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=previewSurface;ps.Stop();
            var m=ps.main;m.duration=.45f;m.loop=false;m.startLifetime=.45f;m.startSize=.026f;m.startSpeed=.38f;m.gravityModifier=1.1f;m.startColor=new Color(.66f,.88f,.94f);
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.045f;
            o.transform.rotation=Quaternion.Euler(90,0,0);ps.Play();Destroy(o,1f);
        }
        void Update()
        {
            if(Hud==null || busy)return;
            Hud.Tick();
            if(Mode==Mode.Review)FrameReview(false);
            var k=Keyboard.current;if(k==null || (!Application.isFocused && !StudioVerification.Enabled) || switched==Time.frameCount)return;
            if(k.f12Key.wasPressedThisFrame){Capture(true);return;}
            if(k.escapeKey.wasPressedThisFrame)
            {
                if(Mode==Mode.Arrange && Placement.Pending!=null){Placement.Cancel();RefreshUI();Notice("已取消本次摆放。");}
                else Switch(Mode==Mode.Explore?Mode.Pause:Mode.Explore);
                return;
            }
            if(k.tabKey.wasPressedThisFrame){Switch(Mode==Mode.Arrange?Mode.Explore:Mode.Arrange);return;}
            if(k.bKey.wasPressedThisFrame){Switch(Mode==Mode.Library?Mode.Explore:Mode.Library);return;}
            if(k.hKey.wasPressedThisFrame){Switch(Mode.Pause);Help=true;RefreshUI();return;}
            if(k.nKey.wasPressedThisFrame){Switch(Mode==Mode.Environment?Mode.Explore:Mode.Environment);return;}
            if(k.vKey.wasPressedThisFrame){Switch(Mode==Mode.Review?Mode.Explore:Mode.Review);return;}
            if(Mode==Mode.Explore && k.gKey.wasPressedThisFrame){Travel("Gallery");return;}
            if((Mode==Mode.Arrange || Mode==Mode.Environment) && k.ctrlKey.isPressed && k.zKey.wasPressedThisFrame){Undo();return;}
            if(Mode==Mode.Explore)Player.Tick();else if(Mode==Mode.Arrange)Placement.Tick();
            else if(Mode==Mode.Inspect && Study.Image)Study.Update(Hud.OverStudy());
        }
        void OnDestroy(){Study.Close();Placement?.Dispose();}
    }
}
