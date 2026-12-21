using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        sealed class ExperienceResources
        {
            public string label;
            public int rounds,materials,meshes,departures;
            public float seconds;
            public Dictionary<string,int> materialNames,meshNames;
        }

        static string ExperienceSaveFingerprint(string path)
        {
            if(!File.Exists(path))return "absent";
            using(var hash=SHA256.Create())
            using(var stream=File.OpenRead(path))return BitConverter.ToString(hash.ComputeHash(stream));
        }

        ExperienceResources ExperienceSnapshot(string label,int rounds,float began)
        {
            var materials=Resources.FindObjectsOfTypeAll<Material>();var meshes=Resources.FindObjectsOfTypeAll<Mesh>();
            return new ExperienceResources{label=label,rounds=rounds,seconds=Time.realtimeSinceStartup-began,
                materials=materials.Length,meshes=meshes.Length,departures=FindObjectsOfType<FrostDeparture>().Length,
                materialNames=materials.GroupBy(m=>m.name??"").ToDictionary(g=>g.Key,g=>g.Count()),
                meshNames=meshes.GroupBy(m=>m.name??"").ToDictionary(g=>g.Key,g=>g.Count())};
        }

        IEnumerator ExperienceSettle()
        {
            Check(!a.Panel.IsOpen&&!a.Drag.HasGhost,"界面周期结束后没有未完成拖动或面板");
            yield return new WaitForSecondsRealtime(.26f);yield return Frames(3);
            Check(FindObjectsOfType<FrostDeparture>().Length==0,"离场玻璃与文字已完成淡出并释放");
        }

        IEnumerator ExperienceCycle(Vector3 observer,Vector3 target,string slot)
        {
            Stage(observer,target);yield return Frames(3);yield return Aim(target);
            yield return new WaitForSecondsRealtime(.29f);
            Check(a.Targets.HintTarget==slot,"反复回到第三间时注视标签仍能恢复");
            yield return Middle();
            Check(a.Panel.Page==PanelPage.Library&&a.Panel.Category==CatalogueWing.Furniture&&a.Targets.HintTarget==null,
                "中键打开设计库，目标标签让出交互");
            yield return TapKey(Key.E);Check(a.Panel.Category==CatalogueWing.Botanical,"E 切植物分类");
            yield return TapKey(Key.E);Check(a.Panel.Category==CatalogueWing.Hybrid,"E 切融合分类");
            yield return TapKey(Key.Q);Check(a.Panel.Category==CatalogueWing.Botanical,"Q 返回植物分类");
            yield return TapKey(Key.Q);Check(a.Panel.Category==CatalogueWing.Furniture&&a.Panel.Get("take:F01"),"Q 返回带三维收藏的家具分类");
            yield return Escape();Check(a.Panel.Page==PanelPage.Home,"Esc 从设计库进入当前住宅主菜单");
            yield return Click("guide");Check(a.Panel.Page==PanelPage.Guide,"培养手册可反复打开");
            yield return Right();Check(a.Panel.Page==PanelPage.Home,"培养手册右键回主菜单");
            yield return Click("progress");Check(a.Panel.Page==PanelPage.Progress,"参观与摆放进度可反复打开");
            yield return Right();yield return Escape();Check(!a.Panel.IsOpen,"主菜单关闭后继续探索");

            AtExhibit(Sample("F01"));yield return Frames(3);yield return Press();yield return Release();
            Check(a.Panel.Page==PanelPage.Inspect&&a.InspectItem=="F01"&&a.Targets.HintTarget==null,"单击家具检查页未被目标标签拦截");
            yield return Right();Check(!a.Panel.IsOpen,"家具检查页右键关闭");
            yield return WorkAim("X03");yield return Press();yield return Release();
            Check(a.Panel.Page==PanelPage.Inspect&&a.InspectItem=="X03"&&a.Targets.HintTarget==null,"单击融合家具检查页未被目标标签拦截");
            yield return Right();Check(!a.Panel.IsOpen,"融合家具检查页右键关闭");
            yield return ExperienceSettle();
        }

        void WriteExperienceSoakReport(List<ExperienceResources> samples,int cycles,float began,bool completed)
        {
            var text=new StringBuilder();
            text.AppendLine("LIVING ATELIER · 当前住宅版界面反复操作采样");
            text.AppendLine("本机 Windows Player 样本；batchmode="+Application.isBatchMode+"。只代表本机与本次配置，不是全机型性能保证。");
            text.AppendLine("平均/P95仅供观察，不设FPS通过门槛；交互、错误与暖机后资源增长独立验收。");
            text.AppendLine("设备="+SystemInfo.graphicsDeviceName+"；Unity="+Application.unityVersion+"；分辨率="+Screen.width+"×"+Screen.height+
                "；画质="+QualitySettings.names[QualitySettings.GetQualityLevel()]+"；VSync="+QualitySettings.vSyncCount+"；帧率上限="+Application.targetFrameRate);
            var frames=frameTimes.Where(t=>t>0&&!float.IsNaN(t)&&!float.IsInfinity(t)).OrderBy(t=>t).ToArray();
            if(frames.Length>0)
            {
                double average=frames.Average(t=>(double)t);
                int p95=Mathf.Clamp(Mathf.CeilToInt(frames.Length*.95f)-1,0,frames.Length-1);
                text.AppendLine($"测量帧数={frames.Length}；平均帧时={average*1000:F2} ms；P95={frames[p95]*1000:F2} ms；最长={frames.Last()*1000:F2} ms；平均吞吐={1/average:F2} FPS");
            }
            text.AppendLine($"完成测量周期={cycles}；总耗时={Time.realtimeSinceStartup-began:F2} 秒；错误数={errors.Count}；路线完整结束={completed}");
            text.AppendLine("前三轮完整操作作为暖机；测量限40轮或90秒，另受约100秒总操作预算限制。暖机、资源枚举与主动清理不计入帧时。");
            text.AppendLine("阶段\t完成测量周期\t秒\tMaterial总数\tMesh总数\t未离场页面");
            foreach(var s in samples)text.AppendLine($"{s.label}\t{s.rounds}\t{s.seconds:F2}\t{s.materials}\t{s.meshes}\t{s.departures}");
            if(samples.Count>1)
            {
                var first=samples[0];var last=samples.Last();
                var settled=samples.LastOrDefault(s=>s.label=="测量末端：淡出后、主动卸载前")??last;
                text.AppendLine($"暖机→末端（未主动卸载）增量：Material {settled.materials-first.materials:+0;-0;0}；Mesh {settled.meshes-first.meshes:+0;-0;0}；各容差4。");
                void Growth(string type,Dictionary<string,int> before,Dictionary<string,int> after)
                {
                    foreach(var entry in after.Select(p=>new{p.Key,delta=p.Value-(before.TryGetValue(p.Key,out int old)?old:0)})
                        .Where(p=>p.delta>0).OrderByDescending(p=>p.delta).Take(12))text.AppendLine(type+"增长\t"+entry.Key+"\t+"+entry.delta);
                }
                Growth("Material",first.materialNames,settled.materialNames);Growth("Mesh",first.meshNames,settled.meshNames);
            }
            File.WriteAllText(Path.Combine(output,"experience-soak.txt"),text.ToString());
        }

        IEnumerator ExperienceSoakRoute()
        {
            Check(!Application.isEditor&&a.TestRun&&a.plan.Residence&&a.nursery&&a.SaveFile==GardenStorage.PathFor(true),"仅在住宅版Player隔离QA模式执行界面采样");
            string playerSave=GardenStorage.PathFor(false),fingerprint=ExperienceSaveFingerprint(playerSave);
            float began=Time.realtimeSinceStartup;int cycles=0;bool completed=false;
            var samples=new List<ExperienceResources>();frameTimes.Clear();monitoring=false;
            try
            {
                yield return Collect("F01");
                var slot=a.plan.Slot("family-reading");var ghost=GameObject.Find("目标 / "+slot.id);
                Check(ghost,"第三间仍有可识别的练习虚影");
                var center=SpatialVisual.BoundsOf(ghost).center;AtTarget(center,2);
                var observer=a.visitor.transform.position;
                for(int i=0;i<3;i++)yield return ExperienceCycle(observer,center,slot.id);
                GC.Collect();yield return Resources.UnloadUnusedAssets();yield return Frames(4);
                samples.Add(ExperienceSnapshot("三轮暖机后基线",0,began));
                float measuring=Time.realtimeSinceStartup;
                while(cycles<40&&Time.realtimeSinceStartup-measuring<90&&Time.realtimeSinceStartup-began<100)
                {
                    monitoring=true;yield return ExperienceCycle(observer,center,slot.id);monitoring=false;cycles++;
                    if(cycles%5==0)
                    {
                        samples.Add(ExperienceSnapshot("分段稳定点",cycles,began));
                        WriteExperienceSoakReport(samples,cycles,began,false);
                    }
                }
                monitoring=false;yield return ExperienceSettle();
                var settled=ExperienceSnapshot("测量末端：淡出后、主动卸载前",cycles,began);samples.Add(settled);
                // Record both counts: forced unloading must not conceal per-opening native leaks.
                GC.Collect();yield return Resources.UnloadUnusedAssets();yield return Frames(4);
                samples.Add(ExperienceSnapshot("主动清理后",cycles,began));
                completed=true;WriteExperienceSoakReport(samples,cycles,began,true);
                Check(cycles>=4,"在有界时长内完成至少四轮完整住宅界面交互（实际 "+cycles+" 轮）");
                Check(errors.Count==0,"住宅界面反复操作没有运行异常或错误");
                Check(settled.materials<=samples[0].materials+4,"暖机后材质实例没有逐轮累积，清理前增量 "+(settled.materials-samples[0].materials));
                Check(settled.meshes<=samples[0].meshes+4,"暖机后网格实例没有逐轮累积，清理前增量 "+(settled.meshes-samples[0].meshes));
                Check(ExperienceSaveFingerprint(playerSave)==fingerprint,"界面采样未写入或改变玩家正式存档");
            }
            finally
            {
                monitoring=false;
                if(!completed)WriteExperienceSoakReport(samples,cycles,began,false);
            }
        }
    }
}
