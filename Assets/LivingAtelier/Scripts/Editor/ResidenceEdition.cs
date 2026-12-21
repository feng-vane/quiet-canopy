using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Atelier.V2;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Atelier.Authoring
{
    public static partial class AtelierAuthoring
    {
        static void InstallResidence(SpatialAtelier app)
        {
            var home=AssetDatabase.LoadAssetAtPath<SpatialPlan>(Root+"SurfaceStudio/ResidentialCourse.asset");
            if(!home||!home.Residence)throw new IOException("缺少已保存的样板房摆位数据。");
            app.plan=home;EditorUtility.SetDirty(app);
            foreach(var strip in app.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true))
                .Where(r=>(r.name=="Textile edging"||r.name=="Woven edge stripe")&&home.RoomAt(r.bounds.center)==2).ToArray())
                UnityEngine.Object.DestroyImmediate(strip.gameObject);
            string[] signs={"01　会客厅\n看成品与植物层次","02　窗边书房\n观察三处摆放关系","03　家庭公共区\n按虚影布置，完成后开放工坊"};
            for(int i=0;i<3;i++){var sign=GameObject.Find("训练 "+(i+1)+" / text");if(sign)sign.GetComponentInChildren<TextMeshPro>().text=signs[i];}
            foreach(var text in app.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<TextMeshPro>(true)))
            {
                if(text.text.Contains("三个训练样板间"))text.text="三间样板房　/　参观 · 观察 · 练习";
                else if(text.text.Contains("北侧成年样板"))text.text="植物研究馆\n北侧样板房  /  西翼养护台";
                else if(text.text.StartsWith("03　亲子互动"))text.text=text.text.Contains("\n")?"03　家庭公共区\n窗边会客，围桌交流。":"03　家庭公共区";
                else if(text.text.StartsWith("01　会客比例"))text.text="01　会客厅\n沙发、地毯与茶几同轴。";
                else if(text.text.StartsWith("02　窗边工作"))text.text="02　窗边书房\n侧窗照亮桌面，椅子靠近边桌。";
                else if(text.text=="02　自然书房")text.text="02　窗边书房";
                else if(text.text.Contains("放下沙漏")&&text.text.Contains("向前滚轮"))text.text=text.text.Replace("向前滚轮","前滚生长，后滚回溯");
            }
        }
        [MenuItem("Atelier/V3/Build residential edition")]
        public static void BuildResidence()
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.path!=V3Scene)
            {
                if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
                scene=EditorSceneManager.OpenScene(V3Scene);
            }
            var app=UnityEngine.Object.FindObjectOfType<SpatialAtelier>();InstallResidence(app);
            MaterialRefinement.Apply();
            ArchitectureRefinement.RefinePlanters();
            ArchitectureRefinement.ApplyToOpenScene();
            var d=GardenStorage.Empty();var defs=app.catalogItems.ToDictionary(i=>i.id);app.plan.PrepareResidence(d,defs,includePractice:true);
            SpatialStorage.Parse(JsonUtility.ToJson(d),app.plan,defs);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{V3Scene},target=BuildTarget.StandaloneWindows64,
                locationPathName="Builds/Windows_Residence/LivingAtelier.exe"});
            if(report.summary.result!=BuildResult.Succeeded)throw new IOException("住宅参观版构建失败");
            File.Copy(Root+"UI/Fonts/Gallery display licenses.txt","Builds/Windows_Residence/展厅题字字体许可.txt",true);
        }
    }
}
