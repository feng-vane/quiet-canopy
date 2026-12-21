using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        readonly string[] workIds={"X01","X02","X03","X04"};
        Vector3 fusionEntry,fusionLook;
        FusionGrowth Work(string id)=>a.nursery.works.Single(w=>w.GetComponent<Exhibit>().itemId==id);
        void WorkCamera(string id)
        {
            var w=Work(id);var transform=w.transform;
            Vector3 offset=id=="X01"?new Vector3(.25f,0,-2.83f):id=="X02"?new Vector3(-.79f,0,-2.42f):
                id=="X03"?new Vector3(.39f,0,-1.62f):new Vector3(.42f,0,-2.40f);
            float height=id=="X03"?.41f:id=="X02"?.82f:id=="X04"?.68f:1.025f;
            var target=transform.TransformPoint(new Vector3(id=="X04"?.14f:id=="X02"?-.12f:0,height,0));
            Stage(transform.TransformPoint(offset),target);
        }
        IEnumerator WorkAim(string id)
        {
            var w=Work(id);AtExhibit(w.GetComponent<Exhibit>());yield return Frames(5);
            yield return Aim(w.transform.TransformPoint(w.soilLocal)+Vector3.up*.012f);
            Check(a.LookAtExhibit()?.itemId==id,"正常准星命中该作品内置根区 "+id);
        }
        IEnumerator Plates(string phase)
        {
            // Match the illumination as well as the camera, irrespective of how many garden days were used.
            a.Commit(d=>{d.garden.lightOrigin=d.garden.days;d.environmentPresetId="Morning";});a.environment.Apply(a.State,true);
            Stage(fusionEntry,fusionLook);yield return Frames(6);yield return Shot("入口_"+phase,false);
            foreach(string id in workIds)
            {WorkCamera(id);yield return Frames(5);yield return Shot(id+"_"+phase,false);}
            WriteMetrics(phase);
        }
        void WriteMetrics(string phase)
        {
            var screen=Work("X01");var lamp=Work("X02");var table=Work("X03");var mirror=Work("X04");
            float cover=TrellisCover(screen.Foliage);
            var lv=lamp.Foliage.vertices;float ceiling=1.52f-lv.Max(p=>p.y);
            float mast=lv.Where(p=>p.y>.22f&&p.y<1.48f).Select(p=>new Vector2(Mathf.Abs(p.x)-.335f,p.z).magnitude-.022f).DefaultIfEmpty(.3f).Min();
            float mirrorMargin=mirror.Foliage.vertices.Min(p=>p.x)-.188f;
            var shadow=lamp.LightHead.GetComponent<FusionLampShadow>();
            var report=phase+"\t"+cover.ToString("F3")+"\t"+screen.Foliage.bounds.max.y.ToString("F3")+"\t"+
                ceiling.ToString("F3")+"\t"+mast.ToString("F3")+"\t"+shadow.ShadedTexels+"\t"+
                (table.Foliage.bounds.max.y-.457f).ToString("F3")+"\t"+mirrorMargin.ToString("F3")+"\n";
            File.AppendAllText(Path.Combine(output,"形态测量.tsv"),report);Debug.Log("FUSION_METRIC "+report);
            Check(lamp.LightHead.enabled&&lamp.LightHead.type==LightType.Spot&&ceiling>.095f&&mast>.005f,"银杏留出原灯罩与双侧灯架净距 "+phase);
            Check(mirrorMargin>.075f,"铁线蕨留在湿槽一侧，洗手盆始终敞开 "+phase);
            Check(HasCupSpace(table),"两个九厘米杯底均可平放，植物未进入杯位 "+phase);
            if(phase=="幼年")Check(cover<.08f&&screen.Foliage.bounds.max.y<.55f,"藤本幼年期屏风大面积留白");
            if(phase=="生长")
            {
                var layout=JsonUtility.FromJson<FusionLayout>(screen.pattern.text);foreach(var path in layout.routes)path.Measure();
                var tops=Enumerable.Range(0,layout.routes.Length).Select(screen.VisibleVineLength).ToArray();
                Check(tops.Take(3).Max()-tops.Take(3).Min()>.15f&&tops.Skip(3).Any(t=>t<.001f),"三个根点进度不同，实际抵达分叉之前侧梢仍未萌发");
                File.WriteAllText(Path.Combine(output,"攀藤分枝.txt"),"各条实际攀藤沿斜索抵达的长度（米） "+string.Join("、",tops.Select(h=>h.ToString("F3"))));
            }
            if(phase=="成熟")
            {
                Check(cover>.82f&&cover<.996f,"铁线莲成熟时贯通屏风顶边与两侧，覆盖整面并留透光孔隙");
                Check(new[]{4,5,6}.All(slot=>screen.Foliage.GetTriangles(slot).Length>120),"三株分别开出乳白、藕粉、淡紫花簇");
                Check(OnSupports(screen),"全宽真实支杆都有贴杆藤和横向支撑");
                Check(shadow.ShadedTexels>60&&shadow.ShadedTexels<96*96*.90f&&lamp.LightHead.cookie,"实际叶片投影形成柔影并保留照明通量");
            }
        }
        static float Edge(Vector2 a,Vector2 b,Vector2 p)=>(b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x);
        static float TrellisCover(Mesh mesh)
        {
            const int nx=100,ny=75;var covered=new bool[nx*ny];var v=mesh.vertices;
            Vector2 Grid(Vector3 p)=>new Vector2((p.x+1.18f)*nx/2.36f,(p.y-.30f)*ny/1.64f);
            for(int slot=1;slot<mesh.subMeshCount;slot++)
            {
                var ix=mesh.GetTriangles(slot);
                for(int k=0;k<ix.Length;k+=3)
                {
                    var a=Grid(v[ix[k]]);var b=Grid(v[ix[k+1]]);var c=Grid(v[ix[k+2]]);
                    var min=Vector2.Min(a,Vector2.Min(b,c));var max=Vector2.Max(a,Vector2.Max(b,c));
                    for(int y=Mathf.Max(0,Mathf.FloorToInt(min.y));y<=Mathf.Min(ny-1,Mathf.CeilToInt(max.y));y++)
                    for(int x=Mathf.Max(0,Mathf.FloorToInt(min.x));x<=Mathf.Min(nx-1,Mathf.CeilToInt(max.x));x++)
                    {
                        var p=new Vector2(x+.5f,y+.5f);float s=Edge(a,b,p),t=Edge(b,c,p),u=Edge(c,a,p);
                        if((s>=0&&t>=0&&u>=0)||(s<=0&&t<=0&&u<=0))covered[y*nx+x]=true;
                    }
                }
            }
            return covered.Count(on=>on)/(float)covered.Length;
        }
        static bool OnSupports(FusionGrowth work)
        {
            var v=work.Foliage.vertices;var stems=work.Foliage.GetTriangles(0).Distinct().Select(i=>v[i]).ToArray();
            var layout=JsonUtility.FromJson<FusionLayout>(work.pattern.text);
            var filters=work.GetComponentsInChildren<MeshFilter>();
            for(int n=0;n<layout.routes.Length;n++)
            {
                var line=filters.Single(f=>f.name=="Guide "+n.ToString("00"));
                var matrix=work.transform.worldToLocalMatrix*line.transform.localToWorldMatrix;
                var hardware=line.sharedMesh.vertices.Select(p=>matrix.MultiplyPoint3x4(p)).ToArray();
                foreach(var point in layout.routes[n].points)
                    if(!hardware.Any(p=>(p-point).sqrMagnitude<.014f*.014f)||!stems.Any(p=>(p-point).sqrMagnitude<.043f*.043f))return false;
            }
            return layout.routes.Count(q=>q.parent<0)==3&&layout.routes.Length>=12;
        }
        static bool HasCupSpace(FusionGrowth work)
        {
            var mesh=work.Foliage.vertices;
            foreach(float side in new[]{-1f,1f})
            {
                var center=new Vector3(.45f*side,.457f,.245f*side);
                var slab=work.GetComponentsInChildren<MeshFilter>().Single(f=>f.name==(side>0?"Calcium slab":"Oak slab"));
                var test=slab.gameObject.AddComponent<MeshCollider>();test.sharedMesh=slab.sharedMesh;Physics.SyncTransforms();
                bool clear=true;
                for(int i=0;i<16;i++)
                {
                    float angle=i*Mathf.PI/8;var p=center+new Vector3(Mathf.Cos(angle)*.046f,.10f,Mathf.Sin(angle)*.046f);
                    bool hit=test.Raycast(new Ray(work.transform.TransformPoint(p),Vector3.down),out var h,.2f);
                    clear&=hit&&Mathf.Abs(work.transform.InverseTransformPoint(h.point).y-center.y)<.001f&&h.normal.y>.98f;
                }
                test.enabled=false;Destroy(test);
                if(!clear||mesh.Any(p=>new Vector2(p.x-center.x,p.z-center.z).sqrMagnitude<.05f*.05f))return false;
            }
            return true;
        }
        IEnumerator FusionTour(bool preview)
        {
            fusionEntry=a.visitor.transform.position;fusionLook=a.eye.transform.position+a.eye.transform.forward*12;
            File.WriteAllText(Path.Combine(output,"形态测量.tsv"),"阶段\t屏风叶面覆盖率\t藤冠高度m\t灯罩净距m\t双侧架净距m\t柔影像素\t缝上高度m\t盆腔横向净距m\n");
            Check(a.nursery.works.Length==4&&workIds.All(id=>FindObjectsOfType<Exhibit>().Count(e=>e.isSample&&e.itemId==id)==1),"融合区恰有四个独立作品");
            Check(!FindObjectsOfType<Exhibit>().Any(e=>e.isSample&&HoloPanel.LegacyFusion.Contains(e.itemId))&&HoloPanel.LegacyFusion.All(id=>a.Catalog.ContainsKey(id)),"旧区实例移出，原共享目录仍能解析");
            yield return Plates("幼年");
            if(preview)
            {
                for(int i=1;i<=2;i++){float age=i*.5f;a.Commit(d=>{foreach(string id in workIds)d.garden.Study(id).age=age;});yield return Plates(i==1?"生长":"成熟");}
                yield break;
            }
            foreach(string id in workIds)
            {
                yield return WorkAim(id);yield return Press();yield return Release();
                Check(a.Panel.Page==PanelPage.Inspect&&a.State.garden.Find(id).studied,"单击家具打开作品档案并登记 "+id);
                if(id=="X01"){yield return Shot("作品档案",true);yield return Click("fusionArchive");yield return Click("archive:H01");
                    Check(a.State.selectedCatalogIds.Contains("H01"),"旧书架可进入素材库并继续提供训练用件");yield return ClosePages();}
                else yield return Right();
            }
            yield return ClickStation(a.nursery.can);
            foreach(string id in workIds)
            {
                yield return WorkAim(id);yield return Press(4.2f);yield return Release();
                Check(a.State.garden.Find(id).moisture==1,"原水壶向作品独立根区完成浇水 "+id);
            }
            yield return Right();
            foreach(bool mature in new[]{false,true})
            {
                yield return HoldClock();
                foreach(string id in workIds){yield return WorkAim(id);yield return SpinCurrent(id,mature?1:.51);}
                yield return Right();yield return Plates(mature?"成熟":"生长");
            }
            yield return CheckWashstand();
            yield return CheckLampSwitch();
            yield return HoldClock();yield return WorkAim("X04");yield return WheelNotches(-3);yield return new WaitForSecondsRealtime(2.15f);
            Check(a.State.garden.Find("X04").age<.80&&workIds.Take(3).All(id=>a.State.garden.Find(id).age==1),"原沙漏可回溯单件作品且不会带动另外三件");
            yield return Right();yield return Collect("X03");Check(a.State.selectedCatalogIds.Contains("X03"),"融合家具沿用长按收纳入口");
            var save=Path.Combine(output,"融合存档.json");SpatialStorage.Save(a.State,a.plan,a.Catalog,save);
            var read=SpatialStorage.Parse(File.ReadAllText(save),a.plan,a.Catalog);
            Check(read.garden.Find("X04").age==a.State.garden.Find("X04").age&&read.garden.Find("X01").age==1,"融合收藏、植物年龄和历史区间可读档");
            for(float z=-25.2f;z< -9.7f;z+=.20f)for(float x=-.5f;x<=.5f;x+=.5f)
            {
                var p=new Vector3(x,.035f,z);
                var hit=Physics.OverlapCapsule(p+Vector3.up*.29f,p+Vector3.up*1.48f,.245f,1|1<<8|1<<9,QueryTriggerInteraction.Ignore).FirstOrDefault(c=>c!=a.visitor);
                if(hit)throw new Exception("主通道受阻 "+p+" / "+hit.name);
            }
            Check(true,"成熟后入口至北侧中央步行带仍连通");
        }
        IEnumerator CheckWashstand()
        {
            var basin=Work("X04");yield return WorkAim("X04");yield return Press();yield return Release();yield return Click("fusionTap");
            Check(basin.TapRunning,"真实操作打开盥洗台龙头");yield return Right();WorkCamera("X04");yield return Frames(6);
            yield return Shot("盥洗台_出水",false);yield return WorkAim("X04");yield return Press();yield return Release();yield return Click("fusionTap");
            Check(!basin.TapRunning,"关闭龙头后停止出水");yield return Right();
        }
        IEnumerator CheckLampSwitch()
        {
            a.Commit(d=>{d.environmentPresetId="Dusk";d.garden.lightOrigin=d.garden.days;});a.environment.Apply(a.State,true);
            WorkCamera("X02");yield return Frames(8);yield return Shot("灯光_开启",false);
            var e=Work("X02");yield return WorkAim("X02");yield return Press();yield return Release();yield return Click("fusionLamp");
            Check(!e.LightHead.enabled,"实机点击作品开关关闭光源");yield return Right();WorkCamera("X02");yield return Frames(8);yield return Shot("灯光_关闭",false);
            yield return WorkAim("X02");yield return Press();yield return Release();yield return Click("fusionLamp");yield return Right();
            Check(e.LightHead.enabled,"再次使用原面板能打开植物灯");a.Commit(d=>{d.environmentPresetId="Morning";d.garden.lightOrigin=d.garden.days;});a.environment.Apply(a.State,true);
        }
    }
}
