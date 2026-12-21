using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using Atelier.V2;
using Object=UnityEngine.Object;

namespace Atelier.Authoring
{
    public static partial class AtelierAuthoring
    {
        static readonly Vector2[] finalFurnitureSites={new Vector2(4.8f,-10.85f),new Vector2(8.0f,-10.85f),new Vector2(10.85f,-16.3f),new Vector2(4.65f,-14.90f),new Vector2(7.50f,-16.60f),new Vector2(10.55f,-20.70f),new Vector2(6.32f,-21.05f),new Vector2(4.40f,-24.15f),new Vector2(11.40f,-25),new Vector2(8.0f,-25.30f),new Vector2(11.15f,-11.35f)};
        static void PolishV2()
        {
            var scene=EditorSceneManager.OpenScene(V2Scene);var app=Object.FindObjectOfType<SpatialAtelier>();catalog=app.catalogItems.ToList();
            if(!GameObject.Find("V2 / courtyard circulation"))
            {
                // Keep a continuous limestone aisle on each side of the planted court.
                var gravel=GameObject.Find("Court gravel").transform;
                gravel.position=new Vector3(0,gravel.position.y,gravel.position.z);
                gravel.localScale=new Vector3(2.50f,gravel.localScale.y,gravel.localScale.z);
                foreach(var element in scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)))
                {
                    var pos=element.position;
                    if(element.name=="Court edge")
                    {
                        if(element.localScale.z>element.localScale.x)pos.x=Mathf.Sign(pos.x)*1.27f;
                        else{pos.x=0;element.localScale=new Vector3(2.63f,element.localScale.y,element.localScale.z);}
                    }
                    else if(element.name.StartsWith("Court pocket ") || element.name=="Plant medium")
                        pos.x=pos.x < -1.4f?-.84f:pos.x>0?.83f:-.63f;
                    else continue;
                    element.position=pos;
                }
                new GameObject("V2 / courtyard circulation");EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            if(!GameObject.Find("V2 / composition 02"))
            {
                Directory.CreateDirectory(".local/v2-scene-backups");string backup=".local/v2-scene-backups/before-composition.unity";
                if(!File.Exists(backup))File.Copy(V2Scene,backup);
                var fs=catalog.Where(d=>d.wing==CatalogueWing.Furniture).ToArray();
                for(int i=0;i<fs.Length;i++)
                {
                    string id=fs[i].id;var e=Object.FindObjectsOfType<Exhibit>().Single(t=>t.isSample&&t.itemId==id);
                    Vector3 p=e.transform.position;Vector3 delta=new Vector3(finalFurnitureSites[i].x-p.x,0,finalFurnitureSites[i].y-p.z);
                    foreach(var t in new[]{e.transform,GameObject.Find("展台 "+id).transform,GameObject.Find("标牌 "+id).transform,GameObject.Find("展签 "+id).transform})t.position+=delta;
                }
                foreach(var n in new[]{"入馆指南","入馆指南 / stand","入馆指南 / text"})GameObject.Find(n).transform.position+=new Vector3(1.65f,0,1.25f);
                GameObject.Find("入馆指南 / text").GetComponentInChildren<TextMeshPro>().text="共生空间设计馆\n中键唤出菜单　·　长按展品抓取";
                new GameObject("V2 / composition 02");EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            if(!GameObject.Find("V2 / brief cards"))
            {
                building=GameObject.Find("Pavilion • architecture and finishes").transform;Surfaces();
                for(int i=0;i<3;i++)
                {
                    var room=app.plan.rooms[i];float yaw=i==2?-90:90;
                    Vector3 pos=new Vector3(room.doorway.x+(i==2?.105f:-.105f),1.56f,i==0?-5.60f:i==1?1.28f:-5.55f);
                    var plaque=Box("学习说明 "+i,pos,new Vector3(2.08f,.58f,.036f),"Metal",false);plaque.transform.rotation=Quaternion.Euler(0,yaw,0);
                    string[] lessons={"沙发面向茶几，两侧留出通道。","侧窗照亮桌面，书架靠近工作位。","百叶调节视线，也改变附属植物采光。"};
                    Caption("课题文字 "+i,"0"+(i+1)+"　"+room.title+"\n"+lessons[i],pos+Quaternion.Euler(0,yaw,0)*Vector3.back*.023f,yaw,.92f,new Color(.90f,.93f,.80f));
                }
                new GameObject("V2 / brief cards");EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            var shader=Shader.Find("Atelier/Projected model");if(!shader)throw new Exception("Projected model shader missing");
            void Update(Material m,Color tint){m.shader=shader;m.SetColor("_BaseColor",tint);EditorUtility.SetDirty(m);}
            Update(app.validGlass,new Color(.49f,.81f,.65f,.35f));Update(app.invalidGlass,new Color(.92f,.54f,.35f,.32f));
            Update(app.targetGlass,new Color(.56f,.75f,.66f,.19f));Update(app.activeGlass,new Color(.93f,.85f,.55f,.42f));
            ContactSheets();AssetDatabase.SaveAssets();
            app.visitor.enabled=false;Physics.SyncTransforms();
            float area=V2Survey.Walkable(app.plan.gallery,new Vector2(0,-25.75f));app.visitor.enabled=true;
            if(area<=258.44f)throw new Exception("Final exhibition failed area test");
            File.WriteAllText("docs/V2/evidence/新展厅测量.txt",$"新展厅地面 26.00 × 20.60 米，毛面积 535.60 平方米。\n0.10 米格网、0.245 米半径站立胶囊，在最终展品和展台就位后测得连通可用面积 {area:F2} 平方米。\n原馆 180.56 平方米，原馆地板毛面积 258.44 平方米。");
            string Q(string x)=>"\""+x.Replace("\"","\"\"")+"\"";
            var csv=new StringBuilder("ID,名称,类别,来源,源文件与网格,Prefab,缩略图,尺寸,放置规则,插槽数,来源分类\n");
            foreach(var d in catalog)
            {
                bool added=additions.Any(r=>r[0]==d.id);
                var arts=d.IsPlant?Enumerable.Range(0,3).Select(i=>d.id+"_"+i):new[]{d.id};
                string paths=string.Join(" | ",arts.Select(n=>"SourceArt/"+n+".blend + "+Root+"Art/Models/"+n+".fbx"));
                if(!d.prefab||!d.thumbnail||d.IsPlant&&(d.stages.Length!=3||d.stages.Any(s=>!s)))throw new Exception("Incomplete "+d.id);
                csv.AppendLine(string.Join(",",new[]{d.id,d.title,d.wing.ToString(),added?"V2 新制 / Tools/make_v2_models.py":"复用本工程 / Tools/make_models.py",
                    paths,AssetDatabase.GetAssetPath(d.prefab),AssetDatabase.GetAssetPath(d.thumbnail),d.dimensions,d.placementRule,d.sockets.Length.ToString(),"AI_AssistedPrototype"}.Select(Q)));
            }
            File.WriteAllText("docs/V2/资产清单.csv",csv.ToString(),new UTF8Encoding(true));
            var all=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
            int miss=all.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            int mats=all.SelectMany(t=>t.GetComponents<Renderer>()).SelectMany(r=>r.sharedMaterials).Count(m=>!m||!m.shader);
            string audit=$"scene={scene.path}\nmissing_scripts={miss}\nmissing_materials={mats}\nexhibits={Object.FindObjectsOfType<Exhibit>().Count(e=>e.isSample)}\nitems={catalog.Count}\nrooms={app.plan.rooms.Length}\nslots={app.plan.slots.Length}\ngates={app.doors.Length}\nexhibition_area={area:F2}\n";
            File.WriteAllText("docs/V2/evidence/scene-audit.txt",audit);
            if(miss+mats!=0)throw new Exception(audit);
        }
        [MenuItem("Atelier/V2/Prepare release")]
        public static void ReleaseV2(){CreateV2();PolishV2();BuildV2();}
    }
}
