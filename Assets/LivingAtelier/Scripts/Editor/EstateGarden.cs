using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Atelier.Authoring
{
    public static partial class ArchitectureRefinement
    {
        // Truncated corners let the enclosing walls turn behind planted groups.
        static readonly Vector2[] EstateBoundary = {
            new Vector2(-25,-44),new Vector2(33,-44),new Vector2(41,-36),new Vector2(41,15),
            new Vector2(33,23),new Vector2(-23,23),new Vector2(-30,16),new Vector2(-30,-39)
        };
        static readonly Vector2[] GardenRoute = {
            new Vector2(-1,-35.2f),new Vector2(9,-36.4f),new Vector2(21,-33.3f),new Vector2(31.8f,-28.9f),
            new Vector2(34.1f,-21),new Vector2(32.6f,-12),new Vector2(34,0),new Vector2(29,10),
            new Vector2(17,13.4f),new Vector2(7,16),new Vector2(-4,14.8f),new Vector2(-14.7f,11.3f),
            new Vector2(-18,4),new Vector2(-18.5f,-4.6f),new Vector2(-22.3f,-14),new Vector2(-21.2f,-23),
            new Vector2(-22,-29.3f),new Vector2(-16.5f,-34.6f),new Vector2(-9,-36.8f)
        };

        static Vector3 Site(Vector2 p,float y) => new Vector3(p.x,y,p.y);
        static Mesh Masonry(MeshDraft draft)
        {
            var mesh=draft.Build(true);
            var v=mesh.vertices;var normals=mesh.normals;var uv=new Vector2[v.Length];
            for(int k=0;k<v.Length;k++)
            {
                var n=normals[k];var p=v[k];
                var tangent=Vector3.Cross(Vector3.up,n).normalized;
                uv[k]=Mathf.Abs(n.y)>.64f?new Vector2(p.x,p.z)*.5f:new Vector2(Vector3.Dot(p,tangent),p.y)*.5f;
            }
            mesh.uv=uv;mesh.RecalculateTangents();return mesh;
        }

        static void EstateCourt(Transform root,Func<float,float,float> grade, Material oak,Material stone)
        {
            var rubble=SurfaceScan("Weathered garden masonry","old_stone_wall_02",new Color(.92f,.92f,.87f),1,.82f,.28f);
            var ashlar=Limestone("Garden dressed sandstone",new Color(.81f,.79f,.73f));
            var trim=Limestone("Garden cut limestone",new Color(.78f,.77f,.69f));
            var field=new MeshDraft();var piers=new MeshDraft();var moulding=new MeshDraft();var carving=new MeshDraft();
            void SquareCourse(Vector2 at,Vector2 dir,float low,float high,float halfA,float halfB,MeshDraft mesh)
            {
                var cross=new Vector2(-dir.y,dir.x);
                var p=new[]{at-dir*halfA-cross*halfB,at+dir*halfA-cross*halfB,at+dir*halfA+cross*halfB,at-dir*halfA+cross*halfB};
                for(int k=0;k<4;k++)mesh.Quad(Site(p[k],low),Site(p[k],high),Site(p[(k+1)%4],high),Site(p[(k+1)%4],low));
                mesh.Quad(Site(p[3],high),Site(p[2],high),Site(p[1],high),Site(p[0],high));
            }
            for(int i=0;i<EstateBoundary.Length;i++)
            {
                var a=EstateBoundary[i];var z=EstateBoundary[(i+1)%EstateBoundary.Length];
                var dir=(z-a).normalized;float length=Vector2.Distance(a,z);
                int spans=Mathf.Max(2,Mathf.RoundToInt(length/5.8f));
                // Each wall course is level. The terrain varies beneath its buried base.
                float crown=3.20f+(i==0?.16f:i==4?.08f:0);
                SquareCourse((a+z)/2,dir,-.94f,crown,length*.5f,.28f,field);
                SquareCourse((a+z)/2,dir,-.81f,.04f,length*.5f,.34f,piers);
                SquareCourse((a+z)/2,dir,crown-.10f,crown+.02f,length*.5f,.315f,moulding);
                int lids=Mathf.CeilToInt(length/1.12f);
                for(int n=0;n<lids;n++){
                    var first=a+dir*(n*length/lids+.004f);var last=a+dir*((n+1)*length/lids-.004f);
                    var normal=new Vector2(-dir.y,dir.x)*.374f;
                    var a1=Site(first-normal,crown+.056f);var b1=Site(last-normal,crown+.056f);
                    var a2=Site(first+normal,crown+.056f);var b2=Site(last+normal,crown+.056f);
                    var ridgeA=Site(first,crown+.14f);var ridgeB=Site(last,crown+.14f);
                    moulding.Quad(a1,ridgeA,ridgeB,b1);moulding.Quad(ridgeA,a2,b2,ridgeB);
                    SquareCourse((first+last)/2,dir,crown,crown+.057f,Vector2.Distance(first,last)*.5f,.374f,moulding);
                    moulding.Triangle(a1,a2,ridgeA);moulding.Triangle(b1,ridgeB,b2);
                }
                for(int n=0;n<spans;n++){
                    var p=Vector2.Lerp(a,z,n/(float)spans);
                    SquareCourse(p,dir,-.85f,.23f,.48f,.49f,piers);
                    const int pierBlocks=8;
                    for(int row=0;row<pierBlocks;row++){
                        float lo=Mathf.Lerp(.23f,crown+.25f,row/(float)pierBlocks);
                        float hi=Mathf.Lerp(.23f,crown+.25f,(row+1f)/pierBlocks);
                        SquareCourse(p,dir,lo+.002f,hi-.002f,.36f+(row%3)*.002f,.392f+(row%2)*.006f,piers);
                    }
                    SquareCourse(p,dir,crown+.13f,crown+.27f,.403f,.44f,moulding);
                    SquareCourse(p,dir,crown+.27f,crown+.40f,.472f,.49f,moulding);
                    SquareCourse(p,dir,crown+.40f,crown+.46f,.406f,.44f,moulding);
                }
            }
            // A sheltered stone seat terminates the view from the central doorway.
            const float south=-43.53f, spring=1.34f, radius=1.12f;
            for(int side=-1;side<=1;side+=2){
                SquareCourse(new Vector2(side*1.27f,south),Vector2.right,-.60f,spring,.15f,.33f,piers);
                SquareCourse(new Vector2(side*1.27f,south),Vector2.right,1.21f,1.35f,.20f,.39f,moulding);
            }
            for(int n=0;n<15;n++){
                float a=n*Mathf.PI/15+.006f,b=(n+1)*Mathf.PI/15-.006f;
                float outer=n==7?1.54f:1.43f,face=n==7?.041f:0;
                Vector3 Arch(float t,float r,float depth)=>new Vector3(Mathf.Cos(t)*r,spring+Mathf.Sin(t)*r,south+depth);
                var p=Arch(a,radius,.34f+face);var q=Arch(b,radius,.34f+face);
                var u=Arch(a,outer,.34f+face);var v=Arch(b,outer,.34f+face);
                var back=Vector3.back*.55f;
                carving.Quad(p,u,v,q);carving.Quad(q,p,p+back,q+back);carving.Quad(u,v,v+back,u+back);
                carving.Quad(p,u,u+back,p+back);carving.Quad(q,v,v+back,q+back);
            }
            // Two fluted campana urns mark the alcove. Their hollow mouths and rims read in oblique views.
            foreach(int side in new[]{-1,1}){
                var center=new Vector2(side*2.76f,-41.81f);float g=grade(center.x,center.y);
                SquareCourse(center,Vector2.right,g-.1f,g+.16f,.45f,.45f,moulding);
                SquareCourse(center,Vector2.right,g+.16f,g+.71f,.36f,.36f,piers);
                SquareCourse(center,Vector2.right,g+.71f,g+.81f,.425f,.425f,moulding);
                var profile=new[]{new Vector2(.26f,.80f),new Vector2(.28f,.86f),new Vector2(.18f,.90f),new Vector2(.12f,1),
                    new Vector2(.15f,1.09f),new Vector2(.28f,1.14f),new Vector2(.37f,1.28f),new Vector2(.39f,1.40f),
                    new Vector2(.43f,1.43f),new Vector2(.43f,1.48f),new Vector2(.37f,1.49f),new Vector2(.33f,1.40f),new Vector2(.10f,1.20f)};
                Vector3 Turn(Vector2 mark,int j){float t=2*Mathf.PI*j/96;
                    float r=mark.x+(mark.y>1.12f&&mark.y<1.42f?.015f*Mathf.Cos(24*t):0);
                    return Site(center+new Vector2(Mathf.Cos(t),Mathf.Sin(t))*r,g+mark.y);}
                for(int n=1;n<profile.Length;n++)for(int j=0;j<96;j++)
                    carving.Quad(Turn(profile[n-1],j),Turn(profile[n],j),Turn(profile[n],j+1),Turn(profile[n-1],j+1));
            }
            SquareCourse(new Vector2(0,south+.27f),Vector2.right,.013f,.15f,1.1f,.32f,moulding);
            foreach(float x in new[]{-.76f,.76f})SquareCourse(new Vector2(x,south+.25f),Vector2.right,-.65f,.033f,.17f,.25f,piers);
            Store(root,"Estate enclosing rubble walls",Masonry(field),rubble);
            Store(root,"Estate ashlar piers and plinths",Masonry(piers),ashlar);
            Store(root,"Estate limestone coping",Masonry(moulding),trim);
            Store(root,"Estate alcove and campana urns",Masonry(carving),trim);
            CourtWallFacing(root);
            EstatePaths(root,grade,trim);
            EstateTrees(root,grade);
            TrainedGardenVines(root);
            SculptureCourt(root,trim);
            GardenEvening(root,grade);
        }

        static void EstatePortal(Transform root,Material stone,Material bronze)
        {
            var portal=new GameObject("South oak portal").transform;portal.SetParent(root,false);
            const float z=-27.70f;
            var wood=new MeshDraft();var joinery=new MeshDraft();var metal=new MeshDraft();var cutstone=new MeshDraft();
            var fixture=new MeshDraft();
            void Vertical(MeshDraft m,float x,float y0,float y1,float depth,float wide,float thick){
                Section(m,new Vector3(x,y0,depth),new Vector3(x,y1,depth),wide,thick);
            }
            void Rail(MeshDraft m,float x0,float x1,float y,float depth,float thick,float high){
                Section(m,new Vector3(x0,y,depth),new Vector3(x1,y,depth),thick,high);
            }
            foreach(int sign in new[]{-1,1}){
                float c=sign*.553f;
                Vertical(wood,c,-.006f,2.48f,z,1.092f,.078f);
                foreach(float face in new[]{-.048f,.048f})
                {
                    float f=z+face;
                    foreach(float off in new[]{-.471f,.471f})Vertical(joinery,c+off,.013f,2.47f,f,.149f,.027f);
                    foreach(var rail in new[]{new Vector2(.14f,.28f),new Vector2(.86f,.135f),new Vector2(2.39f,.16f)})
                        Rail(joinery,c-.42f,c+.42f,rail.x,f,.029f,rail.y);
                    foreach(var band in new[]{new Vector2(.27f,.80f),new Vector2(.93f,2.32f)}){
                        foreach(float off in new[]{-.39f,.39f})Vertical(joinery,c+off,band.x,band.y,f+face*.3f,.027f,.027f);
                        foreach(float y in new[]{band.x,band.y})Rail(joinery,c-.399f,c+.399f,y,f+face*.3f,.031f,.028f);
                    }
                    float handle=sign*.19f;
                    Vertical(metal,handle,.91f,1.21f,f+face*1.7f,.027f,.033f);
                    foreach(float y in new[]{.927f,1.193f})
                        Section(metal,new Vector3(handle,y,f),new Vector3(handle,y,f+face*1.79f),.034f,.034f);
                }
                Vertical(cutstone,sign*1.219f,-.17f,2.58f,z,.216f,.54f);
                Vertical(cutstone,sign*1.219f,-.17f,.20f,z,.268f,.59f);
                Vertical(cutstone,sign*1.219f,2.44f,2.59f,z,.273f,.59f);
                Vertical(metal,sign*1.107f,-.03f,2.49f,z,.031f,.135f);
            }
            Rail(cutstone,-1.36f,1.36f,2.64f,z,.57f,.19f);
            Rail(cutstone,-1.42f,1.42f,2.767f,z,.65f,.083f);
            Rail(cutstone,-1.38f,1.38f,-.055f,z,.83f,.093f);
            const float lampZ=z-.39f;
            Section(fixture,new Vector3(0,2.67f,z-.22f), new Vector3(0,2.67f,lampZ),.083f,.045f);
            Rail(fixture,-.235f,.235f,2.65f,lampZ,.09f,.066f);
            Store(portal,"Garden entrance oak panels",wood.Build(true),SurfaceScan("Estate dark oak panels","oak_veneer_01",new Color(.54f,.48f,.40f),1.4f,.27f,.57f));
            Store(portal,"Garden entrance raised oak rails",joinery.Build(true),SurfaceScan("Estate oiled oak rails","oak_veneer_01",new Color(.68f,.59f,.47f),1.6f,.23f,.54f));
            Store(portal,"Garden entrance bronze pulls",metal.Build(true),bronze);
            Store(portal,"Garden entrance limestone surround",cutstone.Build(true),stone);
            Store(portal,"Garden entrance central lamp",fixture.Build(true),bronze);
            var light=new GameObject("南门中央檐灯").AddComponent<Light>();
            light.transform.SetParent(portal,false);light.transform.position=new Vector3(0,2.61f,lampZ-.02f);
            light.transform.rotation=Quaternion.LookRotation(new Vector3(0,-1,-.27f));light.type=LightType.Spot;
            light.spotAngle=104;light.innerSpotAngle=68;light.color=new Color(1,.81f,.60f);light.range=5.3f;light.intensity=1.6f;
        }

        static void EstatePaths(Transform root,Func<float,float,float> grade,Material edgeStone)
        {
            var gravel=new MeshDraft();var blocks=new MeshDraft();
            Vector3 On(Vector2 p,float up)=>Site(p,grade(p.x,p.y)+up);
            int count=GardenRoute.Length;
            Vector2 Spline(int n,float t){
                var a=GardenRoute[(n+count-1)%count];var b=GardenRoute[n];var c=GardenRoute[(n+1)%count];var d=GardenRoute[(n+2)%count];
                return .5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t);
            }
            var ribbon=new List<Vector2>();var widths=new List<float>();
            for(int n=0;n<count;n++){
                int steps=Mathf.CeilToInt(Vector2.Distance(GardenRoute[n],GardenRoute[(n+1)%count])/.47f);
                for(int k=0;k<steps;k++){float t=k/(float)steps;ribbon.Add(Spline(n,t));
                    widths.Add(1.02f+.11f*Mathf.Sin((n+t)*1.29f)+.30f*Mathf.Max(0,Mathf.Cos((n+t)*2*Mathf.PI/count)));}
            }
            void DrawRibbon(IList<Vector2> p,IList<float> w,bool closed,bool kerb,float height)
            {
                int m=p.Count;
                Vector2 Edge(int i,int sign){
                    var before=p[i==0?(closed?m-1:0):i-1];var after=p[i==m-1?(closed?0:m-1):i+1];
                    var dir=(after-before).normalized;return p[i]+new Vector2(-dir.y,dir.x)*(w[i]*sign);
                }
                for(int i=0;i<(closed?m:m-1);i++){
                    int j=(i+1)%m;
                    gravel.Quad(On(Edge(i,-1),height),On(Edge(i,1),height),On(Edge(j,1),height),On(Edge(j,-1),height));
                    if(!kerb)continue;
                    if(!closed){
                        bool crossing=false;
                        for(int node=0;node<ribbon.Count;node++){
                            float clear=widths[node]+.13f;
                            if((ribbon[node]-(p[i]+p[j])*.5f).sqrMagnitude<clear*clear){crossing=true;break;}
                        }
                        if(crossing)continue;
                    }
                    foreach(int sign in new[]{-1,1}){
                        var a=Edge(i,sign);var b=Edge(j,sign);var d=(b-a).normalized;
                        if(closed&&Mathf.Abs((a.x+b.x)/2+1)<1.5f&&(a.y+b.y)/2< -33&&(a.y+b.y)/2> -38)continue;
                        var e=new Vector2(-d.y,d.x)*.06f; a+=d*.009f;b-=d*.009f;
                        var al=On(a-e,height+.013f);var ar=On(a+e,height+.013f);
                        var bl=On(b-e,height+.013f);var br=On(b+e,height+.013f);
                        blocks.Quad(al,ar,br,bl);blocks.Quad(ar,br,br+Vector3.down*.075f,ar+Vector3.down*.075f);
                        blocks.Quad(al,bl,bl+Vector3.down*.075f,al+Vector3.down*.075f);
                    }
                }
            }
            DrawRibbon(ribbon,widths,true,true,.048f);
            var link=new List<Vector2>();var spread=new List<float>();
            for(int n=0;n<=36;n++){float t=Mathf.Lerp((30.82f-29.77f)/12.65f,1f,n/36f);link.Add(new Vector2(-Mathf.SmoothStep(0,1,Mathf.Min(1,t*1.72f))+.98f*Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.58f)*2.38f)),-29.77f-t*12.65f));
                spread.Add(1.04f+.56f*Mathf.Pow(t,4));}
            DrawRibbon(link,spread,false,true,.059f);
            // One PBR material covers the winding circuit and the spur to the south door.
            // A two-metre repeat contains 192 rounded river cobbles, with roughly 12 stones along its long-grain axis.
            var pebbles=SurfaceScan("Graphite river pebbles","tumbled_basalt",Color.white,1f,.84f,.94f);
            const string maps=AssetRoot+"ArchitecturalFinishes/tumbled_basalt";
            var heightImport=(TextureImporter)AssetImporter.GetAtPath(maps+" height.jpg");
            if(heightImport.sRGBTexture || heightImport.anisoLevel!=8){
                heightImport.sRGBTexture=false;heightImport.anisoLevel=8;heightImport.SaveAndReimport();
            }
            pebbles.SetTexture("_ParallaxMap",AssetDatabase.LoadAssetAtPath<Texture2D>(maps+" height.jpg"));
            pebbles.SetFloat("_Parallax",.014f);pebbles.EnableKeyword("_PARALLAXMAP");
            pebbles.SetTexture("_OcclusionMap",pebbles.GetTexture("_MetallicGlossMap"));
            pebbles.SetFloat("_OcclusionStrength",.67f);pebbles.EnableKeyword("_OCCLUSIONMAP");
            EditorUtility.SetDirty(pebbles);
            Store(root,"Estate winding gravel circuit",Masonry(gravel),pebbles);
            Store(root,"Estate hand laid sett edges",Masonry(blocks),edgeStone);
        }

        static void TrainedGardenVines(Transform root)
        {
            var stems=new MeshDraft();var leaves=new[]{new MeshDraft(),new MeshDraft()};
            var random=new System.Random(7129);
            float Jitter(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
            for(int i=0;i<EstateBoundary.Length;i++)
            {
                var a=EstateBoundary[i];var b=EstateBoundary[(i+1)%EstateBoundary.Length];
                var d=(b-a).normalized;var inward=new Vector2(-d.y,d.x);
                var across=Site(d,0);var normal=Site(inward,0);
                int sections=Mathf.RoundToInt(Vector2.Distance(a,b)/9f);
                for(int k=0;k<sections;k++)
                {
                    // Three established vines grow in sheltered corners. The wall remains legible between them.
                    if(!((i==0&&k==0)||(i==2&&k==sections-2)||(i==6&&k==sections-1)))continue;
                    var center=Vector2.Lerp(a,b,(k+.58f)/sections);
                    if(i==0&&Mathf.Abs(center.x)<3.8f)continue;
                    var foot=Site(center+inward*.40f,-.31f);
                    for(int fan=-2;fan<=2;fan++){
                        float width=fan*.70f+Jitter(-.12f,.12f), height=Jitter(1.65f,2.86f)-.15f*Mathf.Abs(fan);
                        var previous=foot;
                        for(int step=1;step<=16;step++){
                            float t=step/16f;
                            var tip=foot+across*(width*t+.09f*Mathf.Sin(t*8+k))+
                                Vector3.up*height*(t+.09f*Mathf.Sin(t*Mathf.PI))+normal*(.04f+.033f*Mathf.Sin(6*t));
                            Section(stems,previous,tip,.012f+.018f*(1-t),.015f);previous=tip;
                            if(step<3)continue;
                            for(int side=-1;side<=1;side+=2){
                                var twig=tip+across*(side*Jitter(.12f,.34f))+Vector3.up*Jitter(.03f,.22f)+normal*.026f;
                                Section(stems,tip,twig,.009f,.009f);
                                for(int n=0;n<4;n++){
                                    float u=(n+.3f)/4f;
                                    var at=Vector3.Lerp(tip,twig,u)+Vector3.up*Jitter(-.055f,.055f);
                                    var mid=at+normal*.024f;
                                    var ex=across*Jitter(.051f,.090f);var ey=Vector3.up*Jitter(.064f,.108f)+across*Jitter(-.05f,.05f);
                                    var outline=new[]{at+ey*.53f,at+ex,at+ex*.53f-ey*.12f,at+ex*.66f-ey*.62f,
                                        at+ex*.25f-ey*.49f,at-ey,at-ex*.36f-ey*.46f,at-ex*.73f-ey*.58f,at-ex*.54f-ey*.12f,at-ex};
                                    var leaf=leaves[random.Next(2)];
                                    for(int j=0;j<outline.Length;j++)leaf.Triangle(mid,outline[j],outline[(j+1)%outline.Length]);
                                }
                            }
                        }
                    }
                }
            }
            Store(root,"Estate espalier stems",stems.Build(),Finish("Garden vine bark","Bark",new Color(.38f,.35f,.26f),.2f));
            Store(root,"Estate climber old leaves",leaves[0].Build(true),Finish("Garden vine deep green","BotLeaf",new Color(.29f,.40f,.21f),.32f));
            Store(root,"Estate climber new leaves",leaves[1].Build(true),Finish("Garden vine sage green","BotLeaf",new Color(.43f,.50f,.28f),.32f));
        }

        static void GardenEvening(Transform root,Func<float,float,float> grade)
        {
            var lights=new List<Light>();var fittings=new MeshDraft();
            var illumination=new[]{
                new[]{new Vector3(4.26f,-.05f,-30.72f),new Vector3(5.38f,1.12f,-32.51f)},
                new[]{new Vector3(-2.6f,-.04f,-40.8f),new Vector3(-.3f,1.5f,-43.6f)},
                new[]{new Vector3(2.7f,-.02f,-41.3f),new Vector3(2.8f,.9f,-42.5f)},
                new[]{new Vector3(-25.2f,-.02f,-18.7f),new Vector3(-26,3.7f,-21.7f)},
                new[]{new Vector3(-25f,.01f,1.3f),new Vector3(-24,3.25f,-2)},
                new[]{new Vector3(34f,-.03f,-20.8f),new Vector3(36.2f,3.5f,-22)},
                new[]{new Vector3(-13.5f,-.02f,16.5f),new Vector3(-15,4.25f,17.8f)}};
            foreach(var pair in illumination){
                var p=pair[0];p.y=grade(p.x,p.z)+.026f;var dir=(pair[1]-p).normalized;
                var light=new GameObject("庭院埋地投光").AddComponent<Light>();light.transform.SetParent(root,false);
                light.transform.SetPositionAndRotation(p,Quaternion.LookRotation(dir));light.type=LightType.Spot;
                light.color=new Color(1,.84f,.61f);light.range=8.4f;light.spotAngle=63;light.innerSpotAngle=36;light.intensity=4.3f;
                lights.Add(light);
                for(int k=0;k<20;k++){
                    float a=k*Mathf.PI*.1f,b=(k+1)*Mathf.PI*.1f;
                    var r1=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var r2=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
                    var rim=p-Vector3.up*.01f;
                    fittings.Quad(rim+r1*.058f,rim+r2*.058f,rim+r2*.084f,rim+r1*.084f);
                }
            }
            Store(root,"Garden recessed fittings",fittings.Build(),Finish("Garden aged bronze","Metal",new Color(.28f,.26f,.19f),.35f));
            root.GetComponent<Atelier.PavilionDaylight>().gardenAccents=lights.ToArray();
        }

        static void EstateTrees(Transform root,Func<float,float,float> grade)
        {
            const string path=AssetRoot+"Woodland/Garden tree";
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path+".fbx");
            var forms=prefab.GetComponentsInChildren<MeshFilter>();
            var bounds=forms[0].GetComponent<Renderer>().bounds;
            foreach(var f in forms)bounds.Encapsulate(f.GetComponent<Renderer>().bounds);
            var anchor=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            var trees=new GameObject("Estate specimen trees").transform;trees.SetParent(root,false);
            var sites=new[]{new Vector3(-21,5.4f,-38.2f),new Vector3(13.8f,6.8f,-39.4f),new Vector3(-25.5f,6.7f,-21.7f),
                new Vector3(-24,5.8f,-2),new Vector3(-15,7.4f,17.8f),new Vector3(9.8f,6.1f,19.3f),new Vector3(36.8f,6.3f,8.5f),
                new Vector3(36.2f,6.4f,-22),new Vector3(25.3f,5.9f,-36.3f)};
            int index=0;
            foreach(var site in sites){
                var group=new GameObject("Garden tree").transform;group.SetParent(trees,false);
                group.position=new Vector3(site.x,grade(site.x,site.z)-.025f,site.z);group.rotation=Quaternion.Euler(0,index++*137.5f,0);
                group.localScale=Vector3.one*(site.y/bounds.size.y);
                foreach(var f in forms){
                    var o=new GameObject(f.name);o.layer=2;o.transform.SetParent(group,false);
                    var tx=f.transform.localToWorldMatrix;o.transform.localPosition=tx.MultiplyPoint3x4(Vector3.zero)-anchor;
                    o.transform.localRotation=tx.rotation;o.transform.localScale=tx.lossyScale;
                    o.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;
                    string key=f.name.ToLowerInvariant().Contains("leaves")?"leaves":f.name.ToLowerInvariant().Contains("branches")?"branches":"trunk";
                    string matPath=path+" "+key+".mat";
                    var m=AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if(!m){m=new Material(Shader.Find("Atelier/Forest understory"));AssetDatabase.CreateAsset(m,matPath);}
                    m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path+" "+key+".jpg"));
                    m.SetTexture("_Cutout",key=="leaves"?AssetDatabase.LoadAssetAtPath<Texture2D>(path+" mask.jpg"):Texture2D.whiteTexture);
                    m.enableInstancing=true;EditorUtility.SetDirty(m);o.AddComponent<MeshRenderer>().sharedMaterial=m;
                }
            }
        }
    }
}
