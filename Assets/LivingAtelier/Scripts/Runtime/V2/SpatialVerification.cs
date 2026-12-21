using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Atelier.V2
{
    // Explicit release verification. Camera/visitor fixtures position the observer for
    // individual cases; collection, menu picking, wheel turns and drops use device events.
    public sealed partial class SpatialVerification : MonoBehaviour
    {
        SpatialAtelier a;Mouse mouse;Keyboard keyboard;string output,job;bool held;
        readonly List<string> results=new List<string>();readonly List<string> errors=new List<string>();
        public void Begin(SpatialAtelier host)
        {
            a=host;var args=Environment.GetCommandLineArgs();job=args[Array.IndexOf(args,a.nursery?"-v3qa":"-v2qa")+1];
            int i=Array.IndexOf(args,a.nursery?"-v3evidence":"-v2evidence");output=i>=0?args[i+1]:Path.Combine(Application.persistentDataPath,a.nursery?"V3Verification":"V2Verification");
            int film=Array.IndexOf(args,a.nursery?"-v3film":"-v2film");if(film>=0)gameObject.AddComponent<SpatialFilm>().Begin(args[film+1],job=="motion"?30:10);
            Directory.CreateDirectory(output);InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            foreach(var d in InputSystem.devices.ToArray())if(d is Pointer||d is Keyboard)InputSystem.DisableDevice(d);
            mouse=InputSystem.AddDevice<Mouse>("Atelier V2 QA Mouse");keyboard=InputSystem.AddDevice<Keyboard>("Atelier V2 QA Keys");
            Application.logMessageReceived+=OnLog;StartCoroutine(Drive(a.nursery?V3Route():Route()));
        }
        void OnLog(string msg,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error)errors.Add(msg);}
        void OnDestroy(){Application.logMessageReceived-=OnLog;}
        IEnumerator Drive(IEnumerator task)
        {
            var stack=new Stack<IEnumerator>();stack.Push(task);
            while(stack.Count>0)
            {
                var it=stack.Peek();bool more=false;object next=null;Exception fault=null;
                try{more=it.MoveNext();if(more)next=it.Current;}catch(Exception e){fault=e;}
                if(fault!=null)
                {
                    results.Add("FAIL "+fault);
                    if(!Application.isBatchMode)yield return a.Capture(Path.Combine(output,"diagnostic-frame.png"),true);
                    Finish(2);yield break;
                }
                if(!more){stack.Pop();continue;}
                if(next is IEnumerator sub && !(next is CustomYieldInstruction))stack.Push(sub);else yield return next;
            }
            if(errors.Count>0){results.Add("FAIL "+string.Join(" | ",errors.Distinct()));Finish(2);}else Finish(0);
        }
        void Finish(int c){File.WriteAllLines(Path.Combine(output,job+"-checks.txt"),results);Debug.Log("V2_QA_EXIT "+c);Application.Quit(c);}
        void Check(bool ok,string fact){if(!ok)throw new Exception(fact);results.Add("PASS "+fact);Debug.Log("V2_CHECK "+fact);}
        IEnumerator Frames(int n=3){while(n-->0)yield return null;}
        void Input(Vector2 delta=default,float scroll=0,bool middle=false,bool right=false)
        {
            var s=new MouseState{delta=delta,scroll=new Vector2(0,scroll),position=new Vector2(Screen.width/2,Screen.height/2)};
            s=s.WithButton(MouseButton.Left,held).WithButton(MouseButton.Middle,middle).WithButton(MouseButton.Right,right);InputSystem.QueueStateEvent(mouse,s);
        }
        IEnumerator Aim(Vector3 world)
        {
            for(int i=0;i<75;i++)
            {
                var t=a.eye.transform;var v=(world-t.position).normalized;
                float dy=Mathf.DeltaAngle(t.eulerAngles.y,Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg);
                float dp=Mathf.DeltaAngle(Mathf.DeltaAngle(0,t.eulerAngles.x),-Mathf.Asin(Mathf.Clamp(v.y,-1,1))*Mathf.Rad2Deg);
                if(Mathf.Abs(dy)<.075f&&Mathf.Abs(dp)<.075f){Input();yield return Frames(2);yield break;}
                Input(Vector2.ClampMagnitude(new Vector2(dy,-dp)/.13f,130));yield return null;
            }
            throw new Exception("鼠标未能瞄准 "+world+"；当前方向 "+a.eye.transform.forward);
        }
        IEnumerator Middle(){Input(middle:true);yield return Frames();Input();yield return Frames(7);}
        IEnumerator Right(){Input(right:true);yield return Frames();Input();yield return Frames(3);}
        IEnumerator Escape(){InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));yield return Frames();InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Frames(5);}
        IEnumerator Press(float seconds=.05f){held=true;Input();yield return new WaitForSecondsRealtime(seconds);}
        IEnumerator Release(){held=false;Input();yield return Frames(4);}
        IEnumerator Click(string key)
        {
            var h=a.Panel.Get(key);Check(h!=null,"面板控件 "+key+" 可见");
            yield return Aim(h.Point);
            if(a.Panel.Hit(a.Aim)?.key!=key)throw new Exception("准星未命中控件 "+key+"，实际 "+a.Panel.Hit(a.Aim)?.key);
            yield return Press();yield return Release();
        }
        IEnumerator Shot(string name,bool ui=true)
        {
            if(Application.isBatchMode)yield return GalleryPlate(name,ui);
            else{if(ui)yield return AwaitReadablePanel(name);yield return Frames(4);yield return a.Capture(Path.Combine(output,name+".png"),ui);}
            Check(File.Exists(Path.Combine(output,name+".png")),"Player 实拍 "+name);
        }
        void Stage(Vector3 at,Vector3 look)
        {a.PlaceVisitor(new Vector3(at.x,.035f,at.z),look);}
        Exhibit Sample(string id)=>FindObjectsOfType<Exhibit>().Single(e=>e.isSample&&e.itemId==id);
        Vector3 SamplePoint(Exhibit e)=>e.GetComponent<Collider>().bounds.center;
        void AtExhibit(Exhibit e)
        {
            Stage(AvailableStand(e),e.GetComponent<Collider>().bounds.center);
        }
        IEnumerator Collect(string id,bool detailed=false)
        {
            if(a.Panel.IsOpen)a.Cancel();
            if(a.nursery&&HoloPanel.LegacyFusion.Contains(id)&&a.nursery.works.Length==4)
            {
                var index=Sample("X01");AtExhibit(index);yield return Frames(8);yield return Press();yield return Release();
                yield return Click("fusionArchive");yield return Click("archive:"+id);yield return ClosePages();
                Check(a.State.selectedCatalogIds.Contains(id),"训练用旧款仍可收纳 "+id);yield break;
            }
            var e=Sample(id);var pose=e.transform.localToWorldMatrix;AtExhibit(e);yield return Frames(8);
            if(a.nursery&&a.Catalog[id].HasCultivation&&a.nursery.Mature(id))
            {
                float readyBy=Time.unscaledTime+3f;
                while(!a.nursery.ReadyToCollect(a.Catalog[id])&&Time.unscaledTime<readyBy)yield return null;
                Check(a.nursery.ReadyToCollect(a.Catalog[id]),"成熟展品已完成展开 "+id);
            }
            Check(a.LookAtExhibit()==e,"真实展品射线 "+id);
            if(detailed)
            {
                yield return Press();yield return Release();Check(a.Panel.Page==PanelPage.Inspect,"左键单击打开空间检查页");
                var anchored=a.Panel.Anchor.position;yield return Click("left");
                var zoomPoint=a.Panel.Get("grab").Point;yield return Aim(zoomPoint);Input(scroll:120);yield return Frames();
                Check(Vector3.Distance(anchored,a.Panel.Anchor.position)<.002f,"瞄准不同控件时面板锚点稳定");
                yield return Shot("02_独立检查");yield return Press(.26f);
            }
            else yield return Press(.26f);
            float holdBy=Time.unscaledTime+.75f;
            while(held&&a.Mode==SpatialMode.Explore&&Time.unscaledTime<holdBy)yield return null;
            Check(a.Mode==SpatialMode.CollectDrag,"按住后产生独立副本 "+id);
            if(detailed)
            {
                yield return Release();Check(!a.State.selectedCatalogIds.Contains(id)&&!a.Drag.HasGhost,"框外释放不入库");
                AtExhibit(e);yield return Frames(6);yield return Press(.26f);
                yield return Right();yield return Release();Check(!a.State.selectedCatalogIds.Contains(id),"右键取消收纳");
                AtExhibit(e);yield return Frames(6);yield return Press(.26f);
            }
            var receiver=a.Panel.Get("receive");yield return Aim(receiver.Point);yield return Frames(4);
            Check(a.Drag.Valid,"准星与接收槽相交 "+id);
            if(detailed)yield return Shot("03_真实收纳目标");
            yield return Release();yield return new WaitForSecondsRealtime(.3f);
            Check((a.State.selectedCatalogIds.Contains(id)||a.State.garden?.WorkshopSample(id)!=null)&&e.transform.localToWorldMatrix==pose,"收藏成功且实体展品未移动 "+id);
        }
        void AtTarget(Vector3 point,int room,string parent=null)
        {
            if(!TryAtTarget(point,room,parent))throw new Exception("没有无阻挡的观察点 "+point);
        }
        bool TryAtTarget(Vector3 point,int room,string parent)
        {
            var bounds=room>=0?a.plan.rooms[room].floor:a.plan.freeFloor;
            for(int n=0;n<16;n++)
            {
                float yaw=n*22.5f;var at=point+Quaternion.Euler(0,yaw,0)*Vector3.back*1.85f;at.y=.035f;
                if(!SpatialPlan.Inside(bounds,at)||Physics.CheckCapsule(at+Vector3.up*.28f,at+Vector3.up*1.44f,.235f,1<<0|1<<9,QueryTriggerInteraction.Ignore))continue;
                var eye=at+Vector3.up*1.65f;var dir=point-eye;
                if(Physics.Raycast(eye,dir.normalized,out var block,dir.magnitude-.13f,1<<0|1<<9,QueryTriggerInteraction.Ignore))
                {var hit=block.collider.GetComponentInParent<Exhibit>();if(!hit||(hit.instanceId!=parent && a.State.Plant(parent)?.parentFurnitureInstanceId!=hit.instanceId))continue;}
                Stage(at,point);return true;
            }
            return false;
        }
        IEnumerator Take(string id,bool photo=false)
        {
            yield return Middle();
            if(!a.nursery)yield return Click("library");
            Check(a.Panel.Page==PanelPage.Library,"打开可直接拖出的设计库");
            yield return Click("cat"+(int)a.Catalog[id].wing);
            for(int i=0;i<6 && a.Panel.Get("take:"+id)==null;i++)yield return Click("next");
            var tile=a.Panel.Get("take:"+id);Check(tile!=null,"库中存在可抓取模型 "+id);
            if(photo)
            {
                yield return Shot("04_三维设计库");
                var pad=tile.face.rectTransform;bool blank=false;
                foreach(float x in new[]{8f,pad.rect.width-8f})
                {
                    yield return Aim(pad.TransformPoint(new Vector3(x,-8,0)));
                    if(a.Panel.Hit(a.Aim)!=null)continue;
                    yield return Press(.23f);blank=a.Mode==SpatialMode.Panel&&!a.Drag.HasGhost;yield return Release();break;
                }
                Check(blank,"按住空白衬板不能取出模型");
                yield return Aim(tile.Point);yield return Press();yield return Release();
                Check(a.Panel.Page==PanelPage.Inspect&&a.FromLibrary&&!a.Drag.HasGhost,"轻点三维展样只打开检查页");
                yield return Click("previewFinish");yield return Right();tile=a.Panel.Get("take:"+id);
                Check(tile!=null,"预览饰面后右键返回同一收藏页");
            }
            yield return Aim(tile.Point);Check(a.Panel.Hit(a.Aim)==tile,"准星命中可见三维表面 "+id);
            yield return Press(.23f);Check(a.Mode==SpatialMode.Placement&&a.Drag.Item==id,"按住三维模型并拖出 "+id);
        }
        IEnumerator SpinTo(float target)
        {
            int steps=Mathf.RoundToInt(Mathf.DeltaAngle(a.Drag.Angle,target)/15f);
            while(steps!=0){int sign=Math.Sign(steps);Input(scroll:120*sign);yield return Frames(2);Input();yield return Frames(2);steps-=sign;}
        }
        IEnumerator Match(TargetSlot s,bool detailed=false)
        {
            if(a.plan.surfaces&&(a.Catalog[s.itemId].wallMounted||a.Catalog[s.itemId].floorCover||s.onSupport)){yield return MatchRoomAccessory(s);yield break;}
            string parent=string.IsNullOrEmpty(s.parentSlot)?null:a.State.placedFurniture.Single(p=>p.targetSlot==s.parentSlot).instanceId;
            AtTarget(s.position,s.room,parent);yield return Frames(5);
            if(detailed)
            {
                yield return Take("F05");yield return Aim(s.position);Check(!a.Drag.Valid,"正确位置不能接受错误型号");
                yield return Right();yield return Release();Check(!SpatialPlan.Done(a.State,s.id),"取消后目标仍空闲");
            }
            yield return Take(s.itemId,detailed);yield return Aim(s.position);
            if(detailed){yield return SpinTo(s.yaw+90);Check(!a.Drag.Valid,"错误角度不能通过吸附");}
            yield return SpinTo(s.yaw);yield return Aim(s.position);yield return Frames(4);
            Check(a.Drag.Valid,"物品、房间、距离与角度匹配 "+s.id+" / "+a.Drag.Feedback);
            if(detailed)yield return Shot("05_第一人称吸附");
            yield return Release();Check(SpatialPlan.Done(a.State,s.id)&&!a.Targets.Visible(s.id),"松开后实体替代虚影 "+s.id);
        }
        IEnumerator WalkLink()
        {
            Stage(new Vector3(.78f,0,-9.72f),new Vector3(.78f,1.68f,-4));yield return Frames(6);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));yield return new WaitForSecondsRealtime(2.15f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Frames(3);
            Check(a.visitor.transform.position.z>-6.7f&&a.visitor.transform.position.y>-.1f,"W 键从新厅穿过原入口到训练区");
        }
        IEnumerator FreePiece(string id,Vector3 at,float angle)
        {
            AtTarget(at,-1);yield return Frames();yield return Take(id);yield return Aim(at);yield return SpinTo(angle);yield return Frames();
            Check(a.Drag.Valid,"自由区地面可放置 "+id+" / "+a.Drag.Feedback);yield return Release();
        }
        IEnumerator SystemMenu()
        {if(a.Panel.IsOpen)a.ClosePanel();yield return Escape();if(a.nursery)yield return Click("pause");Check(a.Panel.Page==PanelPage.Pause,"打开保存与系统页");}
        IEnumerator ClosePages()
        {
            if(!a.Panel.IsOpen)yield break;
            if(a.nursery&&a.Panel.Page!=PanelPage.Library)
            {if(a.Panel.Page!=PanelPage.Home)yield return Escape();yield return Escape();}
            else yield return Middle();
        }
        IEnumerator Route()
        {
            yield return new WaitForSecondsRealtime(1.1f);
            if(job=="read")
            {
                yield return SystemMenu();yield return Click("load");
                Check(JsonUtility.ToJson(a.State,true)==File.ReadAllText(Path.Combine(output,"expected.json")),"第二个 Player 完整恢复家具、植物、库、环境及三间训练进度");
                Check(a.plan.Unlocked(a.State)==3,"读档后自由工坊仍然开放");
                yield return Click("load");yield return Frames();
                Check(FindObjectsOfType<Exhibit>().Count(e=>!e.isSample)==a.State.placedFurniture.Count+a.State.placedPlants.Count,"再次读取没有重复实例");
                yield return Shot("12_跨进程恢复");yield break;
            }
            if(job=="endurance"){yield return Endurance();yield break;}
            if(job=="walk"){yield return Walkthrough();yield break;}
            if(job=="controls"||job=="free"){yield return ControlsFixture();yield break;}
            Check(a.Catalog.Count==28 && a.Catalog.Values.Count(d=>d.wing==CatalogueWing.Botanical)==13 && a.Catalog.Values.Count(d=>d.wing==CatalogueWing.Hybrid)==4,"28 项独立资产，11 家具器物、13 植物、4 融合家具");
            Check(!a.Panel.IsOpen && a.State.placedFurniture.Count==0 && a.State.placedPlants.Count==0,"默认无常驻菜单，三个样板间初始未布置");
            yield return new WaitForSecondsRealtime(5.1f);yield return Shot("01_展馆入口");yield return WalkLink();
            yield return Collect("F07",true);int amount=a.State.selectedCatalogIds.Count;yield return Collect("F07");Check(a.State.selectedCatalogIds.Count==amount,"重复收纳保持一个库存条目");
            foreach(string id in (job=="smoke"?new[]{"F05"}:a.Catalog.Keys.Where(id=>id!="F07").OrderBy(id=>id).ToArray()))yield return Collect(id);
            foreach(var s in a.plan.slots)
            {
                yield return Match(s,s==a.plan.slots[0]);
                if(s==a.plan.slots[0] && job=="smoke")yield break;
                if(a.plan.Unlocked(a.State)>s.room)
                {
                    Vector3[] views={new Vector3(-3.23f,.035f,-5.74f),new Vector3(-3.22f,.035f,1.13f),new Vector3(3.33f,.035f,-2.83f)};
                    Vector3[] aims={new Vector3(-6.48f,.78f,-3.55f),new Vector3(-6.35f,.82f,4.45f),new Vector3(6.02f,.87f,2.80f)};
                    Stage(views[s.room],aims[s.room]);yield return Shot("06_完成训练_"+(s.room+1),false);
                    Check(!a.doors[s.room].activeSelf,"对应门解锁 "+(s.room+1));
                }
            }
            Check(a.plan.Unlocked(a.State)==3,"三个挑战依次完成，自由工坊解锁");
            yield return FreePiece("H02",new Vector3(19,0,-17.7f),30);
            yield return FreePiece("F07",new Vector3(21.1f,0,-20.0f),75);
            yield return FreePiece("P12",new Vector3(22.4f,0,-15.7f),0);
            yield return ScreenStudy();yield return FreeActions();yield return SystemMenu();yield return Click("save");
            File.WriteAllText(Path.Combine(output,"expected.json"),JsonUtility.ToJson(a.State,true));
            Check(File.Exists(a.SaveFile),"真正写入隔离的 V2 设计存档");
            string valid=File.ReadAllText(a.SaveFile),before=JsonUtility.ToJson(a.State);
            try{File.WriteAllText(a.SaveFile,"{bad");yield return Click("load");Check(JsonUtility.ToJson(a.State)==before,"坏存档保留当前设计");}finally{File.WriteAllText(a.SaveFile,valid);}
            yield return Click("reset");yield return Click("reset");
            Check(a.plan.Unlocked(a.State)==0 && a.State.placedFurniture.Count==0 && File.ReadAllText(a.SaveFile)==valid,"确认复原后重锁训练，磁盘方案保留");
            yield return Click("load");Check(JsonUtility.ToJson(a.State)==before,"复原后读取恢复完整方案");
        }
        IEnumerator FreeActions()
        {
            var invalid=a.plan.freeDoor+Vector3.right*1.0f;AtTarget(invalid,-1);yield return Frames();
            int freeBefore=a.FreePieces;yield return Take("F02");yield return Aim(invalid);yield return Frames();
            Check(!a.Drag.Valid,"工坊入口保护带拒绝摆放 "+a.Drag.Feedback);yield return Release();Check(a.FreePieces==freeBefore,"无效释放不会写入实例");
            var lamp=a.State.placedFurniture.Single(p=>p.itemId=="H02"&&string.IsNullOrEmpty(p.targetSlot));
            var soil=StudioRules.Socket(lamp,a.Catalog[lamp.itemId],0);
            AtTarget(soil,-1,lamp.instanceId);yield return Frames();yield return Take("P01");yield return Aim(soil);yield return Frames();
            Check(a.Drag.Valid,"灯具内的真实种植槽可用 "+a.Drag.Feedback);yield return Release();
            var child=a.State.placedPlants.Single(p=>p.parentFurnitureInstanceId==lamp.instanceId);
            var from=lamp.position;var center=lamp.position+Vector3.up*1.56f;
            AtTarget(center,-1,lamp.instanceId);yield return Frames();Check(a.LookAtExhibit()?.instanceId==lamp.instanceId,"准星对准植物上方的灯罩");yield return Press(.23f);Check(a.Mode==SpatialMode.Placement && a.Drag.Item==lamp.itemId,"长按自由家具进入移动事务");
            yield return Right();yield return Release();Check(a.State.Piece(lamp.instanceId).position==from && a.View.Get(child.instanceId),"取消搬移恢复父子物体");
            AtTarget(center,-1,lamp.instanceId);yield return Frames();yield return Press(.23f);
            Vector3 to=new Vector3(19.9f,0,-17.6f);yield return Aim(to);yield return SpinTo(60);yield return Frames();
            Check(a.Drag.Valid,"已有家具可移动和旋转 "+a.Drag.Feedback);yield return Release();
            var moved=a.State.Piece(lamp.instanceId);Check(moved.position!=from && a.State.Plant(child.instanceId).parentFurnitureInstanceId==moved.instanceId && Vector3.Distance(a.View.Get(child.instanceId).transform.position,StudioRules.Socket(moved,a.Catalog[moved.itemId],0))<.01f,"植物随父家具移动");
            var shade=moved.position+Vector3.up*1.56f;
            AtTarget(shade,-1,lamp.instanceId);yield return Frames();Check(a.LookAtExhibit()?.instanceId==lamp.instanceId,"选中融合灯实体");yield return Press();yield return Release();
            yield return Click("lamp");yield return Click("finish");yield return Click("remove");Check(a.View.Get(child.instanceId)==null,"删除父家具同时移除植物");
            yield return SystemMenu();yield return Click("undo");Check(a.View.Get(child.instanceId)!=null,"撤销恢复父子家具和植物");yield return Middle();
            yield return Middle();yield return Click("environment");yield return Click("morning");yield return Middle();
            Vector3 lens=new Vector3(23.6f,.035f,-22.6f),aim=new Vector3(19.7f,.65f,-17.5f);
            Stage(lens,aim);yield return new WaitForSecondsRealtime(1.65f);yield return Shot("08_同机位清晨",false);
            yield return Middle();yield return Click("environment");yield return Click("dusk");yield return Click("stone");yield return Middle();
            Stage(lens,aim);yield return new WaitForSecondsRealtime(1.65f);yield return Shot("09_同机位黄昏",false);
            var p=a.State.placedPlants.Single(x=>x.plantId=="P12"&&x.onFloor);
            var plantCenter=a.View.Get(p.instanceId).GetComponent<Collider>().bounds.center;
            AtTarget(plantCenter,-1,p.instanceId);yield return Frames();yield return Press();yield return Release();var water=a.Panel.Get("water");Check(water!=null,"植物空间检查提供浇水");
            yield return Aim(water.Point);Check(a.Panel.Hit(a.Aim)?.key=="water","准星命中自由植物浇水控件");yield return Press(1.75f);yield return Release();Check(a.State.Plant(p.instanceId).wateredSinceLastGrowth,"持续准星按住完成浇水");
            yield return Middle();yield return Middle();yield return Click("environment");yield return Click("growth");
            Check(a.State.Plant(p.instanceId).stage==GrowthStage.Developing,"适宜的自由区植物推进一级");yield return Middle();
            Stage(new Vector3(23.6f,.035f,-22.6f),new Vector3(19.7f,.65f,-17.5f));yield return Frames();yield return Shot("10_自由方案",false);
            yield return Middle();yield return Click("summary");yield return Click("compare");Check(a.Before,"只读查看自由区初始方案");yield return Shot("11_初始对比",false);
            yield return Click("compare");yield return Shot("11b_同机位我的方案",false);
            var files=Path.Combine(Application.persistentDataPath,"Verification/V2/Captures");
            var prior=Directory.Exists(files)?Directory.GetFiles(files,"*.png").Length:0;
            yield return Click("photo");yield return Frames(8);
            Check(Directory.Exists(files)&&Directory.GetFiles(files,"*.png").Length==prior+1,"空间展示控件真实导出 PNG");
            yield return Middle();
        }

    }
}
