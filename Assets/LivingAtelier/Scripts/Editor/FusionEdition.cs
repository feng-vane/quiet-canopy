using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Atelier.V2;
using Object=UnityEngine.Object;

namespace Atelier.Authoring
{
    public static partial class AtelierAuthoring
    {
        const string FusionFolder=Root+"Fusion/";
        static readonly string[] fusionIds={"X01","X02","X03","X04"};
        static readonly string[] bodies={"FusionTrellis","FusionLamp","FusionSeam","FusionWashstand"};
        static readonly string[] fusionTitles={"铁线莲花屏","环庭银杏灯","裂隙茶几","湿岸盥洗台"};
        static readonly string[] cues={"三色花藤","银杏秋色","沿缝铺展","湿边分蘖"};
        static readonly string[] notes={
            "底座是一整条种植床。三株铁线莲从不同根点攀附斜索，乳白、藕粉、淡紫的花沿各自枝条成簇开放。",
            "沿用环庭灯的双侧灯架和原灯罩。矮石盆收住银杏根区，小树在灯下舒枝，灯还能照亮附近的使用面。",
            "石与木两块桌面围出曲折接缝。根床藏在桥脚之间，小蕨沿湿缝铺展，两侧平面留给杯具。",
            "庭院入口可在此洗手。石台右侧是独立湿润根槽，铁线蕨在槽边展开，左侧盆腔、龙头与排水口留给洗手。"};
        static readonly string[] changes={
            "槽边三株嫩藤 → 先抽梢，抵达分叉后再侧生复叶 → 三色花簇交织至顶边与两端，留下零星天光。",
            "浅盆中萌芽 → 木质枝杈逐层伸长、扇叶舒展 → 秋色由青绿转为金黄，树冠留在灯罩下方。",
            "裂隙中出现少量湿绿 → 根茎沿缝推进，蕨尖逐个舒展 → 细小苔丘连成曲线。",
            "侧槽内露出小芽 → 深色细轴分枝、小羽片逐个出现 → 湿边形成披垂蕨丛，洗手盆保持敞开。"};
        static readonly Vector3[] roots={new Vector3(-.18f,.288f,0),new Vector3(-.025f,.184f,.01f),
            new Vector3(-.53f,.425f,.076f),new Vector3(.466f,.800f,-.021f)};
        static readonly Vector2[] sites={new Vector2(-2.24f,-15.52f),new Vector2(2.01f,-20.53f),
            new Vector2(-1.96f,-20.53f),new Vector2(1.70f,-15.52f)};
        static readonly float[] yaw={5,-10,5,-10};
        static ItemDefinition FusionItem(int i,Material water)
        {
            string id=fusionIds[i],model=bodies[i];
            var importer=(ModelImporter)AssetImporter.GetAtPath(Root+"Art/Models/"+model+".fbx");
            if(!importer)throw new FileNotFoundException(model+".fbx");
            if(!importer.isReadable){importer.isReadable=true;importer.SaveAndReimport();}
            var item=AssetDatabase.LoadAssetAtPath<ItemDefinition>(FusionFolder+id+".asset");
            var root=new GameObject(model);var art=Model(model);art.transform.SetParent(root.transform,false);art.name="家具本体";
            if(i==2)art.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Calcium slab").sharedMaterial=
                FusionSurface("Honed limestone","A3A89C",false);
            if(i==2)
            {
                var cupImporter=(ModelImporter)AssetImporter.GetAtPath(Root+"Art/Models/FusionTeaService.fbx");
                if(!cupImporter.isReadable){cupImporter.isReadable=true;cupImporter.SaveAndReimport();}
                var cup=Model("FusionTeaService");cup.name="茶席展示 · 杯与碟";cup.transform.SetParent(root.transform,false);
                cup.transform.localPosition=new Vector3(-.53f,.457f,-.235f);
            }
            var growth=root.AddComponent<FusionGrowth>();growth.form=(FusionForm)(i+1);growth.soilLocal=roots[i];
            growth.pattern=AssetDatabase.LoadAssetAtPath<TextAsset>(FusionFolder+"FormLayout.json");
            growth.foliageMaterials=new[]{FusionSurface("Olive petiole","68744B",true),FusionSurface("Mature blade","426146",true),
                FusionSurface("Canopy blade","587852",true),FusionSurface("Young fold","869658",true),FusionSurface("Flower ivory","F4EED7",true)};
            if(i==0)growth.foliageMaterials=growth.foliageMaterials.Concat(new[]{FusionSurface("Petal rose","CA89A2",true),
                FusionSurface("Petal lavender","9987C8",true),FusionSurface("Pollen","D7BB6D",true)}).ToArray();
            if(i==1)growth.foliageMaterials[0]=FusionSurface("Ginkgo wood","736044",true);
            growth.waterMaterial=water;
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,FusionFolder+model+".prefab");
            Object.DestroyImmediate(root);
            if(!item)item=ScriptableObject.CreateInstance<ItemDefinition>();item.id=id;item.title=fusionTitles[i];item.fusion=(FusionForm)(i+1);
            item.prefab=prefab;item.wing=CatalogueWing.Hybrid;item.description=notes[i];
            item.materials=new[]{"胡桃木、深色细杆、黄铜横丝","浅石盆、金属双侧架、原环庭灯罩","石材、橡木、内衬根床","石质盆台、胡桃木、黄铜龙头"}[i];
            item.footprint=new[]{new Vector2(2.60f,.36f),new Vector2(.91f,.58f),new Vector2(1.80f,.85f),new Vector2(1.48f,.76f)}[i];
            item.height=new[]{2.03f,1.665f,.59f,1.24f}[i];item.dimensions=$"成熟预留　{item.footprint.x:0.00} × {item.footprint.y:0.00} 米";
            item.sockets=Array.Empty<Vector3>();item.placementRule="落地陈列，给成熟枝叶和主通道留出净空。";
            item.sourceRecord="本工程定制 · SourceArt/Fusion/"+model+".blend";
            item.botany=new BotanyProfile{days=1,potScale=i==0?.82f:i==2?.38f:.53f,form=cues[i],change=changes[i]};
            if(!AssetDatabase.Contains(item))AssetDatabase.CreateAsset(item,FusionFolder+id+".asset");
            else EditorUtility.SetDirty(item);return item;
        }
        static Material FusionSurface(string name,string hex,bool leaf)
        {
            string path=FusionFolder+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
            ColorUtility.TryParseHtmlString("#"+hex,out var color);mat.SetColor("_BaseColor",color);
            mat.SetFloat("_Smoothness",leaf?.32f:.21f);mat.SetFloat("_Cull",leaf?0:2);
            if(leaf){mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",color.linear*.065f);}
            EditorUtility.SetDirty(mat);return mat;
        }
        static void FusionInstallation(SpatialAtelier app)
        {
            Surfaces();
            var water=AssetDatabase.LoadAssetAtPath<Material>(Root+"Art/Materials/V3 Water.mat");
            var items=Enumerable.Range(0,4).Select(i=>FusionItem(i,water)).ToArray();
            app.catalogItems=app.catalogItems.Where(d=>d.fusion==FusionForm.None).Concat(items).ToArray();
            var group=GameObject.Find("融合展示 · 共生四作");
            bool revised=group&&!group.GetComponentsInChildren<MeshRenderer>().Any(r=>r.name=="Carved wash basin");
            if(revised){Object.DestroyImmediate(group);group=null;}
            if(!group)
            {
                var obsolete=building.GetComponentsInChildren<Exhibit>(true).Where(e=>e.isSample&&
                    new[]{"F03","F04","H01","H02"}.Contains(e.itemId)).ToArray();
                if(!revised&&obsolete.Length!=4)throw new InvalidDataException("旧融合区展品与预期不符");
                foreach(var e in obsolete)
                {
                    foreach(string prefix in new[]{"展台 ","标牌 ","展签 "})
                    {var old=GameObject.Find(prefix+e.itemId);if(old)Object.DestroyImmediate(old);}
                    Object.DestroyImmediate(e.gameObject);
                }
                group=new GameObject("融合展示 · 共生四作");group.transform.SetParent(building,false);
                for(int i=0;i<items.Length;i++)
                {
                    var d=items[i];var at=new Vector3(sites[i].x,.0f,sites[i].y);
                    var stand=new GameObject("展位 "+d.title);stand.transform.SetParent(group.transform,false);
                    stand.transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw[i],0));
                    float w=new[]{2.67f,1.58f,2.04f,1.54f}[i],depth=new[]{.60f,.85f,1.03f,.76f}[i];
                    var plinth=Box("融合低台 "+d.id,new Vector3(0,.046f,0),new Vector3(w,.092f,depth),"Stone");
                    plinth.transform.SetParent(stand.transform,false);
                    var obj=(GameObject)PrefabUtility.InstantiatePrefab(d.prefab);obj.transform.SetParent(stand.transform,false);
                    obj.name=d.title;obj.transform.localPosition=Vector3.up*.093f;obj.layer=9;
                    var e=obj.AddComponent<Exhibit>();e.itemId=d.id;e.isSample=true;
                    var hit=obj.AddComponent<BoxCollider>();
                    // Determine bounds in stand coordinates, rather than reversing the axis-aligned world envelope.
                    Quaternion facing=stand.transform.rotation;stand.transform.rotation=Quaternion.identity;
                    var b=SpatialVisual.BoundsOf(obj);hit.center=obj.transform.InverseTransformPoint(b.center);hit.size=b.size+Vector3.one*.012f;
                    stand.transform.rotation=facing;
                    var plaque=Box("融合展签 "+d.id,new Vector3(0,.089f,-depth*.5f-.012f),new Vector3(Mathf.Min(w,1.35f),.145f,.018f),"Metal",false);
                    plaque.transform.SetParent(stand.transform,false);
                    Caption("融合铭牌 "+d.id,d.title+"   /   "+cues[i],plaque.transform.position-plaque.transform.forward*.012f,yaw[i],.73f,new Color(.96f,.96f,.88f));
                    GameObject.Find("融合铭牌 "+d.id).transform.SetParent(stand.transform,true);
                }
                // The original entrance camera remains fixed. Move the two freestanding labels to the
                // edge of this exhibit so their boards neither mask the works nor stand in the aisle.
                if(!revised){MoveGroup("入馆指南",new Vector3(1.86f,0,.13f));MoveGroup("融合展区",new Vector3(-2.69f,0,.07f));}
            }
            app.nursery.works=group.GetComponentsInChildren<FusionGrowth>();
            if(app.nursery.works.Length!=4)throw new InvalidDataException("融合区作品数必须为四");
            foreach(var work in app.nursery.works)
            {
                int i=(int)work.form-1;
                work.transform.parent.SetPositionAndRotation(new Vector3(sites[i].x,0,sites[i].y),Quaternion.Euler(0,yaw[i],0));
                work.name=items[i].title;work.transform.parent.name="展位 "+items[i].title;
                var text=GameObject.Find("融合铭牌 "+items[i].id).GetComponentInChildren<TextMeshPro>();
                text.text=items[i].title+"   /   "+cues[i];
            }
            var table=app.nursery.works.Single(g=>g.form==FusionForm.Seam);
            foreach(Transform t in table.transform.Cast<Transform>().Where(t=>t.name=="茶席展示 · 杯与碟"&&!PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject)).ToArray())
                Object.DestroyImmediate(t.gameObject);
            var screen=app.nursery.works.Single(g=>g.form==FusionForm.Trellis);
            var pick=screen.GetComponent<BoxCollider>();var size=pick.size;size.z=.35f;pick.size=size;
            var screenStand=screen.transform.parent;var low=screenStand.Find("融合低台 X01");var scale=low.localScale;scale.z=.60f;low.localScale=scale;
            var label=screenStand.Find("融合展签 X01");var lp=label.localPosition;float shift=-.312f-lp.z;lp.z+=shift;label.localPosition=lp;
            screenStand.Find("融合铭牌 X01").localPosition+=Vector3.forward*shift;
        }
        static void MoveGroup(string key,Vector3 by)
        {
            foreach(var name in new[]{key,key+" / stand",key+" / text"})
            {var part=GameObject.Find(name);if(part)part.transform.position+=by;}
        }
        [MenuItem("Atelier/V3/Build fusion exhibition")]
        public static void BuildFusionExhibition()
        {
            PrepareV3();
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{V3Scene},target=BuildTarget.StandaloneWindows64,
                locationPathName="Builds/Windows_Fusion/LivingAtelier.exe"});
            Directory.CreateDirectory("Captures/Fusion");
            File.WriteAllText("Captures/Fusion/build.txt",$"{report.summary.result} | {report.summary.totalErrors} errors | {report.summary.totalWarnings} warnings | {report.summary.totalSize} bytes");
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("融合展区构建失败");
        }
    }
}
