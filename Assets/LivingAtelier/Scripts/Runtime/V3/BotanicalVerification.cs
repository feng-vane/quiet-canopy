using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        Vector3 StationStand(CareStation station)
        {
            var center=station.GetComponent<Collider>().bounds.center;
            foreach(int n in Enumerable.Range(0,24))
            {
                var position=center+Quaternion.Euler(0,n*15,0)*Vector3.back*1.43f;position.y=.035f;
                if(!SpatialPlan.Inside(a.plan.gallery,position)||Physics.CheckCapsule(position+Vector3.up*.28f,position+Vector3.up*1.48f,.245f,1|1<<9,QueryTriggerInteraction.Ignore))continue;
                var eye=position+Vector3.up*1.65f;var dir=center-eye;
                if(!Physics.Raycast(eye,dir.normalized,out var hit,SpatialPlan.Reach,1|1<<9|1<<SpatialPlan.FloorLayer,QueryTriggerInteraction.Ignore)||hit.collider.GetComponentInParent<CareStation>()!=station)continue;
                return position;
            }
            throw new InvalidOperationException("找不到能看清器物的站位 "+station.name);
        }
        IEnumerator AtStation(CareStation station)
        {
            var center=station.GetComponent<Collider>().bounds.center;
            Stage(StationStand(station),center);yield return Frames(5);yield return Aim(center);
            if(a.nursery.FocusedStation()!=station)
                Debug.Log("V3_RAY "+string.Join(" / ",Physics.RaycastAll(a.Aim,SpatialPlan.Reach,~0,QueryTriggerInteraction.Collide).OrderBy(h=>h.distance).Select(h=>h.collider.name+":"+h.collider.gameObject.layer+"@"+h.distance.ToString("0.000"))));
            Check(!a.Panel.IsOpen&&a.nursery.FocusedStation()==station,"准星准确命中 "+station.name+" / "+a.nursery.FocusedStation()?.name);
        }
        IEnumerator ClickStation(CareStation station,bool hold=false)
        {yield return AtStation(station);yield return Press(hold?.40f:.075f);yield return Release();}
        IEnumerator StudySpecies(string id,bool evidence=false)
        {
            var specimen=Sample(id);AtExhibit(specimen);yield return Frames(6);
            yield return Press(.06f);yield return Release();Check(a.Panel.Page==PanelPage.Inspect && a.State.garden.Find(id)?.studied==true,"单击世界幼株打开资料 "+id);
            if(evidence)
            {
                var data=a.Catalog[id].botany;Check(data.adultViews.Length==3&&data.adultViews.Distinct().Count()==3,"资料有三个不同成年体镜头");
                yield return new WaitForSecondsRealtime(.28f);yield return Shot("03_幼株档案");yield return Click("photoNext");yield return Shot("04_侧面档案");
                var picture=a.Panel.Get("adultPhoto");yield return Aim(picture.Point);yield return Press(.20f);
                var rt=(RectTransform)picture.transform;yield return Aim(rt.TransformPoint(new Vector3(rt.rect.width*.21f,-rt.rect.height*.5f,-5)));yield return Release();
                Check(a.Panel.AdultViewIndex==2,"按住照片横向滑动翻到细节图");yield return Aim(a.Panel.Anchor.position);yield return Shot("05_成年细节档案");
                yield return Click("photoPrev");Check(a.Panel.AdultViewIndex==1,"资料上一张可返回");
            }
            yield return Right();Check(!a.Panel.IsOpen,"右键离开资料");
        }
        IEnumerator WaterSpecies(string id,bool interrupt=false)
        {
            var e=Sample(id);AtExhibit(e);yield return Frames(6);
            if(interrupt)
            {
                yield return Press(.10f);yield return FollowMovingOutlet(e);yield return ConfirmWaterPath(e,"第一种倾斜姿态",false);
                yield return Aim(a.eye.transform.position+a.eye.transform.right*2+a.eye.transform.forward*.8f);
                Check(a.nursery.WaterJets.All(line=>!line.enabled),"准星离开当帧停止出水");
                yield return Release();Check(a.State.garden.Find(id).moisture==0,"移开准星取消不完整浇水");
                AtExhibit(e);yield return Frames(6);yield return Press(2.20f);yield return ConfirmWaterPath(e,"持续浇水姿态",true);yield return Shot("06_持续浇水");
                Check(a.State.garden.Find(id).moisture==0,"四秒前仍未写入水分");
                yield return new WaitForSecondsRealtime(2.0f);yield return Release();
            }
            else{yield return Press(4.20f);yield return Release();}
            Check(a.nursery.WaterJets.All(line=>!line.enabled),"松开左键水线立即消失 "+id);
            var c=a.State.garden.Find(id);Check(BotanicalCycle.WateredToMaturity(c,a.Catalog[id].botany.days) && c.availableUtc>BotanicalCycle.Now+17,"四秒浇透本株，水量足以持续到成熟 "+id);
        }
        IEnumerator SetFurnitureClock()
        {
            if(a.nursery.HasCan || a.nursery.HasClock || a.nursery.DialActive){yield return Right();yield return Frames();}
            yield return ClickStation(a.nursery.clock,true);Check(a.nursery.HasClock,"长按拿起真实沙漏");
            yield return ClickStation(a.nursery.FindDock(CareStation.FurnitureDockId));
            Check(a.State.garden.dock==CareStation.FurnitureDockId&&a.nursery.DialActive&&!a.nursery.HasClock,"实放家具区时间座并启动沙漏");
        }
        IEnumerator AimSpecimen(string id)
        {
            var e=Sample(id);var center=SamplePoint(e);
            if(a.nursery.HasClock){AtExhibit(e);yield return Frames(4);yield return Aim(center);}
            else
            {
                Vector3 dock=a.nursery.FindDock(a.State.garden.dock).transform.position;
                bool found=false;
                for(int distance=1;distance<=9&&!found;distance++)
                for(int n=0;n<32&&!found;n++)
                {
                    Vector3 at=center+Quaternion.Euler(0,n*11.25f,0)*Vector3.back*(distance+.23f);at.y=.035f;
                    if(Vector3.Distance(at,dock)>4.42f||!SpatialPlan.Inside(a.plan.gallery,at)||
                        Physics.CheckCapsule(at+Vector3.up*.28f,at+Vector3.up*1.46f,.245f,1|1<<9,QueryTriggerInteraction.Ignore))continue;
                    var eye=at+Vector3.up*1.65f;
                    if(!Physics.Raycast(eye,(center-eye).normalized,out var h,NurseryGallery.DialReach,1|1<<8|1<<9|1<<SpatialPlan.FloorLayer,QueryTriggerInteraction.Ignore)||h.collider.GetComponentInParent<Exhibit>()!=e)continue;
                    Stage(at,center);found=true;
                }
                Check(found,"时间座附近有可见观察位 "+id);yield return Frames(5);yield return Aim(center);
            }
            Check((a.nursery.DialActive||a.nursery.HasClock)&&a.LookAtExhibit(NurseryGallery.DialReach)==e,"沙漏准星实际命中指定单株 "+id);
        }
        IEnumerator SpinCurrent(string id,double desired)
        {
            var record=a.State.garden.Find(id);
            var others=a.State.garden.specimens.Where(c=>c.id!=id).ToDictionary(c=>c.id,c=>new[]{c.age,c.moisture});
            float deadline=Time.realtimeSinceStartup+(float)((desired-record.age)*12+6);
            while(record.age<desired-.000002 && Time.realtimeSinceStartup<deadline)
            {
                Input(scroll:120);yield return Frames(2);Input();
                float settle=Time.realtimeSinceStartup+.15f;
                while(Time.realtimeSinceStartup<settle&&record.age<desired-.000002)yield return null;
            }
            Check(record.age>=desired-.000002,"滚轮仅推进命中植株 "+id+" / "+record.age.ToString("0.00"));
            Check(others.All(pair=>Math.Abs(a.State.garden.Find(pair.Key).age-pair.Value[0])<.000001&&Math.Abs(a.State.garden.Find(pair.Key).moisture-pair.Value[1])<.000001),"其余每株的年龄和水分均未改变 "+id);
        }
        IEnumerator HoldClock()
        {
            if(a.nursery.HasCan||a.nursery.DialActive||a.nursery.HasClock)yield return Right();
            yield return ClickStation(a.nursery.clock,true);Check(a.nursery.HasClock,"沙漏可带到远处对准单株");
        }
        IEnumerator BlankWheel()
        {
            var before=JsonUtility.ToJson(a.State);
            for(int k=0;k<4;k++){Input(scroll:120);yield return Frames(2);Input();yield return Frames(2);}
            yield return new WaitForSecondsRealtime(.40f);
            Check(before==JsonUtility.ToJson(a.State),"没有可生长的目标时，前滚不改变植株和园艺时间");
        }
        IEnumerator ViewRoom(string name)
        {
            Stage(new Vector3(-3.44f,.035f,-5.65f),new Vector3(-5.46f,.64f,-2.48f));yield return Frames(8);
            Check(a.Targets.Visible("L-leaf"),"客厅成年紫罗兰目标可见");yield return Shot(name,false);
            var slot=a.plan.Slot("L-leaf");
            Stage(slot.position+new Vector3(.68f,.035f,-1.09f),slot.position+Vector3.up*.37f);yield return Frames(4);
            yield return Shot(name+"_叶形",false);
        }
        IEnumerator GalleryView(string name)
        {Stage(new Vector3(-3.02f,.035f,-25.87f),new Vector3(-9.35f,.86f,-16.2f));yield return Frames(6);yield return Shot(name,false);}
        IEnumerator SpecimenPlates(string phase)
        {
            foreach(var plot in a.nursery.plots.OrderBy(p=>p.definition.id))
            {
                var basePoint=plot.transform.position;
                float grownHeight=plot.definition.height+BotanicalCycle.Soil(plot.definition);
                float offset=.86f+.92f*grownHeight;
                var at=basePoint+new Vector3(.81f,0,-.59f)*offset;
                Stage(at,basePoint+Vector3.up*(grownHeight*.52f));
                yield return Frames(5);yield return Shot("物种实拍/"+plot.definition.id+"_"+phase,false);
            }
        }
        IEnumerator GardenLoop(bool all)
        {
            var plots=a.nursery.plots;Check(plots.Length==13&&plots.Select(p=>p.definition.id).Distinct().Count()==13,"13 种独立苗圃展样");
            Check(plots.All(p=>a.nursery.StageOf(p.definition.id)==0),"所有展样初始为幼年体");
            yield return FrostStudy();
            yield return ViewRoom("01_客厅成年虚影_清晨");
            yield return Escape();yield return Click("environment");yield return Click("dusk");yield return ClosePages();
            yield return new WaitForSecondsRealtime(1.75f);yield return ViewRoom("01b_客厅成年虚影_黄昏");
            yield return Escape();yield return Click("environment");yield return Click("morning");yield return ClosePages();yield return new WaitForSecondsRealtime(1.7f);
            yield return GalleryView("02_初始苗圃");
            if(all)yield return SpecimenPlates("幼年");
            var juvenile=Sample("P02");AtExhibit(juvenile);yield return Frames();yield return Press(.34f);yield return Release();
            Check(!a.Drag.HasGhost&&!a.State.selectedCatalogIds.Contains("P02"),"幼株不能直接收纳为成年资产");
            yield return ClickStation(a.nursery.can);Check(a.nursery.HasCan,"从培养台拿起真实水壶");
            AtExhibit(juvenile);yield return Frames();yield return Press(4.15f);yield return Release();
            Check(a.State.garden.Find("P02")==null,"未读资料时完整浇水也不生效");
            string[] ids=all?plots.Select(p=>p.definition.id).OrderBy(id=>id).ToArray():new[]{"P02","P04"};
            foreach(string id in ids)yield return StudySpecies(id,id=="P02");
            yield return WaterSpecies("P02",true);
            double expiry=a.State.garden.Find("P02").availableUtc;
            AtExhibit(juvenile);yield return Frames();yield return Press(4.15f);yield return Release();
            Check(expiry==a.State.garden.Find("P02").availableUtc,"本株冷却中重复浇水被拒绝");
            Check(a.State.garden.Find("P04").availableUtc==0,"相邻龟背竹独立冷却");
            foreach(string id in ids.Where(id=>id!="P02"&&id!="P13"))yield return WaterSpecies(id);
            yield return HoldClock();
            yield return Aim(a.eye.transform.position+Vector3.up*1.35f+Vector3.forward*.9f);yield return BlankWheel();
            var sun=a.environment.sun.transform.rotation;yield return AimSpecimen("P02");
            Input(scroll:120);yield return Frames(2);Input();yield return new WaitForSecondsRealtime(.43f);
            Check(a.State.garden.Find("P02").age>0&&a.State.garden.Find("P02").age<.09&&a.State.garden.Find("P04").age==0,"一格只推进眼前紫罗兰，已浇水龟背竹年龄为零");
            yield return SpinCurrent("P02",.54);
            Check(a.nursery.StageOf("P02")==1&&a.nursery.StageOf("P04")==0&&a.State.garden.Find("P04").moisture==a.Catalog["P04"].botany.days,"已浇水的相邻植株未消耗水分");
            yield return Shot("07_只加速紫罗兰");
            yield return Aim(a.eye.transform.position+Vector3.up*1.35f+Vector3.forward*.9f);yield return BlankWheel();
            double stopped=a.State.garden.Find("P02").age;
            yield return AimSpecimen("P04");yield return new WaitForSecondsRealtime(.42f);
            Check(a.State.garden.Find("P04").age==0&&a.State.garden.Find("P02").age==stopped,"切换准星不转移上一株的滚轮余量");
            double nearNight=Math.Max(.06,.75-a.State.garden.days);
            yield return SpinCurrent("P04",nearNight);Check(a.State.garden.Find("P02").age==stopped,"对准龟背竹后紫罗兰完全不动");
            Check(Quaternion.Angle(sun,a.environment.sun.transform.rotation)>12,"单株滚轮仍驱动可观察的光照方向");
            yield return Right();Check(a.environment.sun.intensity<.45f,"弱光实拍时主光强度低于黄昏预设");
            yield return ViewRoom("01c_客厅成年虚影_弱光");
            yield return HoldClock();
            yield return AimSpecimen("P02");yield return SpinCurrent("P02",1);
            Check(a.nursery.Mature("P02")&&!a.nursery.Mature("P04"),"紫罗兰成年，龟背竹保持自己的年龄");
            yield return AimSpecimen("P04");yield return SpinCurrent("P04",1);
            Check(a.State.garden.Find("P04").age>=.99999 && BotanicalCycle.WateredToMaturity(a.State.garden.Find("P04"),2),"龟背竹跨过第一天后仍有足够水分");
            yield return Right();yield return GalleryView("08_苗圃第一轮");
            if(all)
            {
                yield return HoldClock();
                foreach(string id in ids.Where(i=>i!="P13"&&a.State.garden.Find(i).age<.99999))
                {yield return AimSpecimen(id);yield return SpinCurrent(id,1);}
                yield return AimSpecimen("P13");yield return BlankWheel();
                Check(a.State.garden.Find("P13").age==0,"沙漏对准已读资料但未浇水的黄金景天仍不能推进");
                yield return Right();yield return ClickStation(a.nursery.can);yield return WaterSpecies("P13");
                yield return HoldClock();yield return AimSpecimen("P13");yield return SpinCurrent("P13",1);yield return Right();
            }
            yield return HoldClock();
            foreach(string id in ids.Where(key=>!a.nursery.Mature(key)))
            {yield return AimSpecimen(id);yield return SpinCurrent(id,a.Catalog[id].botany.days);}
            yield return Right();
            Check(ids.All(id=>a.nursery.Mature(id)),"本轮所选物种达到各自 1–3 天成熟条件");
            yield return GalleryView("09_培养完成苗圃");
            if(all)
            {
                yield return Escape();yield return Click("environment");yield return Click("morning");yield return ClosePages();
                yield return new WaitForSecondsRealtime(1.7f);yield return SpecimenPlates("成年");
            }
            foreach(string id in ids)yield return Collect(id);
            yield return Match(a.plan.Slot("L-leaf"));Check(a.State.placedPlants.Single(p=>p.targetSlot=="L-leaf").stage==GrowthStage.Mature,"成年植株从库中放入客厅目标");
        }
        IEnumerator MultiDayCultivation()
        {
            foreach(string id in new[]{"P04","P05","P03"})yield return StudySpecies(id);
            yield return ClickStation(a.nursery.can);
            yield return WaterSpecies("P04");yield return WaterSpecies("P05");
            yield return HoldClock();
            foreach(string id in new[]{"P04","P05"})
            {
                yield return AimSpecimen(id);
                int days=a.Catalog[id].botany.days;
                var plant=a.State.garden.Find(id);
                var others=a.State.garden.specimens.Where(s=>s.id!=id).Select(s=>JsonUtility.ToJson(s)).ToArray();
                var start=a.State.garden.days;var firstPour=plant.availableUtc;
                float brightDay=2.1f*a.environment.DaylightTransmission;
                var daylight=new bool[days];var night=new bool[days];
                // Try a single coalesced wheel event and a continuous stream of individual notches.
                int sent=0;
                if(days==2){yield return WheelNotches(24);sent=24;}
                float next=Time.realtimeSinceStartup,deadline=next+days*7+5;
                while(plant.age<days-.000001&&Time.realtimeSinceStartup<deadline)
                {
                    if(sent<days*12 && Time.realtimeSinceStartup>=next)
                    {Input(scroll:120);sent++;next=Time.realtimeSinceStartup+.09f;}
                    else Input();
                    int day=(int)plant.age;double phase=plant.age-day;
                    float sun=a.environment.sun.intensity;
                    if(phase>.14&&phase<.35&&sun>brightDay)daylight[day]=true;
                    if(phase>.65&&phase<.85&&sun<.45f)night[day]=true;
                    yield return null;
                }
                Input();
                Check(a.nursery.Mature(id)&&Math.Abs(a.State.garden.days-start-days)<.00001 &&
                    firstPour==plant.availableUtc&&a.nursery.HasClock,id+" 只浇一次，连续前滚 "+days+" 天到成熟");
                for(int day=0;day<days;day++)
                    Check(daylight[day]&&night[day],id+" 第 "+(day+1)+" 天依次经过日照与夜色");
                Check(a.environment.sun.intensity>brightDay,id+" 最后一次夜色过后回到晨光");
                Check(others.SequenceEqual(a.State.garden.specimens.Where(s=>s.id!=id).Select(s=>JsonUtility.ToJson(s))),id+" 的整个生长周期只作用于准星选中的植株");
            }
            var fig=a.State.garden.Find("P05");
            yield return WheelNotches(-18);yield return MotionUntil(()=>Math.Abs(fig.age-1.5)<.00001,9,"三天植株可跨日回溯至第 1.5 天");
            yield return WheelNotches(6);yield return MotionUntil(()=>Math.Abs(fig.age-2)<.00001,5,"中途立即换向，可再次前滚到第 2 天");
            yield return AimSpecimen("P03");yield return BlankWheel();
            Check(a.State.garden.Find("P03").age==0,"同场未浇水的吊兰仍从零开始");
        }
        IEnumerator GalleryAlignment()
        {
            var samples=FindObjectsOfType<Exhibit>().Where(e=>e.isSample).OrderBy(e=>e.itemId).ToArray();
            var can=a.nursery.can.transform;var clock=a.nursery.clock.transform;
            var canHome=can.position;var canTurn=can.rotation;var clockHome=clock.position;var clockTurn=clock.rotation;
            var bench=can.parent;var fascia=bench.Cast<Transform>().Single(t=>t.name=="V3 / workshop fascia");
            var top=bench.Cast<Transform>().Single(t=>t.name=="培养台 / 橡木台面");
            Check(clock.parent==bench&&fascia&&top&&Vector3.Dot(-fascia.forward,Vector3.right)>.999f&&
                Mathf.Abs(Vector3.Dot(top.right,Vector3.forward))>.999f,"养护台长边与器物铭牌朝向家具区");
            foreach(var exhibit in samples)
            {
                AtExhibit(exhibit);yield return Frames(3);yield return Aim(SamplePoint(exhibit));
                Check(a.LookAtExhibit()==exhibit,"在现展位可瞄准 "+exhibit.itemId);
                var card=GameObject.Find("Label "+exhibit.itemId);
                Check(card&&card.GetComponentInChildren<TMPro.TMP_Text>().text.Contains(a.Catalog[exhibit.itemId].title),"展品独立铭牌 "+exhibit.itemId);
                if(exhibit.TryGetComponent<NurseryPlot>(out var plot))
                {
                    var pot=plot.transform.Find("F06");
                    Check(pot&&Vector3.ProjectOnPlane(plot.soil.position-pot.position,Vector3.up).magnitude<.001f&&
                        Vector3.Distance(plot.seedling.transform.position,plot.soil.position)<.001f,"花盆、土面和幼株同位 "+exhibit.itemId);
                }
            }
            foreach(var work in a.nursery.works)yield return WorkAim(work.GetComponent<Exhibit>().itemId);
            const string id="P06";var target=Sample(id).GetComponent<NurseryPlot>();
            var soil=target.soil.position;yield return StudySpecies(id);yield return ClickStation(a.nursery.can);
            AtExhibit(Sample(id));yield return Frames(6);yield return Press(.65f);
            var water=a.nursery.WaterPath;
            Check(water.enabled&&Vector3.Distance(water.GetPosition(water.positionCount-1),soil+Vector3.up*.008f)<.003f,"花洒主水束落在移位后的土面");
            yield return new WaitForSecondsRealtime(3.65f);yield return Release();yield return Right();
            yield return ClickStation(a.nursery.clock,true);yield return AimSpecimen(id);
            yield return SpinCurrent(id,target.definition.botany.days);yield return Right();yield return new WaitForSecondsRealtime(.8f);
            var mature=target.soil.Find(target.definition.stages[(int)GrowthStage.Mature].name);
            Check(mature&&mature.gameObject.activeInHierarchy&&Vector3.Distance(mature.position,soil)<.001f&&
                a.nursery.Mature(id),"沙漏催熟后，成株依然从同一盆中长出");
            Check(can.parent==bench&&clock.parent==bench&&Vector3.Distance(can.position,canHome)<.001f&&
                Vector3.Distance(clock.position,clockHome)<.001f&&Quaternion.Angle(can.rotation,canTurn)<.1f&&
                Quaternion.Angle(clock.rotation,clockTurn)<.1f,"使用后水壶和沙漏都准确放回旋转后的桌面");
            if(job=="galleryPhotos")
            {
                var t=target.transform;Stage(t.position+new Vector3(2.30f,0,-.45f),t.position+Vector3.up*.44f);
                yield return GalleryPlate("苗圃_同盆生长");
                var screen=Work("X01").transform;
                Stage(screen.TransformPoint(new Vector3(.62f,0,-1.92f)),screen.TransformPoint(Vector3.up*.90f));
                yield return GalleryPlate("花屏_底台与铭牌");
                var tea=Work("X03").transform;Stage(tea.position+new Vector3(-2.15f,0,-.36f),tea.position+Vector3.up*.35f);
                yield return GalleryPlate("茶几_底台与铭牌");
                Stage(top.position+new Vector3(2.20f,0,-.42f),top.position+Vector3.up*.16f);
                yield return GalleryPlate("养护台_从家具区一侧看");
                var tv=Sample("F14").transform;Stage(tv.position+new Vector3(-1.62f,0,-1.28f),tv.position+new Vector3(.18f,-.27f,-.12f));
                yield return GalleryPlate("家具区_壁挂侧签");
            }
        }
        IEnumerator GalleryPlate(string title,bool showInterface=false,Pose? viewpoint=null)
        {
            if(showInterface)yield return AwaitReadablePanel(title);
            yield return Frames(5);
            CheckEnglishText(title);
            int width=Mathf.Max(640,Screen.width),height=Mathf.Max(480,Screen.height);
            var camera=a.eye;var previous=camera.targetTexture;var active=RenderTexture.active;
            var buffer=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)?.msaaSampleCount??1);
            var photo=new Texture2D(width,height,TextureFormat.RGB24,false);
            var pose=new Pose(camera.transform.position,camera.transform.rotation);
            try
            {
                if(!showInterface)a.ShowCaptureInterface(false);
                if(viewpoint.HasValue)camera.transform.SetPositionAndRotation(viewpoint.Value.position,viewpoint.Value.rotation);
                camera.targetTexture=buffer;camera.Render();RenderTexture.active=buffer;
                photo.ReadPixels(new Rect(0,0,width,height),0,0);photo.Apply();
                var tone=Enumerable.Range(0,130).Select(i=>photo.GetPixel((i%13+1)*width/14,(i/13+1)*height/11).grayscale).ToArray();
                Check(tone.Max()-tone.Min()>.05f,"游戏相机成像 "+title);
                var file=Path.Combine(output,title+".png");Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllBytes(file,photo.EncodeToPNG());
            }
            finally{if(viewpoint.HasValue)camera.transform.SetPositionAndRotation(pose.position,pose.rotation);camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(buffer);Destroy(photo);if(!showInterface)a.ShowCaptureInterface(true);}
        }
        IEnumerator V3Route()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            if(job=="panelForeground"){yield return PanelForegroundRoute();yield break;}
            if(job=="plantTrail"){yield return PlantTrail();yield break;}
            if(job=="goldFlight"){yield return GoldFlightStudy();yield break;}
            if(job=="onboarding"){yield return ExperienceRoute();yield break;}
            if(job=="materials"){yield return MaterialStudyRoute();yield break;}
            if(job=="experienceSoak"){yield return ExperienceSoakRoute();yield break;}
            if(job=="english"||job=="chinese"){yield return EnglishInterfaceRoute();yield break;}
            if(job=="audio"){yield return GalleryAudioRoute();yield break;}
            if(job=="architecture"){yield return ArchitectureExperienceRoute();yield break;}
            if(job=="gallery"||job=="galleryPhotos"){yield return GalleryAlignment();yield break;}
            if(job=="toolLibrary"){yield return ToolLibraryRoute();yield break;}
            if(job=="sprint"){yield return CheckRunSpeed();yield break;}
            if(job=="workshopCare")
            {
                yield return SystemMenu();yield return Click("load");yield return ClosePages();
                Check(a.plan.Count(a.State,2)==a.plan.Required(2),"读取真实完成第三间的验收存档");
                yield return Walk(a.plan.freeEntry,"从住宅验收存档继续进入创造空间");
                if(!a.State.placedFurniture.Any(p=>p.itemId=="F02"&&a.plan.FreePiece(p)))
                    yield return FreePiece("F02",new Vector3(20.20f,0,-17.80f),30);
                yield return WorkshopGrowingRoute();yield break;
            }
            if(a.plan.Residence&&(job=="residence"||job=="walk"||job=="showroom"||job=="surfaces")){yield return ResidenceWalk();yield break;}
            if(a.plan.Residence&&job=="residencePhotos"){yield return ResidencePictures();yield break;}
            if(a.plan.Residence&&job=="loungePhotos"){yield return LoungeDirections();yield break;}
            if(a.plan.Residence&&job=="full")
            {
                yield return ResidenceWalk();yield return WorkshopGrowingRoute();yield return MultiDayCultivation();yield return Right();
                yield return SystemMenu();yield return Click("save");File.WriteAllText(Path.Combine(output,"expected.json"),JsonUtility.ToJson(a.State,true));yield break;
            }
            if(a.plan.Residence&&job=="read")
            {
                yield return SystemMenu();yield return Click("load");
                File.WriteAllText(Path.Combine(output,"read-actual.json"),JsonUtility.ToJson(a.State,true));
                // Both sides have crossed the same JSON numeric boundary. Unity's parser
                // can round the last bit of a double (13.000000000000295 -> ...297).
                // Compare every typed field without treating that representation change as lost progress.
                var expected=JsonUtility.FromJson<DesignDocument>(File.ReadAllText(Path.Combine(output,"expected.json")));
                Check(JsonUtility.ToJson(a.State,true)==JsonUtility.ToJson(expected,true),"独立启动后完整读回住宅练习和培养时间");yield break;
            }
            if(job=="multiDay"){yield return MultiDayCultivation();yield break;}
            if(job=="surfaces"){yield return SurfaceTour();yield break;}
            if(job=="showroom"||job=="loungePhotos"){yield return ManualShowrooms();yield break;}
            if(job=="fusion"||job=="fusionFrames"){yield return FusionTour(job=="fusionFrames");yield break;}
            if(job=="dock")
            {
                Check(a.nursery.FindDock(0)==null,"苗圃时间座已撤除");
                if(a.nursery.FindDock(CareStation.FurnitureDockId))
                {
                    yield return SetFurnitureClock();yield return Aim(a.eye.transform.position+Vector3.up*1.35f+Vector3.forward*.9f);
                    yield return BlankWheel();yield return Right();yield return ClickStation(a.nursery.clock);
                    Check(a.nursery.DialActive,"家具时间座上的沙漏可再次启动");
                }
                else
                {
                    var home=a.nursery.clock.transform.position;
                    yield return ClickStation(a.nursery.clock,true);Check(a.nursery.HasClock,"没有圆座时，在当前养护台亲手拿起沙漏");
                    yield return Right();Check(Vector3.Distance(a.nursery.clock.transform.position,home)<.001f,"放回用户摆放的养护台位置");
                    yield return ClickStation(a.nursery.clock,true);
                }
                yield return Right();yield return AimBlank();yield return TapKey(Key.E);
                Check(a.nursery.HasClock&&a.nursery.HeldInstrument==a.nursery.clock.gameObject,"E 召回同一个已解锁的沙漏");yield break;
            }
            if(job=="endurance"){yield return Endurance();yield break;}
            if(job=="read")
            {
                yield return SystemMenu();yield return Click("load");Check(JsonUtility.ToJson(a.State,true)==File.ReadAllText(Path.Combine(output,"expected.json")),"新进程完整读回 V3 培养、布局及时间座");
                yield return Click("load");Check(a.nursery.plots.Length==13&&a.State.garden.specimens.Count(s=>a.Catalog[s.id].IsPlant)==13,"再次读档没有重复展品");
                yield return Shot("14_重新启动读档");yield break;
            }
            if(job=="walk"){yield return BotanicalWalk();yield break;}
            if(job=="motion"){yield return InstrumentMotionRoute();yield break;}
            if(job=="instances"){yield return SameSpeciesInstances();yield break;}
            bool all=job=="full";
            yield return GardenLoop(all);if(!all)yield break;
            foreach(var d in a.Catalog.Values.Where(d=>!d.IsPlant))yield return Collect(d.id);
            foreach(var slot in a.plan.slots.Where(s=>!SpatialPlan.Done(a.State,s.id)).ToArray())
            {
                yield return Match(slot);
                if(a.plan.Unlocked(a.State)>slot.room)
                {
                    Check(!a.doors[slot.room].activeSelf,"本版真实解锁第 "+(slot.room+1)+" 道门");
                    Vector3[] points={new Vector3(-3.25f,.035f,-5.73f),new Vector3(-3.25f,.035f,1.15f),new Vector3(3.35f,.035f,-2.81f)};
                    Vector3[] aims={new Vector3(-6.4f,.8f,-3.45f),new Vector3(-6.3f,.9f,4.42f),new Vector3(6.0f,.9f,2.83f)};
                    Stage(points[slot.room],aims[slot.room]);yield return Shot("10_训练室_"+(slot.room+1),false);
                }
            }
            yield return FreePiece("H02",new Vector3(19,0,-17.7f),30);yield return FreePiece("F07",new Vector3(21.1f,0,-20),75);yield return FreePiece("P12",new Vector3(22.4f,0,-15.7f),0);
            var lamp=a.State.placedFurniture.Single(p=>p.itemId=="H02"&&string.IsNullOrEmpty(p.targetSlot));
            var socket=StudioRules.Socket(lamp,a.Catalog[lamp.itemId],0);AtTarget(socket,-1,lamp.instanceId);yield return Frames();
            yield return Take("P01");yield return Aim(socket);yield return Frames();Check(a.Drag.Valid,"自由工坊植物灯的成年种植槽可用");yield return Release();
            yield return SystemMenu();yield return Click("save");File.WriteAllText(Path.Combine(output,"expected.json"),JsonUtility.ToJson(a.State,true));
            yield return Click("reset");yield return Click("reset");Check(a.State.garden.days==0&&a.plan.Unlocked(a.State)==0,"复原同时清空培养与训练状态");
            yield return Click("load");Check(a.plan.Unlocked(a.State)==3&&a.nursery.plots.All(p=>a.nursery.Mature(p.definition.id)),"恢复成年展厅、训练和自由工坊");
        }
        IEnumerator BotanicalWalk()
        {
            yield return Walk(a.plan.rooms[0].entry,"先进入客厅看成年目标");
            var goal=a.plan.Slot("L-leaf");yield return Aim(goal.position+Vector3.up*.28f);yield return new WaitForSecondsRealtime(.65f);
            var violet=Sample("P02");yield return Walk(AvailableStand(violet),"西翼幼株展台");yield return Aim(SamplePoint(violet));yield return Press();yield return Release();
            Check(a.Panel.Page==PanelPage.Inspect,"连续实走后读到对应幼株档案");yield return Click("photoNext");yield return Right();
            yield return Walk(StationStand(a.nursery.can),"培养工具台");yield return Aim(a.nursery.can.GetComponent<Collider>().bounds.center);yield return Press();yield return Release();
            Check(a.nursery.HasCan,"真实步行到培养台取壶");yield return Walk(AvailableStand(violet),"持壶返回紫罗兰");yield return Aim(SamplePoint(violet));yield return Press(4.22f);yield return Release();
            Check(a.State.garden.Find("P02").moisture>0,"连续路线中有效浇水");yield return Right();
            yield return Walk(StationStand(a.nursery.clock),"时间沙漏台");yield return Aim(a.nursery.clock.GetComponent<Collider>().bounds.center);yield return Press(.35f);yield return Release();
            Check(a.nursery.HasClock,"在行走路线中拿起沙漏");
            yield return Walk(AvailableStand(violet),"手持沙漏回到苗圃");yield return Aim(SamplePoint(violet));
            Check(a.nursery.HasClock&&a.LookAtExhibit(NurseryGallery.DialReach)==violet,"手持沙漏准星命中紫罗兰");yield return SpinCurrent("P02",1);yield return Right();
            yield return Walk(AvailableStand(violet),"回到已成熟植株");yield return Aim(SamplePoint(violet));yield return Press(.26f);
            Check(a.Mode==SpatialMode.CollectDrag,"连续路线抓取成年展样");yield return Aim(a.Panel.Get("receive").Point);yield return Release();yield return new WaitForSecondsRealtime(.3f);
            yield return Walk(goal.position+Vector3.back*1.75f,"再次进入客厅");yield return Take("P02");yield return Aim(goal.position);yield return Frames();
            Check(a.Drag.Valid,"实走路线成年植物对准目标");yield return Release();Check(SpatialPlan.Done(a.State,goal.id),"连续完成观察、培养、收藏和摆放闭环");
            yield return Shot("13_连续闭环终点");
        }
    }
}
