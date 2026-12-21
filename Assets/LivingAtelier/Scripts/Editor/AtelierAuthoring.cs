using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using TMPro;

namespace Atelier.Authoring
{
    public static partial class AtelierAuthoring
    {
        public const string Root="Assets/LivingAtelier/";
        public const string Main=Root+"Scenes/LivingAtelier_Main.unity";
        public const string Slice=Root+"Scenes/Studio_FirstStudy.unity";
        static Dictionary<string,Material> materials=new Dictionary<string,Material>();
        static List<ItemDefinition> catalog;
        static Material Surface(string name,string color,string texture=null,float smooth=.35f,float metal=0)
        {
            string path=Root+"Art/Materials/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m)
            {
                m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                ColorUtility.TryParseHtmlString("#"+color,out Color c);m.SetColor("_BaseColor",c);
                m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",metal);
                if(texture!=null)m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Art/Textures/"+texture+".png"));
                if(name.StartsWith("Leaf") || name=="Shade")m.SetFloat("_Cull",0);
                AssetDatabase.CreateAsset(m,path);
            }
            materials[name]=m;return m;
        }
        static void Surfaces()
        {
            Surface("Oak","FFF4DE","QuarterOak",.34f);Surface("Walnut","A1856D","QuarterOak",.4f);
            Surface("Linen","C7C6AA","Basketweave",.18f);Surface("Metal","393E39",null,.48f,.68f);
            Surface("Brass","AB9569",null,.62f,.72f);Surface("Clay","D9CCB8","Limewash",.31f);
            Surface("Stone","FCF9EF","Travertine",.47f);Surface("Soil","4A4031","Travertine",.05f);
            Surface("LeafA","75926F","LeafSilk",.29f);Surface("LeafB","9DA97A","LeafSilk",.30f);Surface("LeafC","C2BA88","LeafSilk",.34f);
            Surface("Bark","997E60","QuarterOak",.14f);Surface("Shade","FFF1CE","Basketweave",.22f);
            Surface("Plaster","FFFCF6","Limewash",.18f);Surface("StoneWall","DCE0D4","Travertine",.33f);
            Surface("Gravel","BAB5A3","Travertine",.13f);Surface("Felt","839080","Basketweave",.11f);
            Surface("Reveal","655E50",null,.21f);Surface("Hills","A4B19E");Surface("Ridge","BAC3AE");
            var glass=Surface("Glass","B5D2CF");
            if(glass.renderQueue!=3000)
            {
                glass.SetFloat("_Surface",1);glass.SetFloat("_ZWrite",0);glass.SetFloat("_SrcBlend",5);glass.SetFloat("_DstBlend",10);
                glass.SetOverrideTag("RenderType","Transparent");glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");glass.renderQueue=3000;
                glass.SetColor("_BaseColor",new Color(.64f,.78f,.74f,.085f));EditorUtility.SetDirty(glass);
            }
        }
        static void SetupPipeline()
        {
            for(int level=0;level<2;level++)
            {
                string suffix=level==0?"Compact":"Gallery";
                string path=Root+"Settings/"+suffix+".asset";
                var rp=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if(!rp)
                {
                    string rdpath=Root+"Settings/"+suffix+"Renderer.asset";
                    AssetDatabase.CopyAsset("Packages/com.unity.render-pipelines.universal/Runtime/Data/UniversalRendererData.asset",rdpath);
                    var rd=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rdpath);
                    if(level==1)
                    {
                        var type=typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
                        if(type!=null)
                        {
                            var ao=(ScriptableRendererFeature)ScriptableObject.CreateInstance(type);ao.name="Ambient occlusion";AssetDatabase.AddObjectToAsset(ao,rd);
                            rd.rendererFeatures.Add(ao);
                            var ser=new SerializedObject(rd);var ids=ser.FindProperty("m_RendererFeatureMap");
                            if(ids!=null){ids.arraySize=1;AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ao,out string _,out long id);ids.GetArrayElementAtIndex(0).longValue=id;ser.ApplyModifiedPropertiesWithoutUndo();}
                            EditorUtility.SetDirty(rd);
                        }
                    }
                    rp=UniversalRenderPipelineAsset.Create(rd);rp.shadowDistance=level==0?15:28;
                    rp.msaaSampleCount=level==0?1:2;rp.renderScale=level==0?.88f:1;AssetDatabase.CreateAsset(rp,path);
                }
            }
            var high=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Root+"Settings/Gallery.asset");
            var low=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Root+"Settings/Compact.asset");
            GraphicsSettings.defaultRenderPipeline=high;
            for(int i=0;i<QualitySettings.names.Length;i++){QualitySettings.SetQualityLevel(i,false);QualitySettings.renderPipeline=i<2?low:high;}
            QualitySettings.SetQualityLevel(QualitySettings.names.Length-1,true);
            QualitySettings.vSyncCount=0;
            PlayerSettings.colorSpace=ColorSpace.Linear;PlayerSettings.companyName="Living Atelier Studio";PlayerSettings.productName="LIVING ATELIER";
            PlayerSettings.bundleVersion="1.0";PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;PlayerSettings.runInBackground=true;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);
        }
        static readonly string[] titles={"弧背休闲椅","圆石边桌","双槽种植长凳","百叶种植隔断","环光落地灯","素陶花盆","细叶芦草","舒展阔叶","垂枝藤蔓"};
        static readonly string[] descriptions={"橡木靠背向两侧弯曲，顺着肩背的弧度包住织物坐垫。","三条向外张开的橡木腿托住圆形洞石桌面，石板下缘留出一道细窄阴影。","橡木坐面连接两端的陶盆。每一端都能单独种一株植物。","转动木质百叶，可以改变隔断上两个种植槽的采光。","亚麻灯罩把暖光投向地面，石质底座让细长的灯杆站稳。","花盆下窄上宽，圆润的盆沿围住种植土，容纳一株植物。","细长的叶片从根部成簇抽出，逐渐展开。偏好采光值 0.65 至 1.00。","宽叶从独立的叶柄上向外舒展，形成分层的叶丛。偏好采光值 0.35 至 0.80。","随着细茎延伸，心形叶片逐渐垂过盆沿。偏好采光值 0.15 至 0.55。"};
        static readonly string[] media={"橡木、亚麻织物","洞石、橡木","橡木、陶器","橡木百叶、陶器","亚麻、金属、石材","无釉陶土","直立、狭长的折叶","舒展、微弯的阔叶","细藤、垂挂的心形叶"};
        static readonly Vector2[] sizes={new Vector2(.82f,.78f),new Vector2(.98f,.98f),new Vector2(2.42f,.78f),new Vector2(2.00f,.79f),new Vector2(.66f,.66f),new Vector2(.81f,.81f)};
        static readonly float[] heights={.80f,.47f,.51f,1.865f,1.61f,.58f};
        static GameObject Model(string id)
        {
            var fbx=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Art/Models/"+id+".fbx");
            if(!fbx)return null;
            var model=(GameObject)UnityEngine.Object.Instantiate(fbx);model.name=id;
            foreach(var r in model.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterials=r.sharedMaterials.Select(m=>m && materials.TryGetValue(m.name.Split(new[]{" (","."},StringSplitOptions.None)[0],out var studio)?studio:materials["Oak"]).ToArray();
            }
            return model;
        }
        static GameObject ModelPrefab(string id){
            string path=Root+"Prefabs/"+id+".prefab";
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing)return existing;
            var art=Model(id);if(!art)return null;
            var o=new GameObject(id);art.transform.SetParent(o.transform,false);art.name="Authored mesh";
            var p=PrefabUtility.SaveAsPrefabAsset(o,path);UnityEngine.Object.DestroyImmediate(o);return p;
        }
        static void Catalog()
        {
            catalog=new List<ItemDefinition>();
            for(int i=0;i<9;i++)
            {
                bool plant=i>=6;string id=(plant?"P":"F")+(plant?i-5:i+1).ToString("00");
                var prefab=ModelPrefab(plant?id+"_0":id);if(!prefab)continue;
                string path=Root+"Data/"+id+".asset";var d=AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if(!d)
                {
                    d=ScriptableObject.CreateInstance<ItemDefinition>();d.id=id;
                    d.prefab=prefab;d.sockets=Array.Empty<Vector3>();d.footprint=plant?new Vector2(.64f,.64f):sizes[i];d.height=plant?.8f:heights[i];
                    SetCatalogText(d,i);
                    if(id=="F03")d.sockets=new[]{new Vector3(-.91f,.45f,0),new Vector3(.91f,.45f,0)};
                    if(id=="F04")d.sockets=new[]{new Vector3(-.60f,.33f,.085f),new Vector3(.60f,.33f,.085f)};
                    if(id=="F06")d.sockets=new[]{new Vector3(0,.52f,0)};
                    if(plant)
                    {
                        d.stages=Enumerable.Range(0,3).Select(s=>ModelPrefab(id+"_"+s)).ToArray();
                        d.preferredLight=new[]{new Vector2(.65f,1),new Vector2(.35f,.80f),new Vector2(.15f,.55f)}[i-6];
                    }
                    AssetDatabase.CreateAsset(d,path);
                }
                catalog.Add(d);
            }
            ModelPrefab(File.Exists(Root+"Art/Models/CourtOlive_02.fbx")?"CourtOlive_02":"CourtOlive");
        }
        [MenuItem("Atelier/Create missing scene and assets")]
        public static void Assemble()
        {
            if(File.Exists(Main))
            {
                EditorSceneManager.OpenScene(Main);
                catalog=AssetDatabase.FindAssets("t:ItemDefinition",new[]{Root+"Data"}).Select(g=>AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToList();
                return;
            }
            SetupPipeline();Surfaces();Catalog();AssetDatabase.SaveAssets();
            string path=catalog.Count==9?Main:Slice;
            if(!File.Exists(path))
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
                BuildArchitecture();
                EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),path);
            }
            else EditorSceneManager.OpenScene(path);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
            AssetDatabase.SaveAssets();
            Debug.Log("ATELIER_ASSEMBLED "+path+" catalog="+catalog.Count+" linear="+QualitySettings.activeColorSpace);
        }
        [MenuItem("Atelier/Build Windows")]
        public static void Build()
        {
            string scene=File.Exists(Main)?Main:Slice;
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{scene},locationPathName="Builds/Windows_zhCN/LivingAtelier.exe",target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.None});
            string message=$"{report.summary.result} | {report.summary.platform} | {report.summary.totalSize} bytes | {report.summary.totalErrors} errors | {report.summary.totalWarnings} warnings | {report.summary.totalTime}";
            File.WriteAllText("docs/evidence/build-report.txt",message+"\n"+scene);
            Debug.Log("ATELIER_BUILD "+message);
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception(message);
        }
    }
}
