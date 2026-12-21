using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        static bool ContainsHan(string value)=>!string.IsNullOrEmpty(value)&&value.Any(c=>c>='\u4e00'&&c<='\u9fff');

        void CheckEnglishText(string context)
        {
            var labels=FindObjectsOfType<TMP_Text>().Where(t=>t.enabled&&t.gameObject.activeInHierarchy&&!string.IsNullOrWhiteSpace(t.text)).ToArray();
            var remaining=labels.Where(t=>ContainsHan(t.text)).Select(t=>t.name+" = "+t.text).ToArray();
            Check(labels.Length>0&&remaining.Length==0,"English display / "+context+" / "+string.Join(" | ",remaining.Take(12)));
            foreach(var t in labels)
            {
                t.ForceMeshUpdate();
                if(t.isTextOverflowing||t.isTextTruncated)
                    throw new System.Exception("Text exceeds its bounds / "+context+" / "+t.name+" / "+t.text);
            }
        }

        void CheckProfileLayout(string id)
        {
            Canvas.ForceUpdateCanvases();
            var texts=a.Panel.Anchor.GetComponentsInChildren<TMP_Text>().Where(t=>!string.IsNullOrWhiteSpace(t.text)).ToArray();
            var rectangles=new System.Collections.Generic.List<(string name,Rect rect)>();
            foreach(var label in texts)
            {
                label.ForceMeshUpdate();
                Check(label.font.name=="SourceSans3"||label.font.name=="SourceSans3-Semibold"&&label.fontSize>=29,"Collection type / "+id+" / "+label.text);
                var b=label.textBounds;
                var r=label.rectTransform.rect;
                Check(b.min.x>=r.xMin-2&&b.max.x<=r.xMax+2&&b.min.y>=r.yMin-2&&b.max.y<=r.yMax+2,
                    "Profile text fits / "+id+" / "+label.text);
                var page=label.canvas.transform;
                var p=page.InverseTransformPoint(label.transform.TransformPoint(b.min));
                var q=page.InverseTransformPoint(label.transform.TransformPoint(b.max));
                var box=Rect.MinMaxRect(p.x+1,p.y+1,q.x-1,q.y-1);
                foreach(var previous in rectangles)
                    if(box.Overlaps(previous.rect))
                        throw new System.Exception("Overlapping text / "+id+" / "+label.name+" / "+previous.name);
                rectangles.Add((label.name,box));
            }
            Check(rectangles.Count>0,"All text blocks are separate / "+id);
            string body=string.Join(" ",texts.Select(t=>t.text));
            if(a.Catalog[id].IsPlant)
                Check(body.Contains("Propagation")&&body.Contains("Growth and flowering")&&!body.Contains("Day "),"Botanical field notes / "+id);
            else if(ExhibitNotes.Objects.TryGetValue(id,out var note))
                Check(string.IsNullOrEmpty(note.comparison)?body.Contains("Design concept"):body.Contains("US retail comparison")&&body.Contains(note.comparison),"Curatorial label / "+id);
        }

        IEnumerator EnglishInterfaceRoute()
        {
            Check(a.Catalog.Values.All(d=>!ContainsHan(d.title+d.description+d.dimensions+d.materials+d.placementRule)),"English catalogue fields for every exhibit");
            CheckEnglishText("arrival");
            foreach(string key in new[]{"guide","progress","environment","pause","summary"})
            {
                yield return ClosePages();yield return Escape();
                if(key=="guide")yield return Shot("English/01_Main_Menu");
                yield return Click(key);yield return Aim(a.Panel.Anchor.position);yield return Shot("English/Page_"+key);
            }
            yield return ClosePages();
            foreach(string id in new[]{"F01","F07","F02","P02","X03"})
            {
                AtExhibit(Sample(id));yield return Frames(5);yield return Press();yield return Release();
                Check(a.Panel.Page==PanelPage.Inspect,"Profile opened with pointer input / "+id);
                yield return Shot("English/Profile_"+id);yield return ClosePages();
            }
            foreach(var specimen in FindObjectsOfType<Exhibit>().Where(e=>e.isSample).GroupBy(e=>e.itemId).Select(g=>g.First()))
            {
                a.Inspect(specimen);yield return Frames(2);CheckEnglishText("Profile "+specimen.itemId);CheckProfileLayout(specimen.itemId);
                a.ClosePanel();
            }
            yield return Collect("F01");yield return Middle();
            foreach(string key in new[]{"cat0","cat1","cat2"})
            {yield return Click(key);yield return Aim(a.Panel.Anchor.position);yield return Shot("English/Library_"+key);}
            yield return ClosePages();yield return GalleryPlate("English/West_Gallery",true);
        }

        void VerifyGardenSightlines(Transform architecture)
        {
            var terrain=architecture.Find("Alpine meadow and gravel margin");
            var water=architecture.Find("Perimeter reflecting water");
            Check(water&&!architecture.Find("Continuous garden walk")&&!architecture.Find("Garden walk stone base"),"贴馆石板与垫层已被独立环池取代");
            var coping=architecture.Find("South sill coping");
            var rim=architecture.Find("Perimeter pool basalt coping");
            Check(coping.GetComponent<Renderer>().bounds.max.y<.82f &&
                !GameObject.Find("Garden terrace beyond glazing").GetComponent<Renderer>().enabled,
                "南窗台低于视线，花园铺地取代旧矩形露台");
            var plants=architecture.Find("Wall foot shade planting");
            var basin=architecture.Find("West reflecting water");
            var sculpture=architecture.Find("South bronze aperture");
            Check(plants&&plants.childCount>150&&architecture.Find("Continuous garden wall border")&&
                !architecture.Find("Curved park planting beds"),"窗前草坪连续，灌木与地被仅在墙脚");
            Check(basin.GetComponent<Atelier.CourtWaterReflection>() && sculpture.GetComponent<MeshFilter>().sharedMesh.bounds.size.y>2,
                "西窗倒影水庭与南窗铸铜雕塑在正式场景中");
            var probe=new GameObject("外廊与地形复核");
            try
            {
                MeshCollider Surface(Transform t)
                {
                    var c=probe.AddComponent<MeshCollider>();c.sharedMesh=t.GetComponent<MeshFilter>().sharedMesh;return c;
                }
                var ground=Surface(terrain);var pool=Surface(water);var poolBed=Surface(architecture.Find("Perimeter pool tank"));var stoneEdge=Surface(rim);var wall=Surface(architecture.Find("South continuous spandrel"));
                var cap=Surface(coping);
                Physics.SyncTransforms();
                var boundary=Surface(architecture.Find("Estate enclosing rubble walls"));
                Physics.SyncTransforms();
                int sightlines=0;
                foreach(var from in new[]{new Vector3(0,1.685f,-26.38f),new Vector3(-12.5f,1.685f,-27.1f),new Vector3(12.5f,1.685f,-27.1f),
                    new Vector3(-8.7f,1.685f,6.5f),new Vector3(8.7f,1.685f,6.5f),new Vector3(24.58f,1.685f,-23.65f),
                    new Vector3(24.58f,1.685f,-10.35f),new Vector3(-12.5f,1.685f,-7.5f)})
                for(int bearing=0;bearing<360;bearing+=3)
                foreach(float pitch in new[]{-1f,0f,1f}) {
                    var ray=new Ray(from,Quaternion.Euler(pitch,bearing,0)*Vector3.forward);
                    if(!boundary.Raycast(ray,out var hit,100))throw new System.Exception("围墙平视漏景 / "+from+" / "+bearing+" / "+pitch);
                    sightlines++;
                }
                Check(sightlines==2880,"八个室内视点全周平视被实际围墙截断 / "+sightlines);
                int open=0;
                foreach(float x in new[]{-12.2f,-8f,-4f,4f,8f,12.2f})
                foreach(float yaw in new[]{-24f,0f,24f})
                foreach(float pitch in new[]{11f,25f,43f})
                {
                    var ray=new Ray(new Vector3(x,1.685f,-27.12f),Quaternion.Euler(pitch,180f+yaw,0)*Vector3.forward);
                    bool hasGround=ground.Raycast(ray,out var hit,24);
                    bool onWater=pool.Raycast(ray,out var waterHit,24);
                    bool onRim=stoneEdge.Raycast(ray,out var rimHit,24);
                    float surface=Mathf.Min(hasGround?hit.distance:25,Mathf.Min(onWater?waterHit.distance:25,onRim?rimHit.distance:25));
                    Check(surface<24&&!wall.Raycast(ray,out _,surface)&&!cap.Raycast(ray,out _,surface),
                        "南窗可直接看到环池或花园 / "+x+" / "+yaw+" / "+pitch);
                    open++;
                }
                var bridge=Surface(architecture.Find("Garden threshold bridge"));
                Physics.SyncTransforms();
                var runs=basin.GetComponent<CourtWaterReflection>().perimeterBays;
                Check(runs.Length==12,"环池依三翼建筑的十二段外墙合拢");
                foreach(var run in runs){
                    var ray=new Ray(run.center+Vector3.up,Vector3.down);
                    bool wet=pool.Raycast(ray,out var wh,2),bottom=poolBed.Raycast(ray,out var bh,2);
                    Check(wet&&bottom&&Mathf.Abs(wh.point.y-CourtWaterReflection.SurfaceHeight)<.003f&&
                        wh.point.y-bh.point.y>.35f&&!ground.Raycast(ray,out _,2),"环池水面、池底与地形切口 / "+run.center);
                }
                var southRay=new Ray(new Vector3(0,1,-29),Vector3.down);
                Check(bridge.Raycast(southRay,out var deck,2)&&pool.Raycast(southRay,out var below,2)&&deck.point.y-below.point.y>.14f,
                    "南门桥下水面连续，桥面与水面分离");
                Check(!pool.Raycast(new Ray(new Vector3(4,1,-31.2f),Vector3.down),out _,2),"池沿之外保留南窗草坪");
                Check(open==54 && terrain.GetComponent<Renderer>().sharedMaterial.shader.isSupported,"正式渲染近景及草坡可见");
            }
            finally{Destroy(probe);}
        }

        IEnumerator ArchitectureExperienceRoute()
        {
            var architecture=GameObject.Find("Quiet Canopy • architectural refinement");
            Check(architecture&&architecture.GetComponentsInChildren<Renderer>().Length>=30,"新建筑包含可见曲面、地材分区及顶棚");
            var portal=architecture.transform.Find("South oak portal");
            Check(portal && portal.GetComponentsInChildren<Light>().Length==1 &&
                portal.Find("Garden entrance oak panels").GetComponent<Renderer>().sharedMaterial.renderQueue<2501,
                "南门为不透明橡木，门楣中央一盏灯");
            Check(architecture.transform.Find("Estate enclosing rubble walls") && architecture.transform.Find("Estate winding gravel circuit") &&
                architecture.transform.Find("Estate specimen trees").childCount==9,"闭合石围墙、环形碎石路与九株庭荫树");
            Check(architecture.GetComponentsInChildren<Collider>(true).Length==0,"院景只供室内观赏");
            var sill=GameObject.Find("馆南 / 石窗台");
            Check(sill&&!sill.GetComponent<Renderer>().enabled&&sill.GetComponent<Collider>().enabled&&
                GameObject.Find("馆南 / 玻璃").GetComponent<Collider>().enabled,"原场景整跨南窗台与玻璃的行走边界已恢复");
            var joinery=architecture.GetComponent<PavilionDaylight>();
            Check(joinery.southLeaf && joinery.northLeaf && joinery.workshopDoor.activeSelf &&
                !joinery.workshopDoor.GetComponent<Renderer>().enabled && joinery.workshopDoor.GetComponent<Collider>().enabled &&
                joinery.southLeaf.GetComponentsInChildren<Renderer>().All(leaf=>leaf.sharedMaterial.renderQueue<2501),"障子双扇关闭时遮住入口并保留碰撞");
            var mullions=architecture.transform.Find("Gallery lantern mullions").GetComponent<MeshFilter>().sharedMesh;
            Check(!mullions.vertices.Any(p=>p.x>12.8f && p.x<13.7f && p.y<2.32f && Mathf.Abs(p.z+16.4f)<1.39f),
                "门洞上方由横梁跨越，展厅立柱均在净宽之外");
            var lawn=architecture.GetComponentInChildren<CourtTurf>();
            Check(lawn && lawn.plantings.Length>15000 && lawn.blades.bounds.size.y>.052f && lawn.blades.bounds.size.y<.096f &&
                lawn.material.enableInstancing && lawn.material.shader.isSupported,"短草坪使用真实草叶与分区实例");
            foreach(float x in new[]{0f,-1.30f,1.30f,-12.55f,12.55f})
            {
                Stage(new Vector3(x,0,-26.48f),new Vector3(x,1.65f,-31));
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.W));
                yield return new WaitForSecondsRealtime(.8f);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());
                yield return Frames(3);
                Check(a.visitor.transform.position.z>-27.46f&&a.visitor.transform.position.z<-26.66f,"在南墙前停止 / x="+x);
            }
            Stage(new Vector3(.18f,0,-23.58f),new Vector3(0,1.82f,-39f));yield return GalleryPlate("Architecture/South_wall");
            Stage(a.plan.arrival,new Vector3(0,1.54f,-30.4f));yield return GalleryPlate("Architecture/South_spawn");
            Stage(new Vector3(-5.2f,0,-27.16f),new Vector3(-5.6f,.33f,-31.05f));yield return GalleryPlate("Architecture/South_sill_down");
            Stage(new Vector3(-12.53f,0,-27.16f),new Vector3(-13.7f,.71f,-28.3f));yield return GalleryPlate("Architecture/South_west_corner");
            Stage(new Vector3(12.5f,0,-27.16f),new Vector3(13.8f,.60f,-28.2f));yield return GalleryPlate("Architecture/South_east_corner");
            VerifyGardenSightlines(architecture.transform);
            foreach(string lantern in new[]{"Gallery lantern","Study lantern","Workshop lantern"})
            {
                var pane=architecture.transform.Find(lantern+" glazing");
                Check(pane&&pane.GetComponent<MeshFilter>().sharedMesh.triangles.Length>=60&&pane.GetComponent<Renderer>().sharedMaterial.shader.name=="Atelier/Laminated roof glass","分片玻璃及材质 / "+lantern);
            }
            Check(!architecture.transform.Find("West south curved bay")&&!architecture.transform.Find("Workshop leaf shell")&&
                architecture.transform.Find("Continuous stone foundation")&&architecture.transform.Find("Landscape window frames"),"移除挡景墙和重复顶棚，窗线下有连续基座");
            var ground=architecture.transform.Find("Alpine meadow and gravel margin").GetComponent<MeshFilter>().sharedMesh;
            var innerGround=ground.vertices.Where(p=>a.plan.gallery.Contains(SpatialPlan.XZ(p))||a.plan.freeFloor.Contains(SpatialPlan.XZ(p))||
                a.plan.rooms.Any(r=>r.floor.Contains(SpatialPlan.XZ(p)))).ToArray();
            Check(innerGround.Length>900&&innerGround.Max(p=>p.y)<-.15f,"室外地形在三块建筑楼板下方，室内石面连续");
            var footing=architecture.transform.Find("Continuous stone foundation").GetComponent<MeshFilter>().sharedMesh.bounds;
            Check(footing.min.y< -1&&footing.max.y>=-.01f&&foundationPostsSeated(),"窗柱从楼板边缘落到连续石基");
            bool foundationPostsSeated()=>new[]{"Gallery lantern mullions","Workshop lantern mullions","Study lantern mullions"}
                .All(n=>architecture.transform.Find(n).GetComponent<MeshFilter>().sharedMesh.bounds.min.y<footing.max.y);
            Check(!architecture.transform.Find("Woodland trees and flowering banks")&&!architecture.transform.Find("Woodland spring pool")&&
                a.environment.sky.GetTexture("_Tex") is Cubemap && a.environment.sky.GetTexture("_Vista").name=="Spring lake vista" && a.environment.sky.shader.isSupported,
                "山林环境与第一版富士山远景进入运行版");
            Stage(new Vector3(-3.1f,0,-25.2f),new Vector3(2.3f,2.32f,-12.6f));yield return GalleryPlate("Architecture/Gallery_diagonal");
            Stage(new Vector3(2.74f,0,-21.88f),new Vector3(4.1f,.34f,-18.74f));yield return GalleryPlate("Architecture/Material_transition");
            Stage(new Vector3(-10.66f,0,-20.65f),new Vector3(-20.66f,1.49f,-21.65f));
            yield return GalleryPlate("Architecture/Park_window_A");
            string finish=a.State.wallFinishId;
            var heads=new[]{"Gallery arched portal wall","Residential entrance gable","Residential partition heads","Residential rear gable"}
                .Select(n=>architecture.transform.Find(n).GetComponent<MeshRenderer>()).ToArray();
            foreach(var material in new[]{"Warm Plaster","Soft Stone"})
            {
                a.Commit(d=>d.wallFinishId=material);
                var chosen=material=="Warm Plaster"?a.environment.warmPlaster:a.environment.softStone;
                Check(!chosen.GetTexture("_BumpMap") && chosen.GetTexture("_BaseMap").name==(material=="Warm Plaster"?"Limewash":"Travertine"),"初版内墙的颜色纹理与平整表面 / "+material);
                Check(heads.All(r=>r.enabled&&r.sharedMaterial==chosen&&r.GetComponent<MeshFilter>().sharedMesh.bounds.size.y>1),"弧顶封墙随下方墙体切换饰面 / "+material);
            }
            a.Commit(d=>d.wallFinishId=finish);
            var track=architecture.GetComponentsInChildren<Light>().Where(l=>l.name.StartsWith("展厅射灯")).ToArray();
            var rooms=architecture.GetComponentsInChildren<Light>().Where(l=>l.name.StartsWith("住宅射灯")).ToArray();
            Check(track.Length==12&&rooms.Length==7&&track.Concat(rooms).All(l=>l.isActiveAndEnabled&&l.type==LightType.Spot&&!l.bakingOutput.isBaked),"十九个灯头各有实时光源");
            a.Commit(d=>d.environmentPresetId="Morning");yield return new WaitForSecondsRealtime(1.8f);
            Check(a.environment.sun.intensity>1.35f&&a.environment.sun.intensity<1.65f,"白天太阳光降至约七成，仍保留日照方向");
            yield return VerifyLuminaire("家具展区",new Vector3(4.65f,0,-16.9f),Sample("F07").GetComponent<Collider>().bounds.center,track.Where(l=>l.name.EndsWith("F07")).ToArray());
            yield return VerifyLuminaire("会客厅",new Vector3(-3.72f,0,-3.13f),a.plan.Slot("L-sofa").position+Vector3.up*.61f,rooms.Where(l=>l.name=="住宅射灯 会客厅沙发").ToArray());
            yield return VerifyLuminaire("书房",new Vector3(-4.38f,0,3.50f),a.plan.Slot("S-desk").position+Vector3.up*.74f,rooms.Where(l=>l.name=="住宅射灯 书房桌面").ToArray());
            Stage(new Vector3(-10.82f,0,-16.38f),new Vector3(-31f,3.18f,-15.9f));yield return GalleryPlate("Architecture/West_woodland");
            Stage(new Vector3(1.40f,0,-25.9f),new Vector3(-2,2.65f,-43));yield return GalleryPlate("Architecture/South_valley");
            Stage(new Vector3(-8.28f,0,-1.65f),new Vector3(-12.08f,.82f,-7.78f));yield return GalleryPlate("Architecture/Glazing_foundation");
            Stage(new Vector3(-12.40f,0,-10.2f),new Vector3(-19.9f,-.64f,-6.4f));yield return GalleryPlate("Architecture/Terrace_return");
            Stage(new Vector3(-8.4f,0,-26.67f),new Vector3(-7.2f,.40f,-33.8f));yield return GalleryPlate("Architecture/South_border");
            Stage(new Vector3(-11.75f,0,-22.2f),new Vector3(-16.7f,.40f,-10.9f));yield return GalleryPlate("Architecture/West_walk");
            Stage(new Vector3(24.48f,0,-15.6f),new Vector3(31.2f,.34f,-18.1f));yield return GalleryPlate("Architecture/Workshop_garden");
            yield return GalleryPlate("Architecture/Park_exterior",false,new Pose(new Vector3(-27.8f,7.15f,14.8f),
                Quaternion.LookRotation(new Vector3(1.5f,1.4f,-12.2f)-new Vector3(-27.8f,7.15f,14.8f))));
            yield return GalleryPlate("Architecture/South_exterior",false,new Pose(new Vector3(-18.4f,1.6f,-38.2f),
                Quaternion.LookRotation(new Vector3(-2f,1.84f,-23f)-new Vector3(-18.4f,1.6f,-38.2f))));
            Stage(new Vector3(2.9f,0,-26.69f),new Vector3(-.55f,.92f,-41.5f));yield return GalleryPlate("Architecture/Alcove_from_inside");
            Stage(new Vector3(-8.64f,0,4.21f),new Vector3(-25f,.65f,9.7f));yield return GalleryPlate("Architecture/Study_garden");
            Stage(new Vector3(-11.37f,0,-18.57f),new Vector3(-29f,4.0f,-18.63f));yield return GalleryPlate("Architecture/Fuji_over_wall");
            Stage(new Vector3(-11.92f,0,-23.62f),new Vector3(-18.38f,.08f,-15.78f));yield return GalleryPlate("Architecture/Reflecting_court");
            Stage(new Vector3(9.2f,0,-27.04f),new Vector3(3.55f,-.165f,-29.52f));yield return GalleryPlate("Architecture/Ring_south");
            Stage(new Vector3(-1.97f,0,6.45f),new Vector3(.51f,-.16f,8.73f));yield return GalleryPlate("Architecture/Ring_north");
            Stage(new Vector3(24.56f,0,-18.65f),new Vector3(26.98f,-.18f,-14.12f));yield return GalleryPlate("Architecture/Ring_workshop");
            float orthoSize=a.eye.orthographicSize;
            try{
                a.eye.orthographic=true;a.eye.orthographicSize=23.1f;
                yield return GalleryPlate("Architecture/Ring_overview",false,new Pose(new Vector3(5.6f,48f,-10.4f),Quaternion.Euler(90,0,0)));
            }finally{a.eye.orthographic=false;a.eye.orthographicSize=orthoSize;}
            var waterProps=new MaterialPropertyBlock();
            architecture.transform.Find("West reflecting water").GetComponent<Renderer>().GetPropertyBlock(waterProps);
            Check(waterProps.GetTexture("_CourtMirror") is RenderTexture rendered&&rendered.IsCreated()&&waterProps.GetFloat("_MirrorReady")>.5f,"水面从正式玩家相机生成庭院倒影");
            var ringProps=new MaterialPropertyBlock();
            architecture.transform.Find("Perimeter reflecting water").GetComponent<Renderer>().GetPropertyBlock(ringProps);
            Check(ringProps.GetTexture("_CourtMirror")==waterProps.GetTexture("_CourtMirror")&&ringProps.GetFloat("_MirrorReady")>.5f,
                "环池与西侧镜池共用一次实时倒影");
            Stage(new Vector3(4.47f,0,-25.53f),new Vector3(5.41f,.96f,-33.0f));yield return GalleryPlate("Architecture/Bronze_lawn");
            var riverStone=architecture.transform.Find("Estate winding gravel circuit").GetComponent<Renderer>().sharedMaterial;
            Check(riverStone.name=="Graphite river pebbles" && riverStone.GetTexture("_ParallaxMap") &&
                riverStone.IsKeywordEnabled("_NORMALMAP") && riverStone.IsKeywordEnabled("_OCCLUSIONMAP"),
                "环路与南门支路共用灰黑鹅卵石基色、法线、高度与接触阴影");
            Stage(new Vector3(-1.94f,0,-27.09f),new Vector3(-.64f,-.25f,-32.03f));
            float lens=a.eye.fieldOfView;
            try { a.eye.fieldOfView=24f;yield return GalleryPlate("Architecture/Pebble_detail"); }
            finally { a.eye.fieldOfView=lens; }
            Stage(new Vector3(-5.6f,0,-27.15f),new Vector3(-5.5f,-.13f,-31.7f));
            try { a.eye.fieldOfView=25f;yield return GalleryPlate("Architecture/Low_turf"); }
            finally { a.eye.fieldOfView=lens; }
            Stage(new Vector3(10.30f,0,-16.88f),new Vector3(13,1.53f,-16.4f));yield return GalleryPlate("Architecture/Workshop_threshold");
            joinery.workshopDoor.SetActive(false);yield return new WaitForSecondsRealtime(1.15f);
            Check(joinery.southLeaf.localPosition.z< -1.4f && joinery.northLeaf.localPosition.z>1.4f,"解锁后两扇障子各自退入墙内");
            yield return GalleryPlate("Architecture/Workshop_open");
            joinery.workshopDoor.SetActive(true);yield return new WaitForSecondsRealtime(1.15f);
            Check(Mathf.Abs(joinery.southLeaf.localPosition.z)+Mathf.Abs(joinery.northLeaf.localPosition.z)<.001f,"重置时障子重新合拢");

            var faces=Enumerable.Range(1,4).Select(i=>architecture.transform.Find("Split limestone "+i).GetComponent<MeshFilter>()).ToArray();
            Check(faces.All(f=>f.sharedMesh.vertexCount>10000)&&architecture.transform.Find("Recessed lime joints"),"庭院内面砌有带倒角、厚度和灰缝的独立石块");
            var vessel=Sample("P02").GetComponentsInChildren<MeshRenderer>().First(r=>r.name=="Wheel-thrown vessel");
            Check(vessel.sharedMaterials.Length==2&&vessel.sharedMaterials[0].name=="Thrown sienna"&&vessel.sharedMaterials[1].name=="Stoneware biscuit"&&
                vessel.GetComponent<MeshFilter>().sharedMesh.subMeshCount==2,"种植盆的轮制盆身与露胎圈足使用独立陶质");
            var glaze=Sample("P08").GetComponentsInChildren<MeshRenderer>().First(r=>r.name=="Wheel-thrown vessel");
            Check(glaze.sharedMaterial.name=="Ash celadon"&&glaze.sharedMaterial.IsKeywordEnabled("_NORMALMAP")&&glaze.sharedMaterial.GetTexture("_MetallicGlossMap"),"组合盆的灰青釉具有独立光滑度与微表面");
            var potView=vessel.bounds.center+new Vector3(.50f,.29f,-.72f)*Mathf.Max(.75f,vessel.bounds.size.y/.48f);
            yield return GalleryPlate("Architecture/Thrown_planter",false,new Pose(potView,Quaternion.LookRotation(vessel.bounds.center+Vector3.up*.07f-potView)));
            var glazeView=glaze.bounds.center+new Vector3(.47f,.28f,-.86f);
            yield return GalleryPlate("Architecture/Celadon_planter",false,new Pose(glazeView,Quaternion.LookRotation(glaze.bounds.center-glazeView)));
            Stage(new Vector3(-12.54f,0,-11.45f),new Vector3(-29.64f,1.46f,-8.88f));
            try { a.eye.fieldOfView=14f;yield return GalleryPlate("Architecture/Court_stonework"); }
            finally { a.eye.fieldOfView=lens; }
            var chair=Sample("F01");var chairAt=chair.transform.position;
            Stage(chairAt+new Vector3(-.84f,0,-.90f),chairAt+Vector3.up*.59f);
            yield return Frames(6);yield return GalleryPlate("Architecture/Chair_joint",true);
            foreach(string lighting in new[]{"Morning","Dusk"})
            {
                a.Commit(d=>d.environmentPresetId=lighting);yield return new WaitForSecondsRealtime(1.8f);
                var evening=architecture.GetComponent<PavilionDaylight>().eveningAccents;
                Check(evening.Length==11 && evening.All(l=>l.enabled==(lighting=="Dusk")),"夜展独立回路随环境切换 / "+lighting);
                if(lighting=="Dusk")
                {
                    yield return VerifyLuminaire("夜间家具",new Vector3(4.65f,0,-16.9f),Sample("F07").GetComponent<Collider>().bounds.center,evening.Where(l=>l.name.Contains("家具")).ToArray());
                    yield return VerifyLuminaire("夜间植物",new Vector3(-4.8f,0,-18.5f),Sample("P08").GetComponent<Collider>().bounds.center,evening.Where(l=>l.name.Contains("植物")).ToArray());
                }
                if(lighting=="Dusk") {
                    Stage(new Vector3(3.56f,0,-26.48f),new Vector3(5.43f,.70f,-33.2f));yield return GalleryPlate("Architecture/Dusk_border");
                    Stage(new Vector3(-11.92f,0,-23.62f),new Vector3(-18.38f,.08f,-15.78f));yield return GalleryPlate("Architecture/Dusk_reflecting_court");
                }
                Stage(new Vector3(0,.035f,-26),new Vector3(0,2.35f,-8));yield return GalleryPlate("Architecture/"+lighting+"_Promenade");
                Stage(new Vector3(.25f,.035f,-18.9f),new Vector3(0,3.85f,-7.06f));yield return GalleryPlate("Architecture/"+lighting+"_Portal");
                Stage(new Vector3(-7.04f,.035f,-5.75f),new Vector3(-3.75f,4.74f,-2.35f));yield return GalleryPlate("Architecture/"+lighting+"_Lounge_Wall");
                Stage(new Vector3(7.88f,.035f,.20f),new Vector3(3.40f,4.74f,-2.35f));yield return GalleryPlate("Architecture/"+lighting+"_Family_Wall");
                Stage(new Vector3(-1.1f,.035f,-23.8f),new Vector3(1,5.8f,-17));yield return GalleryPlate("Architecture/"+lighting+"_Roof");
                Stage(new Vector3(-3.4f,.035f,-19),new Vector3(-9.4f,2.05f,-14));yield return GalleryPlate("Architecture/"+lighting+"_Nursery");
                Stage(new Vector3(3.4f,.035f,-20),new Vector3(8.8f,2.05f,-13));yield return GalleryPlate("Architecture/"+lighting+"_Furniture");
                Stage(new Vector3(2.92f,.035f,-20.2f),new Vector3(2.78f,1.0f,-19.15f));yield return GalleryPlate("Architecture/"+lighting+"_Reading_Stand");
                Stage(new Vector3(.2f,.035f,-8.1f),new Vector3(5.8f,2.1f,-.4f));yield return GalleryPlate("Architecture/"+lighting+"_Family_Room");
            }
        }
    }
}
