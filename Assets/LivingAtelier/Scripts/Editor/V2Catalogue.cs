using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Atelier.Authoring
{
    public static partial class AtelierAuthoring
    {
        // id, visitor-facing title and study note. Geometry dimensions are measured from actual renderers.
        static readonly string[][] additions={
            new[]{"F07","双人织物沙发","宽坐垫和低扶手围成会客中心。把茶几放在前方并留出起身通道。","橡木、编织面料"},
            new[]{"F08","长圆角餐桌","外展桌腿让端头也能入座，长边适合多人围坐。","橡木、胡桃木"},
            new[]{"F09","窗边写字台","薄桌板、抽屉和双侧支架构成独立工作面。练习把侧光留在桌边。","橡木、金属"},
            new[]{"F10","曲背工作椅","紧凑座面和独立腰靠适合书桌。座椅面向桌面时，后方仍要能拉开。","木材、深色金属"},
            new[]{"F11","开放书架","窄侧板承托多层搁板。开口朝向使用者，收纳与通道保持分离。","橡木、胡桃木"},
            new[]{"F12","石面矮柜","石质台面与三扇收纳门形成低矮的水平线，适合靠墙收纳。","石材、胡桃木"},
            new[]{"F13","低台双人床","低木台、软包床垫和靠背形成休息区的主要尺度。","橡木、亚麻织物"},
            new[]{"H01","栖绿种植书架","书架横梁与两个内置种植杯共用承重框架。植物跟随架体移动。","金属框、橡木、陶器"},
            new[]{"H02","环庭植物灯","灯拱从花器底座上升，向下照亮同一结构的种植面。可单独切换灯光。","陶器、金属、织物灯罩"},
            new[]{"P04","裂叶龟背竹","心形叶片沿主脉分裂，宽阔轮廓适合作为窗边视觉重点。","裂叶、长叶柄"},
            new[]{"P05","琴叶榕","木质主干托起有琴形收腰的叶冠，形成上层绿量。","木质干、琴形叶"},
            new[]{"P06","虎尾兰","直立剑叶从基部抽出，纵向纹理适合狭长边界。","剑形叶、浅色纵纹"},
            new[]{"P07","白鹤芋","拱形阔叶之间伸出浅色佛焰苞，在绿叶间形成明度变化。","披针形叶、白色花苞"},
            new[]{"P08","橡皮树","椭圆厚叶沿枝干分层错生，嫩梢保留不同色调。","厚椭圆叶、木质干"},
            new[]{"P09","鹤望兰","直立长柄托住大叶片，成熟阶段加入暖橙花序。","宽叶、橙色花序"},
            new[]{"P10","散尾葵","细长羽状小叶成对分布在弯垂叶轴上，适合较高背景层。","细羽状叶"},
            new[]{"P11","波士顿蕨","多片低矮拱叶展开，较宽的小羽片形成柔软边缘。","拱垂蕨叶"},
            new[]{"P12","薰衣草","细茎顶端有轮生的紫色小花穗，可用作低位色彩点。","紫花穗、窄叶"},
            new[]{"P13","迷迭香","木质短枝密生针状小叶，适合桌边或小型花器。","针形叶、木质细枝"}};
        static List<ItemDefinition> V2Catalog()
        {
            // The world-space shelf cooks triangle pick surfaces from the actual models.
            // Keep those meshes readable in the Windows Player as well as in the Editor.
            foreach(string path in Directory.GetFiles(Root+"Art/Models","*.fbx"))
            {
                if(Path.GetFileName(path).StartsWith("Court",StringComparison.Ordinal))continue;
                var importer=(ModelImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));
                if(importer.isReadable)continue;
                importer.isReadable=true;
                importer.SaveAndReimport();
            }
            Surfaces();Surface("Petal","F3EDDB");Surface("Violet","997AA4");Surface("Ochre","C3874A");
            var defs=AssetDatabase.FindAssets("t:ItemDefinition",new[]{Root+"Data"})
                .Select(g=>AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToDictionary(d=>d.id);
            foreach(var row in additions)
            {
                var id=row[0];if(defs.ContainsKey(id))continue;
                bool plant=id[0]=='P';var d=ScriptableObject.CreateInstance<ItemDefinition>();
                d.id=id;d.title=row[1];d.description=row[2];d.materials=row[3];d.sockets=Array.Empty<Vector3>();
                d.prefab=ModelPrefab(plant?id+"_0":id);
                if(!d.prefab)throw new FileNotFoundException("Missing exported model "+id);
                if(plant)
                {
                    d.stages=Enumerable.Range(0,3).Select(s=>ModelPrefab(id+"_"+s)).ToArray();
                    int i=int.Parse(id.Substring(1))-4;
                    d.preferredLight=new[]{new Vector2(.35f,.85f),new Vector2(.55f,1),new Vector2(.25f,.85f),new Vector2(.25f,.65f),new Vector2(.45f,.85f),new Vector2(.65f,1),new Vector2(.35f,.85f),new Vector2(.25f,.65f),new Vector2(.65f,1),new Vector2(.55f,1)}[i];
                }
                var o=UnityEngine.Object.Instantiate(plant?d.stages[2]:d.prefab);var rs=o.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;
                foreach(var r in rs)b.Encapsulate(r.bounds);UnityEngine.Object.DestroyImmediate(o);
                d.footprint=new Vector2(Mathf.Max(plant?.52f:.15f,2*Mathf.Max(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x))),Mathf.Max(plant?.52f:.15f,2*Mathf.Max(Mathf.Abs(b.min.z),Mathf.Abs(b.max.z))));
                d.height=b.max.y;d.dimensions=$"宽 {d.footprint.x:0.00} × 深 {d.footprint.y:0.00} × 高 {d.height:0.00} 米";
                if(id=="H01")d.sockets=new[]{new Vector3(-.43f,1.40f,0),new Vector3(.43f,1.40f,0)};
                if(id=="H02")d.sockets=new[]{new Vector3(0,.48f,0)};
                AssetDatabase.CreateAsset(d,Root+"Data/"+id+".asset");defs.Add(id,d);
            }
            foreach(var d in defs.Values)
            {
                d.wing=d.IsPlant?CatalogueWing.Botanical:(d.id=="F03"||d.id=="F04"||d.id.StartsWith("H"))?CatalogueWing.Hybrid:CatalogueWing.Furniture;
                d.placementRule=d.IsPlant?"独立花器或空种植槽；训练时须匹配指定虚影。":"底面落地，保持通道净空；训练时匹配型号和朝向。";
                d.sourceRecord="AI 辅助程序建模 · SourceArt/"+(d.IsPlant?d.id+"_0":d.id)+".blend";
                EditorUtility.SetDirty(d);
            }
            AssetDatabase.SaveAssets();return defs.Values.OrderBy(d=>d.id).ToList();
        }
    }
}
