using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Atelier
{
    // Explicit opt-in Player acceptance runner. Uses isolated QA storage and queues
    // device events through the same Input System and UI entry points as the visitor.
    public sealed partial class StudioVerification : MonoBehaviour
    {
        StudioApp app;Keyboard keys;Mouse mouse;string output,job;Vector2 pointer;
        readonly List<string> checks=new List<string>();
        public static bool Enabled=>Array.IndexOf(Environment.GetCommandLineArgs(),"-atelierQA")>=0;
        public void StartRun(StudioApp host)
        {
            app=host;var args=Environment.GetCommandLineArgs();job=args[Array.IndexOf(args,"-atelierQA")+1];
            int flag=Array.IndexOf(args,"-atelierEvidence");output=flag>=0?args[flag+1]:Path.Combine(Application.persistentDataPath,"Verification");
            Directory.CreateDirectory(output);InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            foreach(var d in InputSystem.devices.ToArray())if(d is Pointer || d is Keyboard)InputSystem.DisableDevice(d);
            keys=InputSystem.AddDevice<Keyboard>("Studio QA keys");mouse=InputSystem.AddDevice<Mouse>("Studio QA pointer");
            StartCoroutine(Safe(Route()));
        }
        IEnumerator Safe(IEnumerator run)
        {
            var stack=new Stack<IEnumerator>();stack.Push(run);
            while(stack.Count>0)
            {
                var top=stack.Peek();bool more=false;object next=null;Exception fault=null;
                try{more=top.MoveNext();if(more)next=top.Current;}catch(Exception e){fault=e;}
                if(fault!=null){checks.Add("FAIL  "+fault);Finish(2);yield break;}
                if(!more){stack.Pop();continue;}
                if(next is IEnumerator nested && !(next is CustomYieldInstruction))stack.Push(nested);
                else yield return next;
            }
            Finish(0);
        }
        void Finish(int code){File.WriteAllLines(Path.Combine(output,job+"-checks.txt"),checks);Debug.Log("ATELIER_QA_EXIT "+code);Application.Quit(code);}
        void Check(bool ok,string fact)
        {if(!ok)throw new Exception(fact);checks.Add("PASS  "+fact);Debug.Log("ATELIER_CHECK "+fact);}
        IEnumerator Frames(int n=3){for(int i=0;i<n;i++)yield return null;}
        IEnumerator Key(Key key)
        {InputSystem.QueueStateEvent(keys,new KeyboardState(key));yield return Frames();InputSystem.QueueStateEvent(keys,new KeyboardState());yield return Frames();}
        void Pointer(Vector2 at,bool pressed=false,Vector2 delta=default)
        {
            pointer=at;var s=new MouseState{position=at,delta=delta}.WithButton(MouseButton.Left,pressed);InputSystem.QueueStateEvent(mouse,s);
        }
        IEnumerator At(Vector2 pos,bool click=false)
        {Pointer(pos);yield return Frames();if(click){Pointer(pos,true);yield return Frames();Pointer(pos);yield return Frames();}}
        IEnumerator Button(string label)
        {
            var b=FindObjectsOfType<Button>().SingleOrDefault(x=>x.name==label);
            Check(b!=null,"Visible button "+label);
            var rt=(RectTransform)b.transform;var point=RectTransformUtility.WorldToScreenPoint(null,rt.TransformPoint(rt.rect.center));
            yield return At(point,true);
        }
        IEnumerator Shot(string name,bool ui)
        {
            yield return Frames(5);string err=null;
            yield return CaptureService.Frame(app,Path.Combine(output,name+".png"),ui,e=>err=e);
            Check(err==null,"Final frame "+name+" "+Screen.width+"x"+Screen.height+(err??""));
        }
        IEnumerator AcquireFirst()
        {
            yield return Key(UnityEngine.InputSystem.Key.G);yield return Frames(8);
            Check(app.Player.Target && app.Player.Target.itemId=="F01","Gallery viewpoint targets Arc Lounge");
            yield return Key(UnityEngine.InputSystem.Key.E);Check(app.Mode==Mode.Inspect,"按 E 进入独立展品预览");yield return Shot("10_Inspect_zhCN",true);
            var real=GameObject.FindObjectsOfType<Exhibit>().First(x=>x.itemId=="F01" && x.isSample);
            var saved=real.transform.localToWorldMatrix;
            var previewCamera=Camera.allCameras.Single(c=>c.targetTexture==app.Study.Image);var previewOrigin=previewCamera.transform.position;
            var tex=FindObjectsOfType<RawImage>().First(x=>x.name=="Turntable");var rect=(RectTransform)tex.transform;
            var at=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            yield return At(at);Pointer(at,true);yield return Frames();Pointer(at+new Vector2(64,12),true,new Vector2(64,12));yield return Frames();Pointer(at);yield return Frames();
            var scroll=new MouseState{position=at,scroll=new Vector2(0,120)};InputSystem.QueueStateEvent(mouse,scroll);yield return Frames();
            Check(Vector3.Distance(previewOrigin,previewCamera.transform.position)>.02f,"Drag and wheel change the isolated study lens");
            Check(real.transform.localToWorldMatrix==saved,"Inspection gestures leave original transform intact");
            yield return Button("加入设计库");yield return Button("已加入设计库");Check(app.State.selectedCatalogIds.SequenceEqual(new[]{"F01"}),"Selection is idempotent");
            yield return Key(UnityEngine.InputSystem.Key.B);Check(app.Mode==Mode.Library,"B opens Palette");yield return Button("摆放　/　弧背休闲椅");
            var pt=app.mainCamera.WorldToScreenPoint(new Vector3(6.6f,0,-1.1f));
            yield return At(pt);Check(app.Placement.Valid,"Valid floor preview");yield return At(pt,true);
            Check(app.State.placedFurniture.Any(p=>!p.instanceId.StartsWith("initial-") && p.itemId=="F01"),"Pointer confirms a new lounge");
        }
        IEnumerator PlantCycle()
        {
            yield return Key(UnityEngine.InputSystem.Key.Tab);
            app.Player.Travel(new Vector3(-3.40f,.035f,-2.08f),new Vector3(-4.12f,1.19f,-.84f));yield return Frames(8);
            Check(app.Player.Target && app.Player.Target.itemId=="P01","Gallery targets Reed Fan");
            yield return Key(UnityEngine.InputSystem.Key.E);yield return Button("加入设计库");yield return Key(UnityEngine.InputSystem.Key.B);
            yield return Button("植物");yield return Button("摆放　/　细叶芦草");
            var slot=StudioRules.Court["Court-East"];var at=app.mainCamera.WorldToScreenPoint(slot);
            yield return At(at);Check(app.Placement.Valid,"Free court pocket accepts planting");yield return At(at,true);
            var id=app.Placement.Selected;Check(app.State.Plant(id)!=null,"Plant committed to court pocket");
            yield return Key(UnityEngine.InputSystem.Key.Tab);
            app.Player.Travel(new Vector3(1.82f,.035f,.22f),slot+Vector3.up*.23f);yield return Frames(8);
            Check(app.Player.Target && app.Player.Target.instanceId==id,"Explore ray reaches the new planting");
            InputSystem.QueueStateEvent(keys,new KeyboardState(UnityEngine.InputSystem.Key.F));yield return new WaitForSecondsRealtime(.48f);
            app.Player.Travel(new Vector3(1.82f,.035f,.22f),new Vector3(2.0f,3.1f,-3));
            yield return new WaitForSecondsRealtime(1.25f);
            Check(!app.State.Plant(id).wateredSinceLastGrowth,"Leaving the target cancels incomplete watering");
            app.Player.Travel(new Vector3(1.82f,.035f,.22f),slot+Vector3.up*.23f);yield return new WaitForSecondsRealtime(.42f);
            Check(!app.State.Plant(id).wateredSinceLastGrowth,"Returning to the target starts a fresh hold");
            yield return new WaitForSecondsRealtime(1.30f);
            int once=app.History.Count;yield return new WaitForSecondsRealtime(.32f);
            Check(app.History.Count==once,"Holding F after completion does not repeat the watering transaction");
            InputSystem.QueueStateEvent(keys,new KeyboardState());yield return Frames();
            Check(app.State.Plant(id).wateredSinceLastGrowth,"1.5-second F hold waters the target");
            yield return Key(UnityEngine.InputSystem.Key.N);yield return Button("预览成长");
            Check(app.State.Plant(id).stage==GrowthStage.Developing && !app.State.Plant(id).wateredSinceLastGrowth,"One growth cycle advances and consumes water");
            yield return Shot("07_Plant_Feedback_WithUI",true);
        }
        IEnumerator Route()
        {
            yield return new WaitForSecondsRealtime(1.25f);yield return Frames(6);
            Check(QualitySettings.activeColorSpace==ColorSpace.Linear && UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline,"Linear URP player");
            if(job.EndsWith("read"))
            {
                yield return Key(UnityEngine.InputSystem.Key.Escape);yield return Button("读取方案");
                string expected=File.ReadAllText(Path.Combine(output,"expected.json"));
                Check(JsonUtility.ToJson(app.State,true)==expected,"New Player process restored every serialized field");
                yield return Shot("Player_loaded",true);yield break;
            }
            if(job=="endurance"){yield return Endurance();yield break;}
            yield return Shot("01_Entry_Morning",false);yield return Shot("09_Player_Interface",true);
            yield return Key(UnityEngine.InputSystem.Key.H);
            Check(app.Help && app.Mode==Mode.Pause,"按 H 打开中文操作指南");
            yield return Shot("00_Visitor_Guide_zhCN",true);
            yield return Key(UnityEngine.InputSystem.Key.Escape);
            yield return AcquireFirst();yield return PlantCycle();
            if(app.items.Length==9)yield return FullReview();
            if(app.Mode!=Mode.Pause)app.Switch(Mode.Pause);
            yield return Button("保存方案");Check(File.Exists(DesignStorage.SavePath),"Save written by Player");
            File.WriteAllText(Path.Combine(output,"expected.json"),JsonUtility.ToJson(app.State,true));
        }

    }
}
