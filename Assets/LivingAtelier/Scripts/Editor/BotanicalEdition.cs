using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Atelier.V2;
using Object=UnityEngine.Object;

namespace Atelier.Authoring
{
    public static partial class AtelierAuthoring
    {
        public const string V3Scene=Root+"Scenes/LivingAtelier_V3.unity";
        static readonly string[] colorNames={"BotDeep","BotLeaf","BotLime","BotSilver","BotGold","BotLilac","BotWhite","BotEmber","BotWood","BotSand","BotFlask"};
        static readonly string[] colorHex={"395D49","557958","9AAB64","A4BAB0","DCAE58","A672BB","F4EFDA","DE854C","866954","BEA178","B2D1C6"};
        static void BotanicalMaterials()
        {
            Surfaces();
            Surface("MistEnamel","8BA395",null,.47f,.35f);Surface("SpunSteel","ADBCBA",null,.63f,.82f);
            Surface("LevelGlass","354B47",null,.72f,.28f);
            for(int i=0;i<colorNames.Length;i++)
            {
                var m=Surface(colorNames[i],colorHex[i],null,i==10?.82f:.24f);
                m.SetFloat("_Cull",0);
                if(i==10)
                {
                    m.SetFloat("_Surface",1);m.SetFloat("_ZWrite",0);m.SetFloat("_SrcBlend",5);m.SetFloat("_DstBlend",10);
                    m.SetOverrideTag("RenderType","Transparent");m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=3000;
                    var c=m.GetColor("_BaseColor");c.a=.22f;m.SetColor("_BaseColor",c);
                }
                EditorUtility.SetDirty(m);
            }
            foreach(string path in Directory.GetFiles(Root+"Art/Models","V3*.fbx"))
            {
                var importer=(ModelImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));
                if(importer.isReadable)continue;importer.isReadable=true;importer.SaveAndReimport();
            }
        }
        static Material EditionMaterial(string name,string shader,Color color)
        {
            string path=Root+"Art/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            var program=Shader.Find(shader);if(!program)throw new Exception("缺少着色器 "+shader);
            if(!m){m=new Material(program);AssetDatabase.CreateAsset(m,path);}else m.shader=program;
            m.SetColor(shader=="Atelier/Archive glass"?"_Tint":"_BaseColor",color);EditorUtility.SetDirty(m);return m;
        }
        static ItemDefinition[] BotanicalCatalog(ItemDefinition[] original)
        {
            string data=Root+"Herbarium";string gallery=Root+"UI/Herbarium";
            Directory.CreateDirectory(data);Directory.CreateDirectory(gallery);AssetDatabase.Refresh();
            var items=original.ToDictionary(i=>i.id);
            foreach(var line in File.ReadAllLines("docs/V3/植物清单.tsv").Skip(1).Where(l=>l.Length>0))
            {
                var row=line.Split('\t');string id=row[0],path=data+"/"+id+".asset";
                var d=AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if(!d){d=Object.Instantiate(items[id]);d.name=id;AssetDatabase.CreateAsset(d,path);}
                float Number(int i)=>float.Parse(row[i],CultureInfo.InvariantCulture);
                d.title=row[1];d.description=row[5]+" "+row[6];d.materials=row[3];d.placementRule="培养至成年后收纳。训练位匹配成年轮廓，自由区可落地或种在空槽。";
                d.botany=new BotanyProfile{latin=row[2],form=row[3],lightLabel=row[4],habit=row[5],change=row[6],days=int.Parse(row[7]),potScale=Number(8)};
                d.preferredLight=new Vector2(Number(9),Number(10));d.stages=Enumerable.Range(0,3).Select(i=>ModelPrefab("V3"+id+"_"+i)).ToArray();
                if(d.stages.Any(x=>!x))throw new IOException("缺少阶段 "+id);
                d.prefab=d.stages[0];d.sourceRecord="Tools/make_v3_botany.py · SourceArt/V3"+id+"_{0,1,2}.blend";
                var live=Object.Instantiate(d.stages[2]);var bounds=SpatialVisual.BoundsOf(live);Object.DestroyImmediate(live);
                float pot=.82f*d.botany.potScale;
                d.height=bounds.max.y;d.footprint=new Vector2(Mathf.Max(pot,2*Mathf.Max(-bounds.min.x,bounds.max.x)),Mathf.Max(pot,2*Mathf.Max(-bounds.min.z,bounds.max.z)));
                d.dimensions=$"成年株高 {d.height:0.00} 米 · 冠幅 {d.footprint.x:0.00} × {d.footprint.y:0.00} 米";
                d.botany.adultViews=PreviewSeries(d,items["F06"],gallery);d.thumbnail=d.botany.adultViews[0];
                EditorUtility.SetDirty(d);items[id]=d;
            }
            AssetDatabase.SaveAssets();return original.Select(old=>items[old.id]).ToArray();
        }
        public static void RefreshPlanterPortraits()
        {
            var app=Object.FindObjectOfType<SpatialAtelier>();
            var vessel=app.catalogItems.Single(d=>d.id=="F06");
            foreach(var d in app.catalogItems.Where(d=>d.IsPlant&&d.botany?.adultViews!=null&&d.botany.adultViews.Length==3)){
                var folder=Path.GetDirectoryName(AssetDatabase.GetAssetPath(d.botany.adultViews[0])).Replace('\\','/');
                d.botany.adultViews=PreviewSeries(d,vessel,folder);d.thumbnail=d.botany.adultViews[0];EditorUtility.SetDirty(d);
            }
            AssetDatabase.SaveAssets();
        }

        static Texture2D[] PreviewSeries(ItemDefinition d,ItemDefinition pot,string folder)
        {
            const int w=520,h=308,layer=30;var result=new Texture2D[3];
            var model=SpatialVisual.Copy(d,pot,true,out _,2);model.transform.position=new Vector3(0,100,0);
            foreach(var t in model.GetComponentsInChildren<Transform>())t.gameObject.layer=layer;
            foreach(var r in model.GetComponentsInChildren<Renderer>()){r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;}
            var camera=new GameObject("档案摄影机").AddComponent<Camera>();camera.enabled=false;camera.cullingMask=1<<layer;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.83f,.85f,.78f);camera.orthographic=true;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            var bounds=SpatialVisual.BoundsOf(model);var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);var old=RenderTexture.active;
            camera.targetTexture=rt;camera.aspect=(float)w/h;camera.nearClipPlane=.03f;camera.farClipPlane=20;
            try
            {
                for(int i=0;i<3;i++)
                {
                    var center=bounds.center+Vector3.up*(i==2?bounds.size.y*.20f:0);
                    var dir=Quaternion.Euler(i==2?14:9,i==1?113:i==2?19:-24,0)*Vector3.back;
                    camera.transform.position=center+dir*4;camera.transform.LookAt(center);
                    camera.orthographicSize=Mathf.Max(bounds.size.y*.61f,Mathf.Max(bounds.size.x,bounds.size.z)*.49f)*(i==2?.70f:1.04f);
                    camera.Render();RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
                    tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();string path=folder+"/"+d.id+"_"+i+".png";
                    File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(path);
                    result[i]=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                }
            }
            finally{camera.targetTexture=null;RenderTexture.active=old;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(camera.gameObject);Object.DestroyImmediate(model);}
            return result;
        }
        static void GeometryBox(GameObject o)
        {
            var bounds=SpatialVisual.BoundsOf(o);var box=o.AddComponent<BoxCollider>();
            box.center=o.transform.InverseTransformPoint(bounds.center);box.size=bounds.size+Vector3.one*.025f;
        }
        static CareStation InstrumentAt(string id,Instrument kind,Vector3 pos)
        {
            var model=ModelPrefab(id);if(!model)throw new Exception("缺少培养工具 "+id);
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(model);obj.transform.SetParent(building);obj.transform.position=pos;
            obj.name=kind==Instrument.Can?"培养器物 / 浇水壶":"培养器物 / 时间沙漏";obj.layer=9;
            GeometryBox(obj);var marker=obj.AddComponent<CareStation>();marker.kind=kind;return marker;
        }
        static void Rehang(SpatialAtelier app,NurseryGallery nursery)
        {
            var oldSamples=building.GetComponentsInChildren<Exhibit>().Where(e=>e.isSample&&e.itemId.StartsWith("P")).ToArray();
            foreach(var sample in oldSamples)
            {
                string id=sample.itemId;
                foreach(string prefix in new[]{"展台 ","标牌 ","展签 "}){var old=GameObject.Find(prefix+id);if(old)Object.DestroyImmediate(old);}
                Object.DestroyImmediate(sample.gameObject);
            }
            foreach(var t in building.Cast<Transform>().ToArray())
                if(t&&t.name.StartsWith("F06",StringComparison.Ordinal)&&t.position.x<0 && t.position.z< -7)Object.DestroyImmediate(t.gameObject);
            var plots=new List<NurseryPlot>();
            string[][] bays={new[]{"P05","P09","P10","P04"},new[]{"P07","P08","P11","P03"},new[]{"P02","P01","P06","P12","P13"}};
            string[] labels={"01　林冠与大叶","02　银叶与垂叶","03　花序与莲座"};
            for(int lane=0;lane<3;lane++)
            {
                float x=-11.28f+lane*2.84f;
                Box("苗圃 / 嵌铜展线 "+lane,x,.006f,-17.66f,.024f,.009f,15.6f,"Brass",false);
                for(int i=0;i<bays[lane].Length;i++)
                {
                    var d=app.catalogItems.Single(a=>a.id==bays[lane][i]);int count=bays[lane].Length;
                    float z=Mathf.Lerp(-24.02f,-11.1f,i/(float)(count-1)),rise=new[]{.24f,.43f,.62f}[lane];
                    float breadth=new[]{1.36f,1.08f,.85f}[lane];
                    Box("苗圃基座 "+d.id,new Vector3(x,rise*.5f,z),new Vector3(breadth,rise,breadth*.93f),"Stone");
                    var root=new GameObject("植物标本 "+d.id);root.transform.SetParent(building);root.transform.position=new Vector3(x,rise,z);root.layer=9;
                    var marker=root.AddComponent<Exhibit>();marker.itemId=d.id;marker.isSample=true;root.AddComponent<BoxCollider>();
                    var plot=root.AddComponent<NurseryPlot>();plot.definition=d;
                    var pot=(GameObject)PrefabUtility.InstantiatePrefab(app.catalogItems.Single(a=>a.id=="F06").prefab);
                    pot.transform.SetParent(root.transform,false);pot.transform.localScale=Vector3.one*d.botany.potScale;
                BotanicalCycle.FinishPot(pot,d);
                    plot.soil=new GameObject("土面").transform;plot.soil.SetParent(root.transform,false);plot.soil.localPosition=Vector3.up*BotanicalCycle.Soil(d);
                    plot.seedling=(GameObject)PrefabUtility.InstantiatePrefab(d.stages[0]);plot.seedling.transform.SetParent(plot.soil,false);
                    var box=root.GetComponent<BoxCollider>();var b=SpatialVisual.BoundsOf(root);box.center=root.transform.InverseTransformPoint(b.center);box.size=b.size;
                    Vector3 sign=new Vector3(x,rise*.50f,z-breadth*.465f-.019f);
                    Box("苗圃展签 "+d.id,sign,new Vector3(breadth*.92f,.148f,.015f),"Metal",false);
                    Caption("植物标签 "+d.id,d.id+"   "+d.title,sign+Vector3.back*.010f,0,.80f,new Color(.97f,.97f,.87f));plots.Add(plot);
                }
                Caption("苗圃分区标题 "+lane,labels[lane],new Vector3(x,2.04f,-7.20f),0,1.72f,new Color(.29f,.34f,.28f));
            }
            nursery.plots=plots.ToArray();
            Vector3 desk=new Vector3(-3.91f,.84f,-24.18f);
            Box("培养台 / 橡木台面",desk,new Vector3(1.92f,.08f,.80f),"Oak");
            foreach(float side in new[]{-.76f,.76f})Box("培养台 / 台脚",desk+new Vector3(side,-.43f,0),new Vector3(.075f,.82f,.59f),"Metal");
            nursery.can=InstrumentAt("V3WaterCan",Instrument.Can,desk+new Vector3(-.47f,.04f,0));
            nursery.clock=InstrumentAt("V3Hourglass",Instrument.Hourglass,desk+new Vector3(.54f,.04f,0));
            Caption("培养台展签","培养台    水壶   /   时间沙漏",desk+new Vector3(0,.16f,.25f),0,.84f,new Color(.17f,.24f,.20f));
            var dockPosition=new Vector3(6.34f,.035f,-19.15f);
            var disk=GameObject.CreatePrimitive(PrimitiveType.Cylinder);disk.name="时间座 / 家具";
            disk.transform.SetParent(building);disk.transform.position=dockPosition;disk.transform.localScale=new Vector3(.90f,.035f,.90f);
            disk.GetComponent<Renderer>().sharedMaterial=materials["Brass"];disk.layer=9;
            var dock=disk.AddComponent<CareStation>();dock.kind=Instrument.Dock;dock.index=CareStation.FurnitureDockId;
            nursery.docks=new[]{dock};
        }
        [MenuItem("Atelier/V3/Prepare botanical edition")]
        public static void PrepareV3()
        {
            if(!File.Exists(V3Scene)){var original=EditorSceneManager.OpenScene(V2Scene);EditorSceneManager.SaveScene(original,V3Scene,true);}
            var scene=EditorSceneManager.OpenScene(V3Scene);
            building=GameObject.Find("Pavilion • architecture and finishes").transform;
            if(AssetDatabase.IsValidFolder(Root+"Data/Herbarium")&&!AssetDatabase.IsValidFolder(Root+"Herbarium"))
            {
                string error=AssetDatabase.MoveAsset(Root+"Data/Herbarium",Root+"Herbarium");if(error.Length>0)throw new IOException(error);
            }
            var existing=Object.FindObjectOfType<SpatialAtelier>();
            if(existing.nursery){PolishBotanicalRoom(existing);return;}
            var app=Object.FindObjectOfType<SpatialAtelier>();BotanicalMaterials();
            var garden=app.gameObject.AddComponent<NurseryGallery>();garden.legacyItems=app.catalogItems.ToArray();
            app.catalogItems=BotanicalCatalog(garden.legacyItems);app.nursery=garden;Rehang(app,garden);
            app.panelGlass=EditionMaterial("V3 Archive sheet","Atelier/Archive glass",new Color(.79f,.82f,.76f,.91f));
            app.targetGlass=EditionMaterial("V3 Imprint","Atelier/Botanical projection",new Color(.37f,.59f,.55f,.61f));
            app.activeGlass=EditionMaterial("V3 Aligned","Atelier/Botanical projection",new Color(.78f,.75f,.54f,.69f));
            app.validGlass=EditionMaterial("V3 Valid","Atelier/Botanical projection",new Color(.50f,.69f,.59f,.51f));
            app.invalidGlass=EditionMaterial("V3 Invalid","Atelier/Botanical projection",new Color(.74f,.50f,.38f,.47f));
            garden.groundInk=EditionMaterial("V3 Contact","Atelier/Botanical projection",new Color(.36f,.53f,.49f,.86f));
            garden.waterMaterial=EditionMaterial("V3 Water","Atelier/Botanical projection",new Color(.45f,.70f,.74f,.73f));
            var board=GameObject.Find("入馆指南 / text");if(board)board.GetComponentInChildren<TMPro.TextMeshPro>().text="植物研究馆\n北侧成年样板   /   西翼苗圃";
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            PolishBotanicalRoom(app);
        }
        static void PolishBotanicalRoom(SpatialAtelier app)
        {
            Surfaces();
            if(!app.nursery.can.GetComponentsInChildren<MeshRenderer>().Any(r=>r.name=="Rain port 06"))
            {
                BotanicalMaterials();
                var outer=new GameObject("V3WaterCan");var art=Model("V3WaterCan");
                art.transform.SetParent(outer.transform,false);art.name="Authored mesh";
                PrefabUtility.SaveAsPrefabAsset(outer,Root+"Prefabs/V3WaterCan.prefab");Object.DestroyImmediate(outer);
                var prior=app.nursery.can;var pos=prior.transform.position;Object.DestroyImmediate(prior.gameObject);
                app.nursery.can=InstrumentAt("V3WaterCan",Instrument.Can,pos);
                if(!GameObject.Find("V3 / enamel instrument"))new GameObject("V3 / enamel instrument");
            }
            var outlets=app.nursery.can.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name=="Outlet plane"||r.name.StartsWith("Rain port ",StringComparison.Ordinal)).OrderBy(r=>r.name,StringComparer.Ordinal).ToArray();
            if(outlets.Length!=7)throw new Exception("花洒应有一个中心孔和六个外围孔。");
            var lip=outlets[0];
            app.nursery.showerPorts=outlets.Select(r=>app.nursery.can.transform.InverseTransformPoint(r.bounds.center)).ToArray();
            app.nursery.nozzleLocal=app.nursery.can.transform.InverseTransformPoint(lip.bounds.center);
            var mesh=lip.GetComponent<MeshFilter>().sharedMesh;
            var norm=lip.transform.TransformDirection(mesh.normals[0]).normalized;
            if(Vector3.Dot(norm,lip.bounds.center-app.nursery.can.transform.position)<0)norm=-norm;
            app.nursery.nozzleDirection=app.nursery.can.transform.InverseTransformDirection(norm);
            app.nursery.waterMaterial=EditionMaterial("V3 Water","Atelier/Water filament",new Color(.48f,.72f,.75f,.75f));
            app.nursery.hourglassVeil=EditionMaterial("V3 Amber veil","Atelier/Hourglass atmosphere",new Color(1f,.78f,.43f,.46f));
            app.panelGlass=EditionMaterial("V3 Archive sheet","Atelier/Archive glass",new Color(.79f,.82f,.76f,.74f));
            string path=Root+"Herbarium/CourseV3.asset";var plan=AssetDatabase.LoadAssetAtPath<SpatialPlan>(path);
            if(!plan){plan=Object.Instantiate(app.plan);plan.name="CourseV3";AssetDatabase.CreateAsset(plan,path);}
            foreach(var s in plan.slots)s.plantStage=s.itemId.StartsWith("P",StringComparison.Ordinal)?GrowthStage.Mature:GrowthStage.Seedling;
            app.plan=plan;EditorUtility.SetDirty(plan);
            foreach(var tex in app.catalogItems.Where(d=>d.IsPlant).SelectMany(d=>d.botany.adultViews))
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));
                if(importer.npotScale==TextureImporterNPOTScale.None&&!importer.mipmapEnabled)continue;
                importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=false;
                importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            }
            foreach(var station in app.nursery.docks)
            {
                if(!station)continue;
                var capsule=station.GetComponent<CapsuleCollider>();
                if(!capsule)continue;
                Object.DestroyImmediate(capsule);
                station.gameObject.AddComponent<MeshCollider>().sharedMesh=station.GetComponent<MeshFilter>().sharedMesh;
            }
            if(!GameObject.Find("V3 / workshop fascia"))
            {
                Surfaces();var old=GameObject.Find("培养台展签");if(old)Object.DestroyImmediate(old);
                var pos=new Vector3(-3.91f,.82f,-24.597f);
                Box("V3 / workshop fascia",pos,new Vector3(1.90f,.14f,.023f),"Metal",false);
                Caption("培养器物铭牌","培养器物   /   浇水壶     ·     时间沙漏",pos+Vector3.back*.016f,0,.80f,new Color(.96f,.96f,.87f));
            }
            FusionInstallation(app);
            SupportInstallation(app);
            InstallResidence(app);
            EditorSceneManager.MarkSceneDirty(app.gameObject.scene);EditorSceneManager.SaveScene(app.gameObject.scene);AssetDatabase.SaveAssets();
        }
        public static void RefreshV3ArtAndRelease()
        {
            PrepareV3();var app=Object.FindObjectOfType<SpatialAtelier>();BotanicalMaterials();
            app.catalogItems=BotanicalCatalog(app.nursery.legacyItems);PolishBotanicalRoom(app);
            ReleaseV3();
        }
        [MenuItem("Atelier/V3/Build Windows")]
        public static void ReleaseV3()
        {
            PrepareV3();var app=Object.FindObjectOfType<SpatialAtelier>();if(!app.nursery||app.nursery.plots.Length!=13||app.catalogItems.Count(i=>i.IsPlant && i.botany.adultViews.Count(t=>t)==3)!=13)throw new Exception("苗圃陈列或成年图集不完整。");
            app.visitor.enabled=false;Physics.SyncTransforms();float area=V2Survey.Walkable(app.plan.gallery,new Vector2(0,-25.75f));app.visitor.enabled=true;
            if(area<258.44f)throw new Exception("新展厅通道不足。");
            PlayerSettings.bundleVersion="3.0";EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(V3Scene,true)};
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{V3Scene},target=BuildTarget.StandaloneWindows64,locationPathName="Builds/Windows_V3/LivingAtelier.exe"});
            Directory.CreateDirectory("docs/V3/evidence");
            string audit=$"{report.summary.result} | {report.summary.platform} | errors={report.summary.totalErrors} | warnings={report.summary.totalWarnings} | bytes={report.summary.totalSize}\nscene={V3Scene}\nitems={app.catalogItems.Length}\nplants=13\nadult_images=39\nwalkable_gallery_m2={area:F2}";
            File.WriteAllText("docs/V3/evidence/build.txt",audit);Debug.Log("V3_BUILD "+audit);
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception(audit);
        }
    }
}
