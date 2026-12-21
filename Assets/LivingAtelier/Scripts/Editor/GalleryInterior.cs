using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Atelier.Authoring
{
    public static partial class ArchitectureRefinement
    {
        static readonly string[] DirectoryNames = { "入馆指南", "融合展区", "学院方向", "训练 1", "训练 2", "训练 3" };
        static bool DirectoryPart(Renderer r) => DirectoryNames.Any(n => r.name == n || r.name == n + " / stand" ||
            (r.transform.parent && r.transform.parent.name == n + " / text"));
        static bool SupersededCaption(Renderer r)
        {
            if(r.name.StartsWith("学习说明 ")||r.name.StartsWith("壁挂侧签 ")||r.name.StartsWith("侧签壁座 "))return true;
            if(!r.GetComponent<TextMeshPro>()||!r.transform.parent)return false;
            string n=r.transform.parent.name;
            return WallHeading(r)||WallCardId(n)!=null||n.StartsWith("课题文字 ")||n.StartsWith("展签 F")||n.StartsWith("植物标签 P")||n.StartsWith("融合铭牌 X")||n=="地毯展签 A05";
        }
        static bool Plinth(string n) => n.StartsWith("苗圃基座 ") || n.StartsWith("展台 ") || n.StartsWith("融合低台 ");
        static bool Plate(string n) => n.StartsWith("苗圃展签 ") || n.StartsWith("标牌 ") || n.StartsWith("融合展签 ");

        // Four sides of a sawn extrusion. All components are emitted in world metres into batched meshes.
        static void Section(MeshDraft mesh, Vector3 from, Vector3 to, float width, float depth)
        {
            Vector3 axis=(to-from).normalized;
            Vector3 lateral=Vector3.Cross(axis,Mathf.Abs(axis.y)>.99f ? Vector3.forward : Vector3.up).normalized*width*.5f;
            Vector3 height=Vector3.Cross(lateral.normalized,axis)*depth*.5f;
            Vector3 a=from-lateral-height,b=from+lateral-height,c=from+lateral+height,d=from-lateral+height, v=to-from;
            mesh.Quad(a,b,c,d); mesh.Quad(d+v,c+v,b+v,a+v);
            mesh.Quad(b,a,a+v,b+v); mesh.Quad(c,b,b+v,c+v); mesh.Quad(d,c,c+v,d+v); mesh.Quad(a,d,d+v,a+v);
        }

        static Material Limestone(string name, Color color)
        {
            string normalPath=AssetRoot+"Vein cut limestone relief.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(normalPath);
            if(importer.textureType!=TextureImporterType.NormalMap){importer.textureType=TextureImporterType.NormalMap;importer.SaveAndReimport();}
            var m=Finish(name,"Stone",color,.36f);
            m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(AssetRoot+"Vein cut limestone.png"));
            m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
            m.SetFloat("_BumpScale",.56f);m.EnableKeyword("_NORMALMAP");EditorUtility.SetDirty(m);
            return m;
        }

        static void BuildLantern(Transform root,string name,RoofSection roof,int bays,
            Material glass,Material metal,Material oak,bool glazedStart=true,bool glazedEnd=true)
        {
            var seals=new MeshDraft();var panes=new MeshDraft();var frame=new MeshDraft();var timber=new MeshDraft();var curb=new MeshDraft();
            Rect footprint=roof.footprint;int across=roof.spans;
            Vector3 At(int i,int j)=>new Vector3(roof.X(i),roof.Height(i), Mathf.Lerp(footprint.yMin,footprint.yMax,j/(float)bays));
            for(int j=0;j<=bays;j++)
            {
                bool primary=j%2==0 || j==bays;
                Vector3 bearingOffset=j==0&&!glazedStart?Vector3.forward*.145f:Vector3.zero;
                for(int i=0;i<across;i++)
                {
                    var p=At(i,j);var q=At(i+1,j);
                    Section(frame,p-Vector3.up*.029f,q-Vector3.up*.029f,.060f,.104f);
                    if(primary)
                    {
                        // At the shared gable the lower residential arch sits on the room
                        // side of the abutment; its timber ends should not break through the gallery face.
                        var seat=Vector3.down*.234f+bearingOffset;
                        if(bearingOffset!=Vector3.zero)
                            Section(frame,p+bearingOffset-Vector3.up*.029f,q+bearingOffset-Vector3.up*.029f,.060f,.104f);
                        Section(timber,p+seat,q+seat,.14f,.40f);
                    }
                    else if(!glazedStart&&!glazedEnd)
                        Section(timber,p-Vector3.up*.153f,q-Vector3.up*.153f,.093f,.244f);
                    if(j==bays)continue;
                    var u=At(i,j+1);var v=At(i+1,j+1);
                    // Each bay has a planar interior lite. The joints are covered by pressure caps.
                    panes.Quad(p,q,v,u);
                    Vector3 lift=Vector3.up*.024f;
                    panes.Quad(u+lift,v+lift,q+lift,p+lift);
                    foreach(var pair in new[]{(p,q),(q,v),(v,u),(u,p)})
                        panes.Quad(pair.Item1,pair.Item1+lift,pair.Item2+lift,pair.Item2);
                    if(j==0)Section(seals,p+lift,q+lift,.074f,.009f);
                    Section(seals,u+lift,v+lift,.074f,.009f);
                    Section(seals,p+lift,u+lift,.070f,.009f);
                }
                if(!primary)continue;
                foreach(int i in new[]{0,across})
                {
                    var head=At(i,j)+bearingOffset;
                    // Align the bearing with the facade below the overhanging rafter.
                    if(name=="Gallery lantern"&&i==0){head.x=-12.98f;head.z=Mathf.Clamp(head.z,-27.58f,-7.08f);head.y=roof.HeightAt(head.x);}
                    if(name=="Workshop lantern"&&i==across){head.x=25f;head.z=Mathf.Clamp(head.z,-24f,-10f);head.y=roof.HeightAt(head.x);}
                    if(name=="Gallery lantern" && i==across && Mathf.Abs(head.z-WorkshopDoorZ)<1.5f)
                    {
                        // This arch lands over the workshop opening. A deep header distributes
                        // its load to the two jambs; the glazing mullion starts above the header.
                        const float jambX=13.06f, headerY=3.89f;
                        foreach(int side in new[]{-1,1}){
                            var basePoint=new Vector3(jambX,-.065f,WorkshopDoorZ+side*1.54f);
                            Section(curb,basePoint,new Vector3(jambX,headerY-.105f,basePoint.z),.142f,.14f);
                        }
                        var beamCentre=new Vector3((head.x+jambX)*.5f,headerY,WorkshopDoorZ);
                        Section(curb,beamCentre-Vector3.forward*1.62f,beamCentre+Vector3.forward*1.62f,
                            head.x-jambX+.14f,.21f);
                        Section(curb,new Vector3(head.x,headerY+.105f,head.z),head-Vector3.up*.21f,.14f,.17f);
                    }
                    else Section(curb,new Vector3(head.x,-.065f,head.z),head-Vector3.up*.21f,.14f,.17f);
                }
            }
            for(int i=0;i<=across;i++)
            {
                var p=At(i,0);var q=At(i,bays);
                Section(frame,p-Vector3.up*.036f,q-Vector3.up*.036f,.052f,.098f);
            }
            // The perimeter glazing closes the gap between the existing enclosure and the new crown.
            foreach(int i in new[]{0,across})
            {
                var p=At(i,0);var q=At(i,bays);
                if(name=="Gallery lantern"&&i==0 || name=="Workshop lantern"&&i==across)continue;
                var low=new Vector3(p.x,3.35f,p.z);var end=new Vector3(q.x,3.35f,q.z);
                panes.Quad(low,p,q,end);panes.Quad(end,q,p,low); Section(frame,low,end,.095f,.095f);
            }
            foreach(int j in new[]{0,bays})
                for(int i=0;i<across;i++)
                {
                    if(j==0&&(!glazedStart||name=="Gallery lantern")||j==bays&&!glazedEnd)continue;
                    var p=At(i,j);var q=At(i+1,j);var a=new Vector3(p.x,3.35f,p.z);var b=new Vector3(q.x,3.35f,q.z);
                    panes.Quad(a,p,q,b);panes.Quad(b,q,p,a); Section(frame,a,p,.049f,.068f); Section(frame,a,b,.08f,.09f);
                }
            var glazing=panes.Build();
            glazing.uv=glazing.vertices.Select(p=>new Vector2((p.x-footprint.xMin)*across/footprint.width,(p.z-footprint.yMin)*bays/footprint.height)).ToArray();
            Store(root,name+" glazing",glazing,glass,true);
            root.Find(name+" glazing").GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            Store(root,name+" pressure caps",frame.Build(),metal,true);
            var members=timber.Build();
            // The wood fibres and glue laminations follow the span of each arch.
            members.uv=members.vertices.Select(v=>new Vector2((v.y+v.z)*.7f,v.x*.27f)).ToArray();
            members.RecalculateTangents();
            Store(root,name+" laminated timber",members,oak,true);
            Store(root,name+" glazing gaskets",seals.Build(),metal,true);
            Store(root,name+" mullions",curb.Build(),metal);
        }

        // Shoulder, arris, and inset toe share an identical top datum with the original exhibit.
        static void Ring(MeshDraft d,Transform t,float width,float depth,float inset0,float y0,float inset1,float y1,bool lid=false)
        {
            const int corners=4,steps=6;
            Vector3 Point(int k,float inset,float y)
            {
                int corner=(k/(steps+1))%corners;float a=(corner*90f+(k%(steps+1))*90f/steps)*Mathf.Deg2Rad;
                float radius=Mathf.Min(.065f,Mathf.Min(width,depth)*.12f);
                float x=(corner==0||corner==3 ? 1:-1)*(width/2-inset-radius)+Mathf.Cos(a)*radius;
                float z=(corner<2 ? 1:-1)*(depth/2-inset-radius)+Mathf.Sin(a)*radius;
                return t.position+t.rotation*new Vector3(x,y,z);
            }
            int n=corners*(steps+1);
            for(int k=0;k<n;k++)
            {
                int h=(k+1)%n;var a=Point(k,inset0,y0);var b=Point(h,inset0,y0);var c=Point(h,inset1,y1);var e=Point(k,inset1,y1);
                d.Quad(a,e,c,b);
                if(lid)d.Triangle(t.position+t.up*y1,c,e);
            }
        }

        static void ReadingStand(Transform root,string id,Vector3 foot,float yaw,string heading,string title,string lines,
            TMP_FontAsset font,MeshDraft bronze,MeshDraft timber,MeshDraft paper)
        {
            var rot=Quaternion.Euler(0,yaw,0);
            var slope=rot*Quaternion.Euler(36,0,0);
            var center=foot+Vector3.up*1.01f;
            Section(bronze,foot+rot*Vector3.back*.165f+Vector3.up*.014f,foot+rot*Vector3.forward*.165f+Vector3.up*.014f,.32f,.028f);
            Section(bronze,foot+Vector3.up*.026f,center+rot*Vector3.forward*.07f,.09f,.042f);
            void Layer(MeshDraft d,float h,float w,float thick,float offset)
            {
                var c=center+slope*Vector3.back*offset;
                Vector3 a=c-slope*Vector3.right*w*.5f,b=c+slope*Vector3.right*w*.5f;
                // Same tilt as the printed slip and folded backing.
                Vector3 u=slope*Vector3.up*h*.5f,n=slope*Vector3.forward*thick*.5f;
                d.Quad(a-u-n,a+u-n,b+u-n,b-u-n);d.Quad(a-u+n,b-u+n,b+u+n,a+u+n);
                d.Quad(a+u-n,a+u+n,b+u+n,b+u-n);d.Quad(a-u+n,a-u-n,b-u-n,b-u+n);
                d.Quad(a-u+n,a+u+n,a+u-n,a-u-n);d.Quad(b-u-n,b+u-n,b+u+n,b-u+n);
            }
            Layer(timber,.425f,.69f,.026f,0);Layer(bronze,.408f,.673f,.004f,.015f);Layer(paper,.390f,.655f,.002f,.018f);
            void Line(string label,string value,float height,float size,Color ink)
            {
                var mount=new GameObject(id+" "+label).transform;mount.SetParent(root,false);
                mount.SetPositionAndRotation(center+slope*(Vector3.up*height+Vector3.back*.024f),slope);
                var go=new GameObject("印字",typeof(RectTransform));go.transform.SetParent(mount,false);
                var txt=go.AddComponent<TextMeshPro>();txt.font=font;txt.fontSize=size;txt.alignment=TextAlignmentOptions.MidlineLeft;
                txt.enableWordWrapping=false;txt.color=ink;txt.text=value;
                txt.rectTransform.sizeDelta=new Vector2(.59f,.14f);
                txt.rectTransform.anchoredPosition3D=Vector3.zero;
                go.layer=2;txt.ForceMeshUpdate(true,true);
            }
            var ink=PrintInk;
            Line("index",heading,.126f,.20f,PrintInk);
            Line("title",title,.050f,.51f,ink);
            Line("caption",lines,-.075f,.245f,ink);
        }

        static void GalleryLighting(Transform root,Material metal)
        {
            var rails=new MeshDraft();var fittings=new MeshDraft();var lenses=new MeshDraft();
            var samples=UnityEngine.Object.FindObjectsOfType<Atelier.Exhibit>().Where(e=>e.isSample)
                .GroupBy(e=>e.itemId).ToDictionary(g=>g.Key,g=>g.First().GetComponent<Collider>().bounds.center);
            var app=UnityEngine.Object.FindObjectOfType<Atelier.V2.SpatialAtelier>();
            Light Head(string name,Vector3 pivot,Vector3 target,float spread,float strength,bool shadows)
            {
                Vector3 aim=(target-pivot).normalized;
                Beam(fittings,pivot-aim*.083f,pivot+aim*.097f,.077f,.085f);
                Beam(lenses,pivot+aim*.098f,pivot+aim*.102f,.065f,.065f);
                var light=new GameObject(name).AddComponent<Light>();light.transform.SetParent(root,false);
                light.transform.SetPositionAndRotation(pivot+aim*.108f,Quaternion.LookRotation(aim));
                float throwDistance=Vector3.Distance(light.transform.position,target);
                light.type=LightType.Spot;light.lightmapBakeType=LightmapBakeType.Realtime;light.renderMode=LightRenderMode.ForcePixel;
                light.range=throwDistance*1.42f+1.15f;light.spotAngle=spread;light.innerSpotAngle=spread*.62f;
                light.color=new Color(1,.86f,.69f);light.intensity=throwDistance*throwDistance*strength;
                light.shadows=shadows?LightShadows.Soft:LightShadows.None;light.shadowStrength=.70f;
                light.shadowBias=.035f;light.shadowNormalBias=.18f;light.shadowNearPlane=.08f;
                return light;
            }
            string[] botanical={"P02","P08","P09","P11","P03"};
            string[] furniture={"F12","F09","X02","F07","A02"};
            for(int wing=0;wing<2;wing++)
            {
                float x=wing==0?-3.19f:3.19f;
                Section(rails,new Vector3(x,4.05f,-25.4f),new Vector3(x,4.05f,-9.45f),.045f,.062f);
                for(int j=2;j<=8;j+=2)
                {
                    float z=Mathf.Lerp(-27.85f,-7.06f,j/10f);
                    Beam(fittings,new Vector3(x,4.08f,z),new Vector3(x,GalleryVault.HeightAt(x)-.39f,z),.008f,.008f);
                }
                for(int j=0;j<6;j++)
                {
                    float z=j<5?-24.35f+3.4f*j:wing==0?-25.08f:-19.05f;
                    var pivot=new Vector3(x,3.91f,z);
                    Section(fittings,pivot,pivot+Vector3.up*.16f,.044f,.044f);
                    var id=j<5?(wing==0?botanical:furniture)[j]:"目录";
                    var target=j<5?samples[id]:wing==0?new Vector3(-2.85f,1.07f,-25.1f):new Vector3(2.78f,1.07f,-19.15f);
                    Head("展厅射灯 "+wing+" "+id,pivot,target,j==5?40:35,j==5?.80f:1.12f,j<5);
                }
            }

            // Cross-light each display from the aisle side and the outer rail. Beam widths
            // overlap across a group, so chair backs and the opposite sides of leaves stay readable.
            for(int wing=0;wing<2;wing++)
            {
                bool planted=wing==0;
                float x=planted?-9.52f:8.68f;
                Section(rails,new Vector3(x,3.96f,-25.4f),new Vector3(x,3.96f,-8.5f),.045f,.056f);
                for(int bay=2;bay<=8;bay+=2)
                {
                    float z=Mathf.Lerp(-27.85f,-7.06f,bay/10f);
                    Beam(fittings,new Vector3(x,3.99f,z),new Vector3(x,GalleryVault.HeightAt(x)-.38f,z),.009f,.009f);
                }
                void Accent(string label,string a,string b,float z,float spread,float output,bool shadows)
                {
                    var target=(samples[a]+samples[b])*.5f+Vector3.up*.16f;
                    var pivot=new Vector3(x,3.83f,z);
                    Section(fittings,pivot,pivot+Vector3.up*.14f,.038f,.042f);
                    var lamp=Head("夜展 "+label,pivot,target,spread,output,shadows);
                    lamp.color=planted ? new Color(1,.965f,.90f):new Color(1,.91f,.80f);
                    lamp.innerSpotAngle=spread*.47f;
                    lamp.range=Vector3.Distance(pivot,target)*1.40f+.45f;
                    lamp.shadowStrength=.48f;lamp.shadowNormalBias=.06f;
                }
                if(planted)
                {
                    Accent("植物 南侧叶面","P06","P07",-24.80f,68,1.85f,true);
                    Accent("植物 中庭盆栽","P01","P08",-21.90f,69,2.05f,false);
                    Accent("植物 临窗株丛","P05","P09",-18.30f,65,1.82f,true);
                    Accent("植物 北侧叶缘","P10","P04",-13.15f,71,1.68f,false);
                    Accent("植物 展台正面","P12","P13",-10.80f,72,1.90f,true);
                }
                else
                {
                    Accent("家具 入口椅柜","F10","F12",-23.35f,72,1.72f,false);
                    Accent("家具 写字台","F09","F08",-22.45f,66,1.84f,true);
                    Accent("家具 中段陈列","X02","X01",-17.85f,72,1.82f,false);
                    Accent("家具 沙发布面","F07","X03",-14.65f,68,2.10f,true);
                    Accent("家具 座椅茶几","F01","F02",-10.75f,72,1.95f,true);
                    Accent("家具 东侧柜体","F13","F05",-9.08f,67,1.50f,false);
                }
            }

            void RoomHead(string name,float x,float z,Vector3 target,float spread)
            {
                var soffit=new Vector3(x,ResidentialVault.HeightAt(x)-LiningUnderside,z);
                var pivot=soffit-Vector3.up*.175f;
                Beam(fittings,soffit+Vector3.up*.025f,soffit-Vector3.up*.035f,.102f,.098f);
                Beam(fittings,soffit-Vector3.up*.030f,pivot,.029f,.029f);
                Head("住宅射灯 "+name,pivot,target,spread,.98f,true);
            }
            Vector3 Slot(string id,float lift)=>app.plan.Slot(id).position+Vector3.up*lift;
            RoomHead("会客厅沙发",-4.32f,-5.03f,Slot("L-sofa",.67f),45);
            RoomHead("会客厅茶几",-6.55f,-3.43f,Slot("room-tea",.41f),43);
            RoomHead("书房桌面",-5.24f,3.34f,Slot("S-desk",.78f),43);
            RoomHead("书房陈列",-7.12f,4.99f,Slot("room-study-wall",.35f),44);
            RoomHead("家庭阅读角",4.85f,4.22f,Slot("family-reading",.72f),43);
            RoomHead("家庭会客区",6.13f,-2.94f,Slot("family-tea",.44f),49);
            RoomHead("家庭植物架",5.06f,1.12f,Slot("family-wall",.36f),40);

            Store(root,"Gallery lighting tracks",rails.Build(),metal,true);
            Store(root,"Track head bodies",fittings.Build(),metal,true);
            var lens=Finish("Opal track lenses","Plaster",new Color(1,.93f,.75f),.34f);
            lens.EnableKeyword("_EMISSION");lens.SetColor("_EmissionColor",new Color(1,.77f,.44f)*3.7f);
            EditorUtility.SetDirty(lens);Store(root,"Track optics",lenses.Build(),lens,true);
        }

        static void PerimeterShade(Transform root,int side,Material oak,Material bronze)
        {
            var blades=new MeshDraft();var carriers=new MeshDraft();var rods=new MeshDraft();
            float start=side<0?-27.0f:-26.55f,end=side<0?-8.08f:-7.77f;
            Vector3 Point(int fin,float z)
            {
                float t=Mathf.InverseLerp(start,end,z);
                float reach=2.62f+.81f*Mathf.Sin(t*Mathf.PI*1.7f+(side<0?.05f:.63f));
                float u=fin/10f;
                return new Vector3(side*(12.88f-u*reach),4.22f+.30f*u-.18f*Mathf.Cos(Mathf.PI*t),z);
            }
            for(int fin=0;fin<=10;fin++)
                for(int j=0;j<44;j++)
                    Section(blades,Point(fin,Mathf.Lerp(start,end,j/44f)),Point(fin,Mathf.Lerp(start,end,(j+1)/44f)),.058f,.126f);
            foreach(int bay in new[]{1,2,4,6,8,9})
            {
                float z=Mathf.Lerp(-27.85f,-7.06f,bay/10f);
                var a=Point(0,z)+Vector3.up*.087f;var b=Point(10,z)+Vector3.up*.087f;
                Section(carriers,a,b,.053f,.050f);
                foreach(var p in new[]{a,b})
                {
                    float t=(p.x+13.39f)/26.78f;
                    var head=new Vector3(p.x,4.75f+6.2f*t*(1-t)-.09f,p.z);
                    Beam(rods,p,head,.009f,.009f);
                    Section(carriers,head-Vector3.right*.07f,head+Vector3.right*.07f,.079f,.035f);
                }
            }
            string wing=side<0?"Botanical":"Furniture";
            Store(root,wing+" bent oak screens",blades.Build(),oak,true);
            Store(root,wing+" screen outriggers",carriers.Build(),bronze,true);
            Store(root,wing+" screen suspension",rods.Build(),bronze,true);
        }

        static bool BenchPart(Renderer r) => r.name.StartsWith("培养台 /") || r.name=="V3 / workshop fascia" ||
            (r.transform.parent&&r.transform.parent.name=="培养器物铭牌");

        static void ConservationBench(Transform root,Renderer[] originals,Material wood,Material metal,Material stone,TMP_FontAsset font)
        {
            var top=originals.First(r=>r.name=="培养台 / 橡木台面").transform;
            Vector3 P(float x,float y,float z)=>top.position+top.rotation*new Vector3(x,y,z);
            var joinery=new MeshDraft();var hardware=new MeshDraft();var counter=new MeshDraft();
            Ring(counter,top,1.92f,.80f,.006f,.009f,0,.015f);
            Ring(counter,top,1.92f,.80f,0,.015f,0,.036f);
            Ring(counter,top,1.92f,.80f,0,.036f,.004f,.040f,true);
            Ring(joinery,top,1.89f,.77f,.012f,-.059f,0,-.047f);
            Ring(joinery,top,1.89f,.77f,0,-.047f,0,.009f,true);
            foreach(float x in new[]{-.75f,.75f})
            {
                foreach(float z in new[]{-.275f,.275f})
                {
                    var foot=P(x,-.823f,z);var cap=P(x,-.051f,z);
                    Section(joinery,foot,cap,.055f,.055f);
                    Section(hardware,P(x,-.838f,z),foot,.044f,.044f);
                }
                Section(joinery,P(x,-.59f,-.275f),P(x,-.59f,.275f),.046f,.066f);
            }
            for(int i=0;i<5;i++)Section(joinery,P(-.76f,-.542f,-.23f+i*.115f),P(.76f,-.542f,-.23f+i*.115f),.080f,.024f);
            Section(hardware,P(-.84f,-.023f,-.392f),P(-.27f,-.023f,-.392f),.009f,.061f);
            var mount=new GameObject("Care bench maker plate").transform;mount.SetParent(root,false);
            mount.SetPositionAndRotation(P(-.555f,-.023f,-.398f),top.rotation);
            var go=new GameObject("印字",typeof(RectTransform));go.transform.SetParent(mount,false);
            var text=go.AddComponent<TextMeshPro>();text.font=font;text.text="养护台　／　水壶与沙漏";text.fontSize=.23f;
            text.alignment=TextAlignmentOptions.Center;text.color=new Color(.92f,.90f,.82f);
            text.rectTransform.sizeDelta=new Vector2(.55f,.065f);text.rectTransform.anchoredPosition3D=Vector3.zero;text.enableWordWrapping=false;text.ForceMeshUpdate(true,true);
            Store(root,"Conservation bench counter",counter.Build(),stone);
            Store(root,"Conservation bench joinery",joinery.Build(),wood);
            Store(root,"Conservation bench hardware",hardware.Build(),metal);
        }

        static void NorthWallFinishes(Transform root,Material stone,Material oak,Material metal)
        {
            var baseCourse=new MeshDraft();var returns=new MeshDraft();var battens=new MeshDraft();
            foreach(int side in new[]{-1,1})
            {
                var start=new Vector3(side*1.69f,.105f,-7.202f);
                var end=new Vector3(side*12.87f,.105f,-7.202f);
                Section(baseCourse,start,end,.054f,.20f);
                Section(returns,start+Vector3.up*.106f,end+Vector3.up*.106f,.046f,.007f);
                // The finned oak returns mark the threshold without narrowing the opening.
                for(int j=0;j<10;j++)
                {
                    float x=side*(1.82f+j*.058f);
                    Section(battens,new Vector3(x,.210f,-7.212f),new Vector3(x,3.407f,-7.212f),.034f,.041f);
                }
            }
            // A flush oak lining turns up both cheeks and across the head of the actual opening.
            Section(battens,new Vector3(-1.685f,3.393f,-7.066f),new Vector3(1.685f,3.393f,-7.066f),.326f,.032f);
            Store(root,"North wall skirting",baseCourse.Build(),stone);
            Store(root,"Skirting shadow reveal",returns.Build(),metal);
            Store(root,"Fluted oak door returns",battens.Build(),oak);
        }

        static void Daylight(Transform root)
        {
            var sky=AssetDatabase.LoadAssetAtPath<Material>(AssetRoot+"Hillside daylight.mat");
            sky.SetTexture("_Tex",AssetDatabase.LoadAssetAtPath<Cubemap>(AssetRoot+"Alpine valley.hdr"));
            sky.SetTexture("_Vista",AssetDatabase.LoadAssetAtPath<Texture2D>(AssetRoot+"Spring lake vista.png"));
            sky.SetFloat("_Rotation",64f);EditorUtility.SetDirty(sky);
            var m=root.gameObject.AddComponent<Atelier.PavilionDaylight>();m.panorama=sky;
            string outlinePath=AssetRoot+"Exhibit edge ink.mat";
            var outline=AssetDatabase.LoadAssetAtPath<Material>(outlinePath);
            if(!outline){outline=new Material(Shader.Find("Atelier/Exhibit silhouette"));AssetDatabase.CreateAsset(outline,outlinePath);}
            m.guideOutline=outline;
            m.eveningAccents=root.GetComponentsInChildren<Light>().Where(l=>l.name.StartsWith("夜展 ")).ToArray();
            var environment=UnityEngine.Object.FindObjectOfType<Atelier.StudioEnvironment>();
            foreach(var source in new[]{environment.morningAir,environment.duskAir})
            {
                source.playOnAwake=false;source.loop=false;source.volume=0;source.spatialBlend=.64f;
                source.minDistance=4;source.maxDistance=38;source.dopplerLevel=0;
                EditorUtility.SetDirty(source);
            }
            environment.warmPlaster=AssetDatabase.LoadAssetAtPath<Material>("Assets/LivingAtelier/Art/Materials/Plaster.mat");
            environment.softStone=AssetDatabase.LoadAssetAtPath<Material>(AssetRoot+"Original soft stone walls.mat");
            foreach(var face in environment.wallFaces)face.sharedMaterial=environment.warmPlaster;
            EditorUtility.SetDirty(environment);
            var probe=new GameObject("Gallery interior reflection").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(root,false);probe.transform.position=new Vector3(0,2.85f,-17.45f);
            probe.mode=ReflectionProbeMode.Realtime;probe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;probe.resolution=128;probe.boxProjection=true;
            probe.size=new Vector3(28,8,23);probe.nearClipPlane=.18f;probe.farClipPlane=70;probe.intensity=.85f;probe.importance=2;
            m.gallery=probe;
        }

        static void GalleryInterior(Transform root,Renderer[] existing,Material brass,Material wood)
        {
            var bronze=Finish("Patinated aluminium","Metal",new Color(.29f,.30f,.275f),.47f);
            var oak=SurfaceScan("Glulam soffit","oak_veneer_01",new Color(.94f,.92f,.86f),1.24f,.24f,.76f);
            var stone=SurfaceScan("Honed aggregate display stone","terrazzo_tiles",new Color(.97f,.97f,.94f),.84f,.19f,.78f);
            var paper=Finish("Porcelain enamel sign face","Plaster",new Color(.92f,.90f,.82f),.43f);
            string path=AssetRoot+"Low iron laminated glass.mat";
            var glass=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!glass){glass=new Material(Shader.Find("Atelier/Laminated roof glass"));AssetDatabase.CreateAsset(glass,path);}
            BuildLantern(root,"Gallery lantern",GalleryVault,10,glass,bronze,oak,glazedEnd:false);
            BuildLantern(root,"Study lantern",ResidentialVault,6,glass,bronze,oak,glazedStart:false,glazedEnd:false);
            BuildLantern(root,"Workshop lantern",new RoofSection(Rect.MinMaxRect(13.39f,-24.30f,25.37f,-9.70f),6,4.66f,.93f),6,glass,bronze,oak);

            LandscapeWindows(root,glass,bronze);
            EstatePortal(root,Limestone("Garden cut limestone",new Color(.78f,.77f,.69f)),bronze);
            SouthParapet(root,stone,AssetDatabase.LoadAssetAtPath<Material>("Assets/LivingAtelier/Art/Materials/Plaster.mat"));
            PerimeterShade(root,-1,oak,bronze);PerimeterShade(root,1,oak,bronze);
            GalleryLighting(root,bronze);
            NorthWallFinishes(root,stone,oak,bronze);
            EncloseResidentialWalls(root,existing);
            ResidentialCeilings(root,Finish("Vault lining","Plaster",new Color(.92f,.90f,.84f),.28f),oak);
            Daylight(root);
            AlpineGround(root,stone,oak);
            WorkshopDoorway(root,bronze,existing);
            var font=existing.Select(r=>r.GetComponent<TextMeshPro>()).First(t=>t&&t.font).font;
            var catalog=UnityEngine.Object.FindObjectOfType<Atelier.V2.SpatialAtelier>().catalogItems.ToDictionary(i=>i.id);
            var enamel=new MeshDraft();
            var bodies=new MeshDraft();var toes=new MeshDraft();var arrises=new MeshDraft();var labels=new MeshDraft();
            foreach(var r in existing.Where(r=>r.gameObject.activeInHierarchy && (Plinth(r.name)||Plate(r.name))))
            {
                var t=r.transform;var size=Vector3.Scale(r.GetComponent<MeshFilter>().sharedMesh.bounds.size,t.lossyScale);
                float w=Mathf.Abs(size.x),h=Mathf.Abs(size.y),d=Mathf.Abs(size.z);
                if(Plinth(r.name))
                {
                    float bottom=-h*.5f, top=h*.5f, joint=bottom+Mathf.Min(.058f,h*.26f);
                    Ring(toes,t,w,d,.045f,bottom,.045f,joint,true);
                    Ring(bodies,t,w,d,.005f,joint,0,joint+.006f);
                    Ring(bodies,t,w,d,0,joint+.006f,0,top-.008f);
                    Ring(bodies,t,w,d,0,top-.008f,.008f,top,true);
                }
                else
                {
                    string id=r.name.Substring(r.name.LastIndexOf(' ')+1);
                    // The original curator-authored mount belongs to this plinth, including its facing.
                    float width=Mathf.Min(w,.89f),height=Mathf.Min(h,.15f);
                    Section(labels,t.position-t.right*width*.5f,t.position+t.right*width*.5f,d,height);
                    var face=t.position-t.forward*(d*.5f+.002f);
                    ExhibitCard(root,catalog[id],face,t.rotation,font,enamel,arrises,width,height);
                }
            }
            foreach(var text in existing.Where(r=>r.GetComponent<TextMeshPro>()&&r.transform.parent&&r.gameObject.activeInHierarchy))
            {
                string id=WallCardId(text.transform.parent.name);
                if(id==null)continue;
                var centre=text.transform.position;centre.y=.83f;centre.z=-7.224f;
                ExhibitCard(root,catalog[id],centre,Quaternion.identity,font,enamel,arrises);
            }
            WallHeadings(root,existing);
            Store(root,"Exhibition stone courses",bodies.Build(),stone);
            Store(root,"Recessed exhibit toes",toes.Build(),bronze);
            Store(root,"Exhibit enamel inserts",enamel.Build(),paper);
            Store(root,"Exhibit label rails",labels.Build(),bronze);
            Store(root,"Exhibit label hems",arrises.Build(),brass);
            var supports=new MeshDraft();var backs=new MeshDraft();var cards=new MeshDraft();
            var centreline=UnityEngine.Object.FindObjectOfType<Atelier.V2.SpatialAtelier>().plan.gallery.center;
            var westIndex=new Vector3(-2.85f,0,-20.7f);var eastIndex=new Vector3(2.85f,0,-20.7f);
            ReadingStand(root,"Arrival",westIndex,InwardYaw(westIndex,centreline),"静冠展厅　／　参观索引","植物与起居","西　植物标本　　　东　家具陈列\n北　住宅研究室",font,supports,backs,cards);
            ReadingStand(root,"Living furniture",eastIndex,InwardYaw(eastIndex,centreline),"藏品系列　／　家具","共生家具","木作、植物与日常器物\n向前参观住宅研究室",font,supports,backs,cards);
            ReadingStand(root,"Study entry",new Vector3(-2.43f,0,-8.82f),13,"空间研究　／　导览","住宅研究室","会客厅　·　窗边书房　·　家庭公共区",font,supports,backs,cards);
            string[] rooms={"会客厅","窗边书房","家庭公共区"};
            string[] notes={"沙发、石几与地毯的围合关系","侧光、书桌与植物的相对位置","按轮廓完成自己的布置"};
            for(int i=0;i<rooms.Length;i++)
            {
                var old=existing.First(r=>r.name=="训练 "+(i+1)).transform;
                var foot=old.position;foot.y=0;
                ReadingStand(root,"Room "+(i+1),foot,old.eulerAngles.y,"空间研究　／　0"+(i+1),rooms[i],notes[i],font,supports,backs,cards);
            }
            ConservationBench(root,existing,wood,bronze,stone,font);
            Store(root,"Reading stand fittings",supports.Build(),bronze);Store(root,"Reading stand oak backs",backs.Build(),wood);
            Store(root,"Vitreous enamel reading faces",cards.Build(),paper);

            // Linear paving with staggered slab ends; gaps expose the original stone bed.
            var flags=new MeshDraft();
            for(int col=0;col<6;col++)
            {
                float x=-3.54f+col*1.18f;
                for(float edge=-27.84f-(col%2)*1.18f;edge< -7.06f;edge+=2.36f)
                {
                    float z=Mathf.Max(-27.84f,edge)+.003f,end=Mathf.Min(-7.06f,edge+2.36f)-.003f;
                    if(end<=z)continue;
                    var a=new Vector3(x+.003f,FloorY+.00025f,z);var b=new Vector3(x+1.177f,a.y,end);
                    flags.Quad(a,new Vector3(a.x,a.y,b.z),b,new Vector3(b.x,a.y,a.z));
                }
            }
            Store(root,"Honed promenade paving",flags.Build(),SurfaceScan("Honed public paving","marble_01",new Color(.94f,.96f,.97f),.74f,.20f,.86f));
        }
    }
}
