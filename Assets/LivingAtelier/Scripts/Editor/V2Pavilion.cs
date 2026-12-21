using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Atelier.V2;
using Object=UnityEngine.Object;

namespace Atelier.Authoring
{
    public static partial class AtelierAuthoring
    {
        public const string V2Scene=Root+"Scenes/LivingAtelier_V2.unity";
        static TargetSlot Goal(string id,string item,int room,float x,float z,float yaw,float tolerance,float angle=20)
            =>new TargetSlot{id=id,itemId=item,room=room,position=new Vector3(x,0,z),yaw=yaw,magnet=tolerance*2.6f,tolerance=tolerance,angle=angle};
        static SpatialPlan PlanAsset()
        {
            string path=Root+"Data/SpatialPlan.asset";var p=AssetDatabase.LoadAssetAtPath<SpatialPlan>(path);if(p)return p;
            p=ScriptableObject.CreateInstance<SpatialPlan>();
            p.rooms=new[]{
                new StudyRoom{title="会客比例",lesson="沙发面向茶几。把灯和植物放在座面两侧，为起身和绕行留出空间。",floor=Rect.MinMaxRect(-8.74f,-6.66f,-2.71f,.03f),doorway=new Vector3(-2.54f,0,-3.4f),entry=new Vector3(-3.25f,0,-3.4f)},
                new StudyRoom{title="窗边工作",lesson="桌边采光、座椅朝向和收纳距离共同决定工作位是否好用。",floor=Rect.MinMaxRect(-8.74f,.42f,-2.71f,6.63f),doorway=new Vector3(-2.54f,0,3.45f),entry=new Vector3(-3.23f,0,3.45f)},
                new StudyRoom{title="亲自然休闲",lesson="用百叶隔断划分视线，把书架、座椅和附属植物组织成两个层次。",floor=Rect.MinMaxRect(2.76f,-6.63f,8.73f,6.63f),doorway=new Vector3(2.57f,0,-3.15f),entry=new Vector3(3.26f,0,-3.15f)}};
            p.slots=new[]{
                Goal("L-sofa","F07",0,-6.6f,-4.75f,0,.48f),Goal("L-table","F02",0,-6.55f,-2.80f,0,.32f),
                Goal("L-light","F05",0,-8.02f,-2.32f,0,.30f,35),Goal("L-leaf","P02",0,-4.14f,-2.38f,0,.36f,35),
                Goal("S-desk","F09",1,-7.15f,4.18f,90,.40f),Goal("S-chair","F10",1,-5.90f,4.20f,270,.29f),
                Goal("S-shelf","F11",1,-4.28f,5.94f,0,.38f),Goal("S-leaf","P04",1,-7.70f,1.68f,15,.37f,32),
                Goal("B-screen","F04",2,5.45f,.42f,0,.41f),Goal("B-shelf","H01",2,7.68f,3.9f,90,.39f),
                Goal("B-seat","F01",2,4.65f,3.18f,165,.32f),Goal("B-reed","P01",2,4.85f,.505f,0,.36f,35)};
            var attached=p.slots.Last();attached.parentSlot="B-screen";attached.socket=0;attached.position.y=.33f;
            p.gallery=Rect.MinMaxRect(-13,-27.6f,13,-7);p.freeFloor=Rect.MinMaxRect(13.40f,-23.68f,24.63f,-10.32f);
            p.freeDoor=new Vector3(13.0f,0,-16.4f);p.freeEntry=new Vector3(14.9f,0,-16.4f);
            p.arrival=new Vector3(-.08f,.035f,-26.38f);AssetDatabase.CreateAsset(p,path);return p;
        }
        static void Caption(string name,string text,Vector3 pos,float yaw,float size,Color color)
        {
            var carrier=new GameObject(name);carrier.transform.SetParent(building);carrier.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,yaw,0));
            var o=new GameObject("Lettering");o.transform.SetParent(carrier.transform,false);var t=o.AddComponent<TextMeshPro>();
            t.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChineseFontPath);t.text=text;t.fontSize=size;
            t.alignment=TextAlignmentOptions.Center;t.enableWordWrapping=false;t.color=color;t.rectTransform.sizeDelta=new Vector2(8,1);t.rectTransform.anchoredPosition3D=Vector3.zero;
        }
        static void PostSign(string n,string words,float x,float z,float width,float yaw=0)
        {
            var pos=new Vector3(x,1.36f,z);var slab=Box(n,pos,new Vector3(width,.55f,.065f),"Metal",false);
            slab.transform.rotation=Quaternion.Euler(0,yaw,0);
            Box(n+" / stand",x,.65f,z,.055f,1.30f,.055f,"Metal");
            Caption(n+" / text",words,pos+Quaternion.Euler(0,yaw,0)*Vector3.back*.039f,yaw,1.04f,new Color(.94f,.95f,.82f));
        }
        static void DoorWall(string n,float x,float z0,float z1,float door,float gap,float height)
        {
            float e=door-gap*.5f,b=door+gap*.5f;
            Box(n+" south",x,height*.5f,(z0+e)*.5f,.16f,height,e-z0,"Plaster");
            Box(n+" north",x,height*.5f,(b+z1)*.5f,.16f,height,z1-b,"Plaster");
            Box(n+" lintel",x,height-.09f,door,.19f,.18f,gap,"Oak");
        }
        static GameObject Gate(string n,Vector3 at,float gap)
        {
            var o=Box(n,at+Vector3.up*1.18f,new Vector3(.085f,2.36f,gap),"Glass");
            for(int i=-2;i<=2;i++)
            {
                var fin=Box(n+" fin",at+new Vector3(0,1.18f,i*gap/5f),new Vector3(.10f,2.36f,.075f),"Oak",false);
                fin.transform.SetParent(o.transform,true);
            }
            return o;
        }
        static void GalleryShell(SpatialPlan p)
        {
            Box("V2 / Exhibition floor",0,-.145f,-17.30f,26f,.28f,20.60f,"Stone").layer=SpatialPlan.FloorLayer;
            Box("V2 / Free floor",19,-.145f,-17,12,.28f,14,"Stone").layer=SpatialPlan.FloorLayer;
            // North opening connects to the old glazed entrance; the east opening leads to the free studio.
            foreach(int side in new[]{-1,1})Box("展馆 / 北翼",side*7.32f,2.10f,-7.08f,11.30f,4.20f,.20f,"Plaster");
            DoorWall("展馆 / 工坊共墙",13,-27.6f,-7f,-16.4f,2.88f,4.12f);
            Box("馆南 / 石窗台",0,.36f,-27.58f,26,.72f,.19f,"Stone");
            Box("馆南 / 玻璃",0,2.27f,-27.58f,26,3.12f,.05f,"Glass");
            for(int j=-6;j<=6;j++)Box("馆南 / 窗框",j*2.08f,2.15f,-27.55f,.061f,4.28f,.09f,"Metal");
            Box("西翼 / 低实墙",-12.98f,.52f,-17.30f,.19f,1.04f,20.60f,"Stone");
            Box("西翼 / 展窗",-12.98f,2.55f,-17.30f,.06f,3.05f,20.60f,"Glass");
            for(int j=0;j<10;j++)Box("西翼 / 细框",-12.98f,2.10f,-27.54f+j*2.23f,.09f,4.19f,.06f,"Metal");
            for(int side=-1;side<=1;side+=2)
                Box("采光廊顶",side*9.60f,4.23f,-17.30f,6.84f,.20f,20.6f,"Plaster",true,true);
            for(int j=0;j<11;j++)Box("展馆 / 天窗椽",0,4.12f,-27.30f+1.98f*j,12.62f,.19f,.115f,"Oak",false,true);
            foreach(float z in new[]{-24f,-10f})Box("工坊 / 端墙",19,1.98f,z,12,3.96f,.22f,"Plaster");
            Box("工坊 / 外窗台",25,.42f,-17,.22f,.84f,14,"Stone");
            Box("工坊 / 透明外窗",25,2.31f,-17,.055f,2.96f,14,"Glass");
            for(int j=0;j<=7;j++)Box("工坊 / 窗框",25,2,-24+j*2,.09f,4,.064f,"Metal");
            for(int j=0;j<7;j++)Box("工坊窄木梁",19,3.94f,-23.4f+j*2.00f,12,.13f,.14f,"Oak",false,true);
            Box("工坊檐",23.7f,4.05f,-17,2.6f,.15f,14,"Plaster",true,true);
            foreach(float x in new[]{-3.15f,3.18f})Box("展线 / 石地嵌条",x,.004f,-17.2f,.025f,.009f,19.3f,"Brass",false);
            Caption("收藏类别 / 植物","01　植物标本",new Vector3(-8.4f,3.15f,-7.20f),0,2.85f,Color.black);
            Caption("收藏类别 / 家具","02　家具研究",new Vector3(8.2f,3.15f,-7.20f),0,2.85f,Color.black);
            PostSign("融合展区","03　融合家具\n木作 · 种植 · 灯光",-.1f,-18.5f,1.42f);
            PostSign("入馆指南","共生空间设计馆\n中键打开手册　·　长按展品收纳",1.15f,-24.15f,2.40f);
            Caption("工坊馆名","04　自由创作工坊",new Vector3(19,2.56f,-10.14f),0,3.1f,Color.black);
            PostSign("学院方向","向前穿过入口　→　三个训练样板间",0,-8.92f,2.8f);
        }
        static void Samples(List<ItemDefinition> defs)
        {
            var fs=defs.Where(d=>d.wing==CatalogueWing.Furniture).ToArray();
            var ps=defs.Where(d=>d.wing==CatalogueWing.Botanical).ToArray();
            var hs=defs.Where(d=>d.wing==CatalogueWing.Hybrid).ToArray();
            void Sample(ItemDefinition d,Vector3 pos,float yaw)
            {
                float h=d.IsPlant?.45f:.10f;float w=d.footprint.x+.31f,depth=d.footprint.y+.32f;
                if(d.IsPlant){w=Mathf.Max(.78f,w*.75f);depth=Mathf.Max(.78f,depth*.75f);}
                var pl=Box("展台 "+d.id,pos+Vector3.up*h*.5f,new Vector3(w,h,depth),"Stone");pl.transform.rotation=Quaternion.Euler(0,yaw,0);
                float lift=h;
                if(d.IsPlant)
                {
                    var pot=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Prefabs/F06.prefab"));
                    pot.transform.SetParent(building);pot.transform.position=pos+Vector3.up*h;pot.transform.localScale=Vector3.one*.70f;lift+=.364f;
                }
                var obj=(GameObject)PrefabUtility.InstantiatePrefab(d.IsPlant?d.stages[2]:d.prefab);
                obj.transform.SetParent(building);obj.transform.SetPositionAndRotation(pos+Vector3.up*lift,Quaternion.Euler(0,yaw,0));obj.layer=9;
                var m=obj.AddComponent<Exhibit>();m.itemId=d.id;m.isSample=true;
                var col=obj.AddComponent<BoxCollider>();col.center=Vector3.up*d.height*.5f;col.size=new Vector3(d.footprint.x,Mathf.Max(.36f,d.height),d.footprint.y);
                Vector3 tag=pos+Quaternion.Euler(0,yaw,0)*new Vector3(0,Mathf.Max(.075f,h*.67f),-depth*.5f-.015f);
                var plate=Box("标牌 "+d.id,tag,new Vector3(Mathf.Max(.68f,Mathf.Min(w,1.18f)),.13f,.016f),"Metal",false);plate.transform.rotation=Quaternion.Euler(0,yaw,0);
                Caption("展签 "+d.id,d.id+"   "+d.title,tag+Quaternion.Euler(0,yaw,0)*Vector3.back*.014f,yaw,.64f,new Color(.95f,.93f,.80f));
            }
            Vector2[] fp={new Vector2(5.55f,-11),new Vector2(9.9f,-10.55f),new Vector2(10.4f,-15.25f),new Vector2(4.55f,-13.7f),new Vector2(6.20f,-16.25f),new Vector2(9.9f,-19.45f),new Vector2(6.18f,-20.52f),new Vector2(4.45f,-23.43f),new Vector2(10.66f,-23.73f),new Vector2(7.40f,-25.31f),new Vector2(10.07f,-13.04f)};
            for(int i=0;i<fs.Length;i++)Sample(fs[i],new Vector3(fp[i].x,0,fp[i].y),i%3==0?165:0);
            for(int i=0;i<ps.Length;i++){int row=i/3;float x=-11.15f+(i%3)*2.9f+(row%2)*.45f,z=-11.20f-row*3.32f+(i%3==1?.62f:0);Sample(ps[i],new Vector3(x,0,z),0);}
            Vector2[] hp={new Vector2(-1.75f,-12.15f),new Vector2(1.57f,-16.35f),new Vector2(-1.46f,-21.5f),new Vector2(1.58f,-22.13f)};
            for(int i=0;i<hs.Length;i++)Sample(hs[i],new Vector3(hp[i].x,0,hp[i].y),i==0?10:0);
        }
        static void StripOldGallery()
        {
            var ts=building.GetComponentsInChildren<Transform>(true);
            foreach(var e in building.GetComponentsInChildren<Exhibit>(true))if(e.isSample)Object.DestroyImmediate(e.gameObject);
            foreach(var t in ts)
            {
                if(!t)continue;string n=t.name;
                if(n.StartsWith("Gallery plinth ")||n.StartsWith("Engraved plate ")||n.StartsWith("Sign carrier • Inscription F0")||n.StartsWith("Sign carrier • Inscription P0")||
                   n=="Exhibit vessel"||n=="Closed glazed entry")Object.DestroyImmediate(t.gameObject);
                else if(n.StartsWith("Distant ridge"))t.localScale=new Vector3(1.85f,1,1.85f);
            }
            GameObject.Find("Continuous limestone slab").layer=SpatialPlan.FloorLayer;
            foreach(var t in building.GetComponentsInChildren<TextMeshPro>())
            {if(t.name.Contains("G A L L E R Y"))t.text="02　自然书房";else if(t.name.Contains("A T E L I E R")&&!t.name.Contains("L I V I N G"))t.text="03　亲自然休闲室";}
        }
        static Material Ghost(string name,Color color)
        {
            string path=Root+"Art/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(GhostSurface());m.name=name;m.SetColor("_BaseColor",color);AssetDatabase.CreateAsset(m,path);}
            return m;
        }
        [MenuItem("Atelier/V2/Create studio")]
        public static void CreateV2()
        {
            var defs=V2Catalog();var plan=PlanAsset();
            if(File.Exists(V2Scene)){EditorSceneManager.OpenScene(V2Scene);return;}
            var original=EditorSceneManager.OpenScene(Main);EditorSceneManager.SaveScene(original,V2Scene,true);
            var scene=EditorSceneManager.OpenScene(V2Scene);building=GameObject.Find("Pavilion • architecture and finishes").transform;
            StripOldGallery();GalleryShell(plan);Samples(defs);
            DoorWall("客厅侧墙",-2.54f,-6.90f,.22f,-3.4f,2.4f,2.75f);
            DoorWall("书房侧墙",-2.54f,.22f,6.83f,3.45f,2.38f,2.75f);
            Box("客厅书房分隔",-5.79f,1.39f,.22f,6.5f,2.78f,.17f,"Plaster");
            DoorWall("休闲室侧墙",2.57f,-6.90f,6.82f,-3.15f,2.48f,2.90f);
            Box("会客室地毯",-6.3f,.012f,-3.5f,3.94f,.022f,3.32f,"Felt",false);
            for(int i=0;i<3;i++)PostSign("训练 "+(i+1),"0"+(i+1)+"   "+plan.rooms[i].title,plan.rooms[i].doorway.x+(i==2?-.22f:.22f),plan.rooms[i].doorway.z+1.55f,1.40f,i==2?90:-90);
            var old=Object.FindObjectOfType<StudioApp>();var v=old.gameObject.AddComponent<SpatialAtelier>();
            v.plan=plan;v.catalogItems=defs.ToArray();v.environment=old.environment;v.eye=old.mainCamera;v.visitor=old.walker;v.typeface=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChineseFontPath);
            v.joinery=old.tap;v.waterSound=old.water;Object.DestroyImmediate(old);
            v.doors=new[]{Gate("书房 / 解锁门",plan.rooms[1].doorway,2.38f),Gate("休闲室 / 解锁门",plan.rooms[2].doorway,2.48f),Gate("自由工坊 / 解锁门",plan.freeDoor,2.88f)};
            v.validGlass=Ghost("V2 preview",new Color(.46f,.77f,.59f,.50f));v.invalidGlass=Ghost("V2 invalid",new Color(.84f,.52f,.32f,.50f));
            v.targetGlass=Ghost("V2 imprint",new Color(.58f,.69f,.54f,.24f));v.activeGlass=Ghost("V2 magnet",new Color(.82f,.79f,.49f,.57f));
            string glassPath=Root+"Art/Materials/Spatial panel.mat";v.panelGlass=AssetDatabase.LoadAssetAtPath<Material>(glassPath);
            if(!v.panelGlass){v.panelGlass=new Material(Shader.Find("Atelier/Spatial glass"));AssetDatabase.CreateAsset(v.panelGlass,glassPath);}
            foreach(string quality in new[]{"Gallery","Compact"})
            {var rp=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Root+"Settings/"+quality+".asset");rp.supportsCameraOpaqueTexture=true;EditorUtility.SetDirty(rp);}
            v.eye.GetUniversalAdditionalCameraData().requiresColorTexture=true;
            v.visitor.enabled=false;v.visitor.transform.position=plan.arrival;v.eye.transform.localPosition=Vector3.up*1.65f;
            v.eye.transform.LookAt(new Vector3(.2f,1.42f,-11));v.visitor.enabled=true;
            var lights=v.environment.accents.ToList();
            foreach(var pt in new[]{new Vector3(-8,3.45f,-17),new Vector3(7,3.53f,-17),new Vector3(19,3.24f,-16)})
            {var l=new GameObject("夜间展厅洗墙灯").AddComponent<Light>();l.transform.SetParent(building);l.transform.position=pt;l.type=LightType.Point;l.range=10;l.color=new Color(1,.85f,.66f);l.intensity=.65f;lights.Add(l);}
            v.environment.accents=lights.ToArray();
            // Include only architectural plaster faces that were added to this derivative scene.
            v.environment.wallFaces=v.environment.wallFaces.Concat(building.GetComponentsInChildren<Renderer>().Where(r=>r.sharedMaterial==materials["Plaster"] && r.gameObject.layer!=8)).Distinct().ToArray();
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(V2Scene,true)};
            Physics.SyncTransforms();v.visitor.enabled=false;
            float area=V2Survey.Walkable(plan.gallery,new Vector2(.0f,-25.75f));
            Directory.CreateDirectory("docs/V2/evidence");File.WriteAllText("docs/V2/evidence/新展厅测量.txt",$"新展厅地面 26.00 × 20.60 米，毛面积 535.60 平方米。相同胶囊和网格口径下，可通行连通面积 {area:F2} 平方米。\\n原馆实测 180.56 平方米；原地板毛面积 258.44 平方米。".Replace("\\n","\n"));
            if(area<258.44f)throw new Exception("Exhibition footprint is insufficient");
            v.visitor.enabled=true;Debug.Log($"V2_SCENE area={area:F2} catalog={defs.Count} slots={plan.slots.Length}");
        }
        public static void StudyV2()
        {
            CreateV2();var cam=Camera.main;var rt=new RenderTexture(1600,900,24);var old=RenderTexture.active;
            cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();Directory.CreateDirectory("Captures/V2");
            File.WriteAllBytes("Captures/V2/00_建筑相机研究.png",tex.EncodeToPNG());cam.targetTexture=null;RenderTexture.active=old;Object.DestroyImmediate(tex);rt.Release();Object.DestroyImmediate(rt);
        }
        [MenuItem("Atelier/V2/Build Windows")]
        public static void BuildV2()
        {
            CreateV2();PlayerSettings.bundleVersion="2.0";EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(V2Scene,true)};
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{V2Scene},target=BuildTarget.StandaloneWindows64,locationPathName="Builds/Windows_V2/LivingAtelier.exe"});
            string msg=$"{report.summary.result} | {report.summary.platform} | {report.summary.totalErrors} errors | {report.summary.totalWarnings} warnings | {report.summary.totalSize} bytes | {report.summary.totalTime}";
            File.WriteAllText("docs/V2/evidence/build-report.txt",msg+"\n"+V2Scene);Debug.Log("V2_BUILD "+msg);
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception(msg);
        }
    }
}
