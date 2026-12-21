using System.Collections.Generic;
using System.Linq;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;

namespace Atelier.Authoring
{
    public static partial class AtelierAuthoring
    {
        static Transform building;
        static List<Renderer> walls;
        static List<Light> accents;
        static TMP_FontAsset font;
        static GameObject Box(string name,Vector3 pos,Vector3 size,string mat,bool collision=true,bool overhead=false)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(building);
            o.transform.position=pos;o.transform.localScale=size;
            var r=o.GetComponent<Renderer>();r.sharedMaterial=materials[mat];
            if(!collision)Object.DestroyImmediate(o.GetComponent<Collider>());
            if(overhead)o.layer=8;
            // World-scale surface repetition on large architectural faces.
            var props=new MaterialPropertyBlock();props.SetVector("_BaseMap_ST",new Vector4(Mathf.Max(1,Mathf.Max(size.x,size.z)/2),Mathf.Max(1,Mathf.Max(size.y,Mathf.Min(size.x,size.z))/2),0,0));r.SetPropertyBlock(props);
            return o;
        }
        static GameObject Box(string n,float x,float y,float z,float w,float h,float d,string m,bool c=true,bool roof=false)=>
            Box(n,new Vector3(x,y,z),new Vector3(w,h,d),m,c,roof);
        static void Wall(string n,float x,float y,float z,float w,float h,float d)
        {walls.Add(Box(n,x,y,z,w,h,d,"Plaster").GetComponent<Renderer>());}
        static void Label(string words,Vector3 at,float size,Color ink,float yaw=0)
        {
            var o=new GameObject("Inscription "+words.Replace("\n"," "));o.transform.SetParent(building);
            var t=o.AddComponent<TextMeshPro>();t.font=font;t.text=ChineseSign(words);t.fontSize=size;t.alignment=TextAlignmentOptions.Center;
            t.enableWordWrapping=false;t.color=ink;t.rectTransform.sizeDelta=new Vector2(7,1);
            o.transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
        }
        static void LightAt(string name,Vector3 at,float range,float power)
        {
            var l=new GameObject(name).AddComponent<Light>();l.transform.SetParent(building);l.transform.position=at;
            l.type=LightType.Point;l.range=range;l.intensity=power;l.color=new Color(1,.83f,.62f);l.shadows=LightShadows.None;accents.Add(l);
        }
        static void Landscape()
        {
            for(int row=0;row<2;row++)
            {
                int n=100;var verts=new Vector3[n*2];var tris=new int[(n-1)*6];
                for(int i=0;i<n;i++)
                {
                    float a=i*2*Mathf.PI/(n-1);float r=31+row*13;
                    var p=new Vector3(Mathf.Sin(a)*r,0,Mathf.Cos(a)*r);
                    verts[i*2]=p+Vector3.down*3;
                    verts[i*2+1]=p+Vector3.up*(2.5f+row*1.9f+1.9f*Mathf.Sin(3*a+.4f+row)+1.2f*Mathf.Cos(5*a+row)+.35f*Mathf.Sin(11*a));
                    if(i<n-1){int k=i*6,b=i*2;tris[k]=b;tris[k+1]=b+1;tris[k+2]=b+2;tris[k+3]=b+1;tris[k+4]=b+3;tris[k+5]=b+2;}
                }
                var mesh=new Mesh{name="Distant folded horizon "+row,vertices=verts,triangles=tris};mesh.RecalculateNormals();
                string path=Root+"Art/Models/Horizon"+row+".asset";if(File.Exists(path))mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);else AssetDatabase.CreateAsset(mesh,path);
                var o=new GameObject("Distant ridge "+row);o.transform.SetParent(building);o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=materials[row==0?"Hills":"Ridge"];
            }
        }
        static void BuildArchitecture()
        {
            font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChineseFontPath) ?? TMP_Settings.defaultFontAsset;
            walls=new List<Renderer>();accents=new List<Light>();
            building=new GameObject("Pavilion • architecture and finishes").transform;
            Box("Continuous limestone slab",0,-.145f,0,18.2f,.28f,14.2f,"Stone");
            // Inlaid expansion joints, flush with the walkable surface.
            for(int x=-8;x<9;x+=2)Box("Stone joint",x,-.001f,0,.012f,.006f,14,"Reveal",false);
            for(int z=-6;z<7;z+=2)Box("Stone joint",0,-.001f,z,18,.006f,.012f,"Reveal",false);
            Wall("Gallery wing",-6.23f,1.92f,6.94f,5.65f,3.84f,.24f);
            Wall("Atelier wing",5.98f,1.92f,6.94f,6.16f,3.84f,.24f);
            Wall("Court belvedere sill",-.25f,.39f,6.94f,6.35f,.78f,.24f);
            Box("Header over landscape",-.25f,3.60f,6.94f,6.35f,.35f,.26f,"Oak");
            Box("Panoramic window",-.25f,2.08f,6.94f,6.35f,2.68f,.045f,"Glass");
            for(int k=-1;k<=1;k++)Box("Bronze mullion",-.25f+2.14f*k,2.1f,6.91f,.056f,2.67f,.085f,"Metal");
            Wall("Entry wall west",-5.3f,1.87f,-6.96f,7.35f,3.74f,.23f);
            Wall("Entry wall east",5.2f,1.87f,-6.96f,7.62f,3.74f,.23f);
            Box("Bronze entry sill",0,.012f,-6.82f,3.35f,.022f,.17f,"Metal");
            Box("Closed glazed entry",0,1.8f,-7.02f,3.22f,3.6f,.055f,"Glass");
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*8.98f;
                Wall("Stone window seat",x,.26f,0,.25f,.52f,14);
                Box("Clerestory header",x,3.61f,0,.27f,.24f,14.1f,"Oak");
                for(int i=0;i<7;i++)
                {
                    float z=-6+i*2;
                    Box("Flush glazing",x,1.99f,z,.045f,2.98f,1.98f,"Glass");
                    Box("Window mullion",x,1.98f,z-1,.095f,3.12f,.065f,"Metal");
                }
                Box("Side roof",side*6.2f,3.83f,0,5.65f,.19f,14.1f,"Plaster",true,true);
            }
            Box("Rear base trim",-.65f,.072f,6.79f,16.8f,.14f,.045f,"Oak");
            Box("Rear roof",0,3.83f,5.75f,7f,.19f,2.6f,"Plaster",true,true);
            for(int j=0;j<10;j++)
            {
                float z=-5.65f+j*1.25f;
                Box("Pergola rafter",0,3.65f,z,7.25f,.145f,.091f,"Oak",false,true);
            }
            for(int i=0;i<26;i++)Box("North wall fluting",-8.46f+i*.12f,1.81f,6.75f,.061f,3.55f,.13f,"Oak",false);
            for(int i=0;i<13;i++)Box("East wall fluting",6.68f+i*.145f,1.81f,6.75f,.055f,3.55f,.14f,"Oak",false);
            Color ink=new Color(.085f,.115f,.09f);
            Label("L I V I N G    A T E L I E R",new Vector3(4.54f,2.55f,6.798f),2.53f,ink);
            Label("S P A T I A L    S T U D I E S      /      N o .   0 1",new Vector3(4.54f,2.20f,6.792f),1.08f,ink);
            Label("01     G A L L E R Y",new Vector3(-5.05f,2.70f,6.79f),2.7f,ink);
            Label("02     A T E L I E R",new Vector3(4.55f,1.63f,6.79f),1.68f,ink);
            Box("Court gravel",-0.18f,.015f,1.22f,4.53f,.035f,4.54f,"Gravel",false);
            for(int side=-1;side<=1;side+=2)
            {
                Box("Court edge",-.18f+side*2.28f,.034f,1.22f,.09f,.062f,4.65f,"Stone");
                Box("Court edge",-.18f,.034f,1.22f+side*2.28f,4.65f,.062f,.09f,"Stone");
            }
            Box("Tree island",-.05f,.17f,1.76f,2.1f,.34f,1.10f,"Stone");
            Box("Root bed",-.05f,.348f,1.76f,1.88f,.025f,.88f,"Soil",false);
            string treeKey=File.Exists(Root+"Art/Models/CourtOlive_02.fbx")?"CourtOlive_02":"CourtOlive";
            Spawn(treeKey,new Vector3(-.31f,.35f,1.76f),-18);
            for(int k=0;k<7;k++)
            {
                float x=-11.8f+k*3.85f;float z=10.3f+2.1f*Mathf.Sin(k);
                var grove=Spawn(treeKey,new Vector3(x,-.26f,z),k*61f);grove.transform.localScale=Vector3.one*(.90f+.24f*(k%3));
            }
            Box("Garden terrace beyond glazing",0,-.34f,9.5f,40,.18f,38,"Gravel",false);
            // Fixed planting pockets have real soil and a shallow rim.
            foreach(var kv in StudioRules.Court)
            {
                Vector3 p=kv.Value;
                Box("Court pocket "+kv.Key,p-Vector3.up*.228f,new Vector3(.64f,.405f,.64f),"Stone");
                Box("Plant medium",p-Vector3.up*.012f,new Vector3(.53f,.024f,.53f),"Soil",false);
            }
            Box("Field rug",5.65f,.012f,2.30f,4.95f,.019f,4.15f,"Felt",false);
            Box("Rug binding",5.65f,.024f,.34f,4.70f,.003f,.024f,"Linen",false);
            Box("Rug binding",5.65f,.024f,4.27f,4.70f,.003f,.024f,"Linen",false);
            var gallery=new[]{new Vector3(-4.32f,0,-3.04f),new Vector3(-7.35f,0,-2.88f),new Vector3(-6.90f,0,0),new Vector3(-6.78f,0,2.44f),
                new Vector3(-7.25f,0,4.88f),new Vector3(-4.29f,0,4.90f),new Vector3(-4.12f,0,-.84f),new Vector3(-4.12f,0,1.18f),new Vector3(-4.12f,0,3.12f)};
            foreach(var d in catalog)
            {
                int index=d.IsPlant?5+int.Parse(d.id.Substring(1)):int.Parse(d.id.Substring(1))-1;
                var pos=gallery[index];float h=d.IsPlant?.72f:.11f;
                float w=d.IsPlant?.74f:d.footprint.x+.34f;float depth=d.IsPlant?.74f:d.footprint.y+.35f;
                Box("Gallery plinth "+d.id,pos+Vector3.up*h*.5f,new Vector3(w,h,depth),"Stone");
                var sample=Spawn(d.IsPlant?d.id+"_2":d.id,pos+Vector3.up*h, d.id=="F01"?-24:0);
                if(d.IsPlant)
                {
                    Box("Exhibit vessel",pos+Vector3.up*(h+.10f),new Vector3(.36f,.20f,.36f),"Clay");
                    sample.transform.position+=Vector3.up*.20f;
                }
                var mark=sample.AddComponent<Exhibit>();mark.itemId=d.id;mark.isSample=true;
                var col=sample.AddComponent<BoxCollider>();col.center=Vector3.up*d.height*.5f;col.size=new Vector3(d.footprint.x,d.height,d.footprint.y);
                Label(d.id+"   /   "+d.title.ToUpperInvariant(),pos+new Vector3(0,h+.055f,-depth*.5f-.018f),.98f,ink);
            }
            Landscape();
            var sun=new GameObject("Sun • realtime").AddComponent<Light>();sun.type=LightType.Directional;sun.shadows=LightShadows.Soft;sun.shadowBias=.028f;sun.shadowNormalBias=.19f;sun.shadowStrength=.80f;
            RenderSettings.sun=sun;
            LightAt("Gallery wash",new Vector3(-5.5f,3.13f,-.35f),8,1);
            LightAt("Atelier lantern",new Vector3(5.5f,3.14f,1.7f),8,1);
            LightAt("Court wall wash",new Vector3(.1f,2.89f,5.93f),5,1);
            var skyPath=Root+"Settings/StudioSky.mat";var sky=AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if(!sky){sky=new Material(Shader.Find("Skybox/Procedural"));sky.SetColor("_GroundColor",new Color(.68f,.68f,.59f));AssetDatabase.CreateAsset(sky,skyPath);}
            RenderSettings.skybox=sky;
            var host=new GameObject("LIVING ATELIER");var env=host.AddComponent<StudioEnvironment>();
            env.sun=sun;env.accents=accents.ToArray();env.wallFaces=walls.ToArray();env.warmPlaster=materials["Plaster"];env.softStone=materials["StoneWall"];env.sky=sky;
            env.morningAir=Air("Morning_air",new Vector3(-1,2,1));env.duskAir=Air("Dusk_air",new Vector3(-1,2,1));env.Apply(new DesignDocument(),true);
            var probes=new GameObject("Light probe coverage").AddComponent<LightProbeGroup>();
            var points=new List<Vector3>();for(int x=-8;x<=8;x+=4)for(int z=-6;z<=6;z+=3)foreach(float y in new[]{.30f,1.55f,2.9f})points.Add(new Vector3(x,y,z));probes.probePositions=points.ToArray();
            var rig=new GameObject("Visitor");rig.transform.position=new Vector3(-1.32f,.035f,-5.70f);
            var cc=rig.AddComponent<CharacterController>();cc.center=new Vector3(0,.86f,0);cc.height=1.72f;cc.radius=.25f;cc.stepOffset=.22f;
            var eye=new GameObject("Eye • 1.65m");eye.transform.SetParent(rig.transform,false);eye.transform.localPosition=Vector3.up*1.65f;
            var cam=eye.AddComponent<Camera>();eye.tag="MainCamera";cam.fieldOfView=59;cam.nearClipPlane=.04f;cam.farClipPlane=90;
            eye.transform.LookAt(new Vector3(-.08f,1.60f,1.7f));eye.AddComponent<AudioListener>();cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            var volume=new GameObject("Studio tone").AddComponent<Volume>();volume.isGlobal=true;
            string profilePath=Root+"Settings/GalleryTone.asset";
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if(!profile){profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,profilePath);
                var tone=profile.Add<Tonemapping>();tone.mode.Override(TonemappingMode.Neutral);AssetDatabase.AddObjectToAsset(tone,profile);EditorUtility.SetDirty(profile);}
            volume.sharedProfile=profile;
            var app=host.AddComponent<StudioApp>();app.items=catalog.ToArray();app.environment=env;app.mainCamera=cam;app.walker=cc;
            app.previewSurface=GhostSurface();app.tap=Clip("Joinery_tap");app.water=Clip("Water_drops");
        }
        static AudioClip Clip(string n)=>AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/"+n+".wav");
        static AudioSource Air(string n,Vector3 pos)
        {
            var source=new GameObject(n).AddComponent<AudioSource>();source.transform.position=pos;source.clip=Clip(n);source.playOnAwake=false;
            source.loop=false;source.volume=.13f;source.spatialBlend=.32f;source.minDistance=3;source.maxDistance=20;return source;
        }
        static GameObject Spawn(string key,Vector3 position,float yaw)
        {
            var o=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Prefabs/"+key+".prefab"));
            o.transform.SetParent(building);o.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));return o;
        }
        [MenuItem("Atelier/Capture architectural study")]
        public static void CaptureStudy()
        {
            var cam=Camera.main;var rt=new RenderTexture(1600,900,24);var old=RenderTexture.active;
            cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
            Directory.CreateDirectory("Captures");File.WriteAllBytes(File.Exists(Main)?"Captures/Architecture_CameraRefined.png":"Captures/Architecture_CameraStudy.png",tex.EncodeToPNG());
            cam.targetTexture=null;RenderTexture.active=old;Object.DestroyImmediate(tex);rt.Release();Object.DestroyImmediate(rt);
        }
        public static void FirstStudy(){Assemble();CaptureStudy();}
    }
}
