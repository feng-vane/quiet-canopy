using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Atelier
{
    public sealed partial class StudioVerification
    {
        IEnumerator WalkTo(Vector3 goal,float seconds,bool wall=false)
        {
            Vector3 at=app.walker.transform.position;Vector3 direction=goal-at;direction.y=0;
            app.mainCamera.transform.rotation=Quaternion.LookRotation(direction);app.Player.ReadView();
            InputSystem.QueueStateEvent(keys,new KeyboardState(UnityEngine.InputSystem.Key.W));
            float deadline=Time.realtimeSinceStartup+seconds;
            while(Time.realtimeSinceStartup<deadline)
            {
                var remaining=goal-app.walker.transform.position;remaining.y=0;if(remaining.magnitude<.15f)break;
                yield return null;
            }
            InputSystem.QueueStateEvent(keys,new KeyboardState());yield return Frames();
            var final=app.walker.transform.position;
            if(wall)Check(final.x<8.80f && final.x>8.15f,"Window collision stops eastward walk at x="+final.x.ToString("0.00"));
            else Check(Vector2.Distance(new Vector2(final.x,final.z),new Vector2(goal.x,goal.z))<.35f,"Walked to "+goal.ToString("F1"));
            Check(final.y>-.10f && final.y<.8f,"Visitor supported by valid floor");
        }
        IEnumerator Tour()
        {
            app.Travel("Gallery");
            yield return WalkTo(new Vector3(-2.9f,0,-1.56f),3.3f);
            yield return WalkTo(new Vector3(-.8f,0,-1.56f),2.6f);
            yield return WalkTo(new Vector3(.56f,0,-.56f),3.0f);
            yield return WalkTo(new Vector3(2.58f,0,-1.56f),3.5f);
            yield return WalkTo(new Vector3(2.60f,0,-5.50f),3.5f);
            yield return WalkTo(new Vector3(11,0,-5.50f),4.4f,true);
        }
        IEnumerator FullReview()
        {
            yield return Key(UnityEngine.InputSystem.Key.V);app.ChooseView(3,true);yield return Shot("02_Gallery_Material_Closeup",false);
            app.ChooseView(2,true);yield return Shot("04_Courtyard_Plant_Closeup",false);
            app.ChooseView(1,true);yield return Shot("03_Atelier_UserLayout_Morning",false);
            yield return Key(UnityEngine.InputSystem.Key.N);yield return Button("黄昏");yield return Button("清晨");yield return Button("黄昏");
            var light=StudioRules.PlantLight(app.State.Plant("initial-vane"),app.State,app.Catalog);
            yield return new WaitForSecondsRealtime(1.7f);
            yield return Key(UnityEngine.InputSystem.Key.V);app.ChooseView(1,true);yield return Shot("05_Atelier_SameCamera_Dusk",false);
            Check(Mathf.Approximately(light,StudioRules.PlantLight(app.State.Plant("initial-vane"),app.State,app.Catalog)),"Changing time leaves the ecological rule intact");
            yield return Key(UnityEngine.InputSystem.Key.N);yield return Button("清晨");yield return Button("浅色石材");yield return new WaitForSecondsRealtime(1.7f);
            yield return Key(UnityEngine.InputSystem.Key.V);app.ChooseView(1,true);
            string after=JsonUtility.ToJson(app.State);
            yield return Shot("08b_Layout_After",false);yield return Button("对比初始布置");
            yield return new WaitForSecondsRealtime(1.65f);yield return Shot("08a_Layout_Before",false);
            yield return Button("查看我的方案");Check(JsonUtility.ToJson(app.State)==after,"Read-only comparison retained After");
            yield return Key(UnityEngine.InputSystem.Key.Tab);app.Place("F01");
            var invalid=app.mainCamera.WorldToScreenPoint(new Vector3(1.8f,0,-2.1f));yield return At(invalid);
            Check(!app.Placement.Valid && app.Placement.Feedback.Contains("超出设计区"),"Protected floor rejects furniture with a reason");
            yield return Shot("06_Placement_Invalid_WithUI",true);
            yield return At(invalid,true);Check(JsonUtility.ToJson(app.State)==after,"Invalid click cannot commit a piece");
            yield return Key(UnityEngine.InputSystem.Key.Escape);Check(app.Placement.Pending==null,"Escape cancels the preview");
            var chosen=app.State.placedFurniture.Single(p=>!p.instanceId.StartsWith("initial-"));string id=chosen.instanceId;
            var xy=app.mainCamera.WorldToScreenPoint(chosen.position+Vector3.up*.42f);yield return At(xy,true);
            Check(app.Placement.Selected==id,"Selection ray resolves a user instance");
            yield return Button("饰面　/　原色");
            Check(app.State.Piece(id).materialVariantId=="Smoked" && app.State.Piece("initial-F01").materialVariantId=="Natural","Instance finish changes independently");
            var from=app.State.Piece(id).position;yield return Button("移动");var to=app.mainCamera.WorldToScreenPoint(new Vector3(7.2f,0,-.5f));
            yield return At(to);yield return Key(UnityEngine.InputSystem.Key.Q);yield return Key(UnityEngine.InputSystem.Key.Escape);
            Check(app.State.Piece(id).position==from,"Move cancellation restores committed transform");
            yield return Button("移动");yield return At(to);yield return Key(UnityEngine.InputSystem.Key.E);yield return At(to,true);
            Check(app.State.Piece(id).position!=from && Mathf.Approximately(app.State.Piece(id).rotationY,15),"Confirmed moved and rotated instance");
            yield return Key(UnityEngine.InputSystem.Key.Delete);Check(app.State.Piece(id)==null,"Delete removes selected instance");
            InputSystem.QueueStateEvent(keys,new KeyboardState(UnityEngine.InputSystem.Key.LeftCtrl,UnityEngine.InputSystem.Key.Z));yield return Frames();InputSystem.QueueStateEvent(keys,new KeyboardState());yield return Frames();
            Check(app.State.Piece(id)!=null,"Ctrl+Z restores the deleted instance");
            var lamp=app.State.Piece("initial-F05");yield return At(app.mainCamera.WorldToScreenPoint(lamp.position+Vector3.up*.8f),true);
            yield return Button("灯光　/　已开启");Check(!app.State.Piece(lamp.instanceId).lampEnabled && app.View.Get(lamp.instanceId).GetComponentInChildren<Light>().intensity==0,"Real lamp switched off");
            var vane=app.State.Piece("initial-F04");var kid=app.State.Plant("initial-vane");yield return At(app.mainCamera.WorldToScreenPoint(vane.position+Vector3.up*.82f),true);
            Check(app.Placement.Selected==vane.instanceId,"Screen selected");
            var slider=FindObjectsOfType<Slider>().Single();var rt=(RectTransform)slider.transform;var rect=rt.rect;
            Vector2 left=RectTransformUtility.WorldToScreenPoint(null,rt.TransformPoint(new Vector2(rect.xMin+1,rect.center.y)));
            int steps=app.History.Count;yield return At(left,true);
            Check(app.State.Piece(vane.instanceId).screenOpenness<.1f && app.History.Count==steps+1,"Vane gesture commits one undo entry");
            Check(!StudioRules.Suitable(StudioRules.PlantLight(kid,app.State,app.Catalog),app.Catalog["P01"].preferredLight),"Closing fins makes the attached reed unsuitable");
            app.Edit(s=>s.Plant("initial-vane").wateredSinceLastGrowth=true);
            var stage=kid.stage;app.Growth();Check(app.State.Plant(kid.instanceId).stage==stage,"Watered reed cannot grow in unsuitable filtered light");
            app.Edit(s=>s.Piece(vane.instanceId).screenOpenness=1);yield return new WaitForSecondsRealtime(.6f);app.Growth();
            Check(app.State.Plant(kid.instanceId).stage>stage,"Opening fins enables the same watered reed to grow");
            // Check all parent-child effects against actual objects, also covered by PlayMode.
            app.Edit(s=>s.Remove(vane.instanceId));Check(app.View.Get(kid.instanceId)==null,"Removing the screen removes its plant");
            app.Undo();Check(app.View.Get(kid.instanceId).transform.parent==app.View.Get(vane.instanceId).transform,"Undo restores unique parent-child hierarchy");
            yield return Tour();
            app.Switch(Mode.Pause);yield return Button("保存方案");var disk=File.ReadAllBytes(DesignStorage.SavePath);
            yield return Button("恢复初始布置");yield return Button("确认恢复初始布置");
            Check(disk.SequenceEqual(File.ReadAllBytes(DesignStorage.SavePath)),"Reset preserves on-disk design");yield return Button("读取方案");
        }
        IEnumerator Endurance()
        {
            var layout=app.State.Copy();
            for(float z=-4.1f;z<4.55f && layout.placedFurniture.Count<14;z+=.9f)
            for(float x=3.36f;x<8.11f && layout.placedFurniture.Count<14;x+=.95f)
            {
                var p=new Piece{instanceId="stress-"+layout.placedFurniture.Count,itemId="F06",position=new Vector3(x,0,z)};
                if(StudioRules.Placement(p,layout,app.Catalog)==null)layout.placedFurniture.Add(p);
            }
            foreach(var parent in layout.placedFurniture.Where(p=>p.itemId=="F06"))
            {
                if(layout.placedPlants.Count>=8)break;
                if(layout.placedPlants.Any(p=>p.parentFurnitureInstanceId==parent.instanceId))continue;
                layout.placedPlants.Add(new Plant{instanceId="stress-leaf-"+parent.instanceId,plantId="P02",parentFurnitureInstanceId=parent.instanceId,socketId="S0",stage=GrowthStage.Mature});
            }
            app.Edit(s=>{s.placedFurniture=layout.placedFurniture;s.placedPlants=layout.placedPlants;});
            Check(app.State.placedFurniture.Count==14 && app.State.placedPlants.Count==8,"Maximum layout: 14 furniture / 8 plants");
            var samples=new List<float>(90000);var exceptions=new List<string>();int cycles=0;
            Application.LogCallback callback=(m,st,type)=>{if(type==LogType.Exception || type==LogType.Error)exceptions.Add(m);};
            Application.logMessageReceived+=callback;
            yield return new WaitForSecondsRealtime(4);float start=Time.realtimeSinceStartup,checkpoint=start;
            int initialObjects=FindObjectsOfType<GameObject>().Length,minObjects=int.MaxValue,maxObjects=0;
            while(Time.realtimeSinceStartup-start<900f)
            {
                samples.Add(Time.unscaledDeltaTime);
                if(Time.realtimeSinceStartup>=checkpoint)
                {
                    checkpoint+=3;cycles++;
                    switch(cycles%8)
                    {
                        case 0:app.Travel("Gallery");break;
                        case 1:app.Inspect("F01");break;
                        case 2:app.Switch(Mode.Library);break;
                        case 3:app.Switch(Mode.Arrange);app.Placement.Select("initial-F05");break;
                        case 4:app.Switch(Mode.Environment);app.Edit(s=>s.environmentPresetId=s.environmentPresetId=="Morning"?"Dusk":"Morning");app.Growth();break;
                        case 5:app.Switch(Mode.Review);app.ChooseView(cycles/8);break;
                        case 6:app.Compare();break;
                        case 7:app.Switch(Mode.Explore);break;
                    }
                    int count=FindObjectsOfType<GameObject>().Length;minObjects=Math.Min(minObjects,count);maxObjects=Math.Max(maxObjects,count);
                    if(cycles%20==0)File.WriteAllText(Path.Combine(output,"endurance-progress.txt"),$"{Time.realtimeSinceStartup-start:F1}s / 900; {cycles} transitions; {samples.Count} frames; {exceptions.Count} errors");
                }
                yield return null;
            }
            Application.logMessageReceived-=callback;samples.Sort();float duration=samples.Sum();
            var report=$"Device: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsMemorySize} MB), {SystemInfo.systemMemorySize} MB RAM\nPlayer: {Application.unityVersion}; release standalone; {Screen.width}x{Screen.height}; {QualitySettings.names[QualitySettings.GetQualityLevel()]}; vSync={QualitySettings.vSyncCount}; target={Application.targetFrameRate}\n"+
                $"Elapsed: {Time.realtimeSinceStartup-start:F2}s; frames={samples.Count}; mean FPS={samples.Count/duration:F2}; p95 frame ms={samples[(int)(samples.Count*.95f)]*1000:F2}; p99 frame ms={samples[(int)(samples.Count*.99f)]*1000:F2}; max frame ms={samples.Last()*1000:F2}\n"+
                $"Capacity: {app.State.placedFurniture.Count}/{app.State.placedPlants.Count}; mode changes={cycles}; live GameObjects initial={initialObjects}, min={minObjects}, max={maxObjects}; errors={exceptions.Count}\n"+string.Join("\n",exceptions.Distinct());
            File.WriteAllText(Path.Combine(output,"performance.txt"),report);Check(exceptions.Count==0,"15-minute sequence completed without runtime errors");
            Check(app.State.placedFurniture.Count==14 && app.State.placedPlants.Count==8,"No unbounded instance growth");
            app.Switch(Mode.Review);app.ChooseView(1,true);yield return Shot("Capacity_14_8",false);
        }
    }
}
