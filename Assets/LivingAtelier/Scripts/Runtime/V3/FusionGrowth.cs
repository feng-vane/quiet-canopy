using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Atelier.V2
{
    public enum FusionForm { None, Trellis, Lamp, Seam, Washstand }

    [Serializable] public sealed class FusionLayout
    {
        public float[] seamX,seamZ,seamHalf;
        public VineRoute[] routes;
    }
    [Serializable] public sealed class VineRoute
    {
        public int parent,junction,stock;
        public float begin,end;public Vector3[] points;public float[] flowers;
        [NonSerialized] public float[] distances;
        public void Measure()
        {
            distances=new float[points.Length];
            for(int i=1;i<points.Length;i++)distances[i]=distances[i-1]+Vector3.Distance(points[i-1],points[i]);
        }
        public float Length=>distances[distances.Length-1];
        public Vector3 At(float along,int seed)
        {
            along=Mathf.Clamp(along,0,Length);int i=1;while(i<distances.Length-1&&along>distances[i])i++;
            var d=(points[i]-points[i-1]).normalized;var side=Vector3.Cross(d,Vector3.forward).normalized;
            float t=Mathf.InverseLerp(distances[i-1],distances[i],along);float angle=along*26+seed*1.73f;
            return Vector3.Lerp(points[i-1],points[i],t)+.009f*(side*Mathf.Sin(angle)+Vector3.forward*Mathf.Cos(angle));
        }
    }

    public sealed class FusionGrowth : MonoBehaviour
    {
        public FusionForm form;
        public TextAsset pattern;
        public Material[] foliageMaterials;
        public Material waterMaterial;
        public Vector3 soilLocal;
        FusionLayout layout;
        Mesh mesh;
        Transform foliageNode;
        BoxCollider foliageHit;
        readonly List<Vector3> vertices=new List<Vector3>(12000);
        List<int>[] faces;
        float[] vineTips;
        float fraction=-1;
        Light lightHead;
        FusionLampShadow shadow;
        LineRenderer tap;
        Renderer canopy;
        MaterialPropertyBlock season;
        public Mesh Foliage=>mesh;
        public float Fraction=>fraction;
        public float VisibleVineLength(int route)=>vineTips[route];
        public Light LightHead=>lightHead;
        public bool TapRunning=>tap&&tap.enabled;

        public void SetLive(bool lampOn=true)
        {
            if(foliageNode&&!foliageHit)
            {
                foliageHit=foliageNode.gameObject.AddComponent<BoxCollider>();foliageHit.center=mesh.bounds.center;
                foliageHit.size=mesh.bounds.size+Vector3.one*.012f;
            }
            if(form==FusionForm.Lamp)
            {
                if(!lightHead)
                {
                    lightHead=new GameObject("偏置灯头 · 叶面与桌面照明").AddComponent<Light>();
                    lightHead.transform.SetParent(transform,false);lightHead.transform.localPosition=new Vector3(0,1.509f,0);
                    lightHead.transform.localRotation=Quaternion.LookRotation(new Vector3(.035f,-1,-.10f),Vector3.forward);
                    lightHead.type=LightType.Spot;lightHead.spotAngle=79;lightHead.innerSpotAngle=53;
                    lightHead.range=4.4f;lightHead.intensity=4.3f;lightHead.color=new Color(1,.91f,.76f);
                    lightHead.shadows=LightShadows.Soft;lightHead.shadowStrength=.58f;lightHead.shadowBias=.018f;
                    shadow=lightHead.gameObject.AddComponent<FusionLampShadow>();
                    if(mesh)shadow.UpdateLeaves(lightHead,vertices,faces,transform);
                }
                lightHead.enabled=lampOn;
            }
            if(form==FusionForm.Washstand)
            {
                if(!tap){tap=new GameObject("水龙头 · 盆内落水").AddComponent<LineRenderer>();tap.transform.SetParent(transform,false);
                    tap.useWorldSpace=false;tap.positionCount=2;tap.startWidth=.011f;tap.endWidth=.009f;tap.sharedMaterial=waterMaterial;
                    tap.SetPosition(0,V(-.175f,1.077f,-.021f));tap.SetPosition(1,V(-.175f,.652f,-.021f));}
                tap.enabled=lampOn;
            }
        }
        public void Present(float age)
        {
            age=Mathf.Clamp01(age);if(mesh&&Mathf.Abs(age-fraction)<.0001f&&(age!=1f||fraction==1f))return;
            if(!mesh)
            {
                layout=JsonUtility.FromJson<FusionLayout>(pattern.text);
                foreach(var route in layout.routes)route.Measure();
                vineTips=new float[layout.routes.Length];faces=new List<int>[foliageMaterials.Length];
                for(int i=0;i<faces.Length;i++)faces[i]=new List<int>();
                var foliage=new GameObject("活体植冠");foliage.transform.SetParent(transform,false);foliage.layer=gameObject.layer;
                foliageNode=foliage.transform;
                mesh=new Mesh{name=form+" · 连续生长"};mesh.indexFormat=IndexFormat.UInt32;mesh.MarkDynamic();
                foliage.AddComponent<MeshFilter>().sharedMesh=mesh;
                canopy=foliage.AddComponent<MeshRenderer>();canopy.sharedMaterials=foliageMaterials;
            }
            fraction=age;vertices.Clear();foreach(var indices in faces)indices.Clear();
            switch(form){case FusionForm.Trellis:Trellis(age);break;case FusionForm.Lamp:Lamp(age);break;
                case FusionForm.Seam:Seam(age);break;case FusionForm.Washstand:WashFern(age);break;}
            mesh.Clear();mesh.SetVertices(vertices);mesh.subMeshCount=faces.Length;
            for(int i=0;i<faces.Length;i++)mesh.SetTriangles(faces[i],i,false);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            if(form==FusionForm.Lamp)
            {
                if(season==null)season=new MaterialPropertyBlock();
                for(int k=0;k<3;k++){season.SetColor("_BaseColor",Color.Lerp(springFan[k],fallFan[k],Phase(age,.26f,.85f)));canopy.SetPropertyBlock(season,k+1);}
            }
            if(foliageHit){foliageHit.center=mesh.bounds.center;foliageHit.size=mesh.bounds.size+Vector3.one*.012f;}
            if(shadow)shadow.UpdateLeaves(lightHead,vertices,faces,transform);
        }
        void OnDestroy(){if(mesh){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}}
        static float Phase(float age,float start,float end)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,age));
        static float Noise(int n)=>Mathf.Repeat(Mathf.Sin(n*17.31f+.72f)*4187.8f,1);
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static readonly Color[] springFan={new Color(.42f,.56f,.27f),new Color(.56f,.64f,.31f),new Color(.67f,.70f,.36f)};
        static readonly Color[] fallFan={new Color(.76f,.44f,.055f),new Color(.96f,.66f,.095f),new Color(1f,.81f,.24f)};
        void Quad(int slot,int a,int b,int c,int d)
        {var f=faces[slot];f.Add(a);f.Add(b);f.Add(c);f.Add(a);f.Add(c);f.Add(d);}
        void Twig(Vector3 a,Vector3 b,float ra,float rb,int slot=0)
        {
            Vector3 axis=b-a;if(axis.sqrMagnitude<.0000001f)return;
            Vector3 u=Vector3.Cross(axis,Mathf.Abs(axis.normalized.y)>.86f?Vector3.right:Vector3.up).normalized;
            Vector3 v=Vector3.Cross(axis.normalized,u);int first=vertices.Count;
            for(int i=0;i<5;i++){float f=i*2*Mathf.PI/5;Vector3 n=u*Mathf.Cos(f)+v*Mathf.Sin(f);
                vertices.Add(a+ra*n);vertices.Add(b+rb*n);}
            for(int i=0;i<5;i++){int j=(i+1)%5;Quad(slot,first+i*2,first+j*2,first+j*2+1,first+i*2+1);}
        }
        void Leaflet(Vector3 root,Vector3 reach,float width,float open,int slot)
        {
            if(open<.006f)return;
            var side=Vector3.Cross(reach,Vector3.back).normalized;
            side=Quaternion.AngleAxis(26*Mathf.Sin(root.y*9+root.x*13.7f),reach.normalized)*side;
            float len=.28f+.72f*open;int start=vertices.Count;
            for(int j=0;j<=6;j++){
                float t=j/6f,w=width*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*Mathf.PI)),.80f)*(.18f+.82f*open);
                Vector3 p=root+reach*(len*t)+Vector3.back*(.014f*Mathf.Sin(Mathf.PI*t));
                vertices.Add(p-side*w);vertices.Add(p+Vector3.back*w*.18f);vertices.Add(p+side*w);}
            for(int j=0;j<6;j++){int p=start+j*3;Quad(slot,p,p+1,p+4,p+3);Quad(slot,p+1,p+2,p+5,p+4);}
        }
        void ClematisFlower(Vector3 center,float size,float open,int stock,int seed)
        {
            if(open<.003f)return;
            Vector3 normal=V(.32f*Mathf.Sin(seed*2.4f),.23f+.15f*Noise(seed+1),-1).normalized;
            Vector3 right=Vector3.Cross(Vector3.up,normal).normalized,up=Vector3.Cross(normal,right).normalized;
            int count=5+(seed%3);float head=size*(.30f+.70f*open),spin=Noise(seed+4)*2*Mathf.PI;
            for(int k=0;k<count;k++)
            {
                float a=spin+k*2*Mathf.PI/count;Vector3 u=right*Mathf.Cos(a)+up*Mathf.Sin(a);
                Vector3 v=right*(-Mathf.Sin(a))+up*Mathf.Cos(a);int start=vertices.Count;
                for(int j=0;j<=6;j++){
                    float t=j/6f;float w=Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*t)),.64f)*head*(.34f+.08f*Noise(seed+k));
                    var mid=center+u*t*head*(.18f+.82f*open)+normal*(head*((1-open)*t*.91f+.17f*Mathf.Sin(t*Mathf.PI)));
                    vertices.Add(mid-v*w+normal*w*.32f);vertices.Add(mid+normal*.002f);
                    vertices.Add(mid+v*w+normal*w*.26f);}
                for(int j=0;j<6;j++){int p=start+j*3;Quad(4+stock,p,p+1,p+4,p+3);Quad(4+stock,p+1,p+2,p+5,p+4);}
            }
            for(int i=0;i<9;i++){
                float t=i*2*Mathf.PI/9;Vector3 end=center+(up*Mathf.Sin(t)+right*Mathf.Cos(t))*head*.15f+normal*head*.22f;
                Twig(center,end,.0015f,.0026f,7);}
        }
        void Blade(Vector3 root,Vector3 reach,Vector3 side, float width,float open,int slot,int style=0)
        {
            if(open<.003f||reach.sqrMagnitude<.00001f)return;
            int first=vertices.Count;Vector3 spine=reach.normalized;
            side=Vector3.ProjectOnPlane(side,spine).normalized;Vector3 normal=Vector3.Cross(side,spine).normalized;
            if(normal.z>0)normal=-normal;
            const int rings=9;
            for(int k=0;k<=rings;k++)
            {
                float t=k/(float)rings;float envelope=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*Mathf.PI)),style==0?.72f:.63f);
                if(style==0)envelope*=1+.26f*Mathf.Sin(3.7f*Mathf.PI*t)*Mathf.Exp(-2*t);
                if(style==1)envelope*=1-.16f*Mathf.Pow(Mathf.Max(0,Mathf.Cos(7*Mathf.PI*t+.8f)),12);
                Vector3 center=root+reach*t*(.34f+.66f*open)+normal*(Mathf.Sin(t*Mathf.PI)*width*.25f)
                    +Vector3.down*(t*t*width*.33f);
                for(int j=-2;j<=2;j++)
                {
                    float u=j*.5f;float w=width*envelope;
                    vertices.Add(center+side*(u*w*(.08f+.92f*open))+normal*(w*(Mathf.Abs(u)*(.65f*(1-open)+.10f)-u*u*.15f)));
                }
            }
            for(int k=0;k<rings;k++)for(int j=0;j<4;j++){int p=first+k*5+j;Quad(slot,p,p+5,p+6,p+1);}
            if(style==1)
            {
                int ridge=first+2;
                for(int k=1;k<=rings;k++){var n=vertices[ridge+k*5]+normal*.0018f;
                    Twig(vertices[ridge+(k-1)*5]+normal*.0018f,n,.0035f*open,.0017f*open,3);
                    if(k>=2&&k<=7&&k%2==0)for(int s=-1;s<=1;s+=2)
                        Twig(n,Vector3.Lerp(vertices[ridge+(k+1)*5+s*2],n,.19f)+normal*.0016f,.0011f,.0005f,3);}
            }
        }
        void Trellis(float a)
        {
            for(int n=0;n<layout.routes.Length;n++)
            {
                var route=layout.routes[n];float reach=route.Length*Phase(a,route.begin,route.end);
                if(route.parent<0)reach=Mathf.Max(.078f+.020f*Noise(n+1),reach);
                if(route.parent>=0)
                {
                    var parent=layout.routes[route.parent];float junction=parent.distances[route.junction];
                    reach=Mathf.Min(reach,Mathf.Max(0,vineTips[route.parent]-junction)*4.5f);
                }
                vineTips[n]=reach;if(reach<.001f)continue;
                Vector3 prev=route.At(0,n);
                if(route.parent>=0)Twig(layout.routes[route.parent].At(layout.routes[route.parent].distances[route.junction],route.parent),prev,.005f,.004f);
                for(float t=0;t<reach;t+=.044f){
                    float end=Mathf.Min(reach,t+.044f);Vector3 next=route.At(end,n);
                    Twig(prev,next,route.parent<0?.0071f:.0047f,.0035f);prev=next;}
                float node=.012f+.027f*Noise(n+9);
                for(int j=0;node<reach;j++)
                {
                    float open=Phase(reach,node+.014f,node+.126f);var joint=route.At(node,n);
                    int key=n*153+j*11;float angle=(Noise(key+3)*2.9f+.26f*j+n*.9f)*Mathf.PI;
                    for(int side=0;side<2;side++)
                    {
                        float theta=angle+side*(2.5f+.43f*Noise(key+side));
                        Vector3 direction=V(Mathf.Cos(theta),Mathf.Sin(theta)*.86f,-.32f).normalized;
                        var fork=joint+(direction*.082f+Vector3.back*(.028f+.045f*Noise(key+2)))*open;
                        Twig(joint,fork,.0031f,.0019f);
                        for(int l=-1;l<=1;l++)
                        {
                            Vector3 spread=Quaternion.AngleAxis(l*(39+13*Noise(key+l+1)),Vector3.forward)*direction;
                            float len=(l==0?.157f:.123f)+.043f*Noise(key+4*l+1);
                            float unfold=open*(.92f+.08f*Noise(key+l));
                            Leaflet(fork,spread*len,.045f+.019f*Noise(key+l+7),unfold,unfold<.62f?3:1+(Noise(key+l+2)>.44f?1:0));
                        }
                    }
                    node+=.055f+.053f*Noise(key+8);
                }
                for(int group=0;group<route.flowers.Length;group++)
                {
                    float zone=route.flowers[group]*route.Length;
                    int seed=13*n+group*47,count=2+(int)(Noise(seed+6)*3);
                    for(int k=0;k<count;k++)
                    {
                        float nodeAt=Mathf.Clamp(zone+(k-(count-1)*.5f)*.094f,0,route.Length-.014f);
                        float flower=Phase(a,.55f+.26f*Noise(seed+k*5),.83f+.15f*Noise(seed+k+2))*Phase(reach,nodeAt+.005f,nodeAt+.13f);
                        if(flower<.003f)continue;
                        var root=route.At(nodeAt,n);float angle=Noise(seed+k+9)*Mathf.PI*2;
                        Vector3 center=root+V(.11f*Mathf.Cos(angle),.075f*Mathf.Sin(angle),-.135f-.048f*Noise(seed+k));
                        var elbow=Vector3.Lerp(root,center,.48f)+Vector3.up*.021f;
                        Twig(root,elbow,.0033f,.0024f);Twig(elbow,center,.0024f,.0018f);
                        ClematisFlower(center,.055f+.029f*Noise(seed+k+15),flower,route.stock,seed+k);
                    }
                }
            }
        }
        void GinkgoFan(Vector3 at,Vector3 up,float size,float unfold,int shade)
        {
            if(unfold<.006f)return;
            Vector3 side=Vector3.Cross(up,Vector3.back).normalized;int first=vertices.Count;
            vertices.Add(at);size*=.22f+.78f*unfold;
            for(int k=0;k<=14;k++){
                float u=(k-7)/7f,angle=u*(.33f+.77f*unfold),r=size*(1-.22f*Mathf.Exp(-u*u*26)+.035f*Mathf.Cos(u*14));
                vertices.Add(at+(up*Mathf.Cos(angle)+side*Mathf.Sin(angle))*r+Vector3.back*(r*(1-u*u)*.10f));
                if(k>0){faces[shade].Add(first);faces[shade].Add(first+k);faces[shade].Add(first+k+1);}}
            for(int k=3;k<=12;k+=3){var tip=vertices[first+1+k];Twig(at+Vector3.back*.0012f,Vector3.Lerp(at,tip,.86f)+Vector3.back*.0012f,.0009f,.00035f,4);}
        }
        void Lamp(float a)
        {
            float top=.286f+.87f*Phase(a,-.04f,.86f);
            Vector3 Trunk(float h){float t=(h-.182f)/.98f;return V(-.025f+.058f*Mathf.Sin(t*3.2f),h,.025f+.036f*t);}
            Vector3 prev=Trunk(.182f);
            for(int i=1;i<=18&&prev.y<top;i++){float h=Mathf.Min(top,.182f+.060f*i);var p=Trunk(h);
                Twig(prev,p,Mathf.Lerp(.021f,.004f,(prev.y-.182f)/.98f),Mathf.Lerp(.02f,.003f,(h-.182f)/.98f));prev=p;}
            for(int i=0;i<11;i++)
            {
                float y=.225f+.075f*i,phase=Phase(top,y+.005f,y+.19f);if(phase<=0)continue;
                float s=i%2==0?-1:1,depth=(i%3==0?-.18f:i%3==1?.17f:-.085f);
                var origin=Trunk(y);float span=.15f+.20f*Mathf.Sin((i+1)*Mathf.PI/13);
                Vector3 Branch(float t)=>origin+V(s*span*t,.02f*t+.12f*t*t,depth*t);
                for(int j=0;j<6;j++){
                    float t=j/6f;if(t>=phase)break;float end=Mathf.Min(phase,(j+1)/6f);Twig(Branch(t),Branch(end),.0065f*(1-t)+.002f,.005f*(1-end)+.0015f);
                    float open=Phase(phase,t+.015f,t+.25f);
                    for(int k=0;k<2;k++){
                        float d=k==0?-1:1;var pet=Branch(t)+V(d*.015f,.014f,-.027f)*open;
                        Twig(Branch(t),pet,.002f,.0014f);
                        var up=V(d*(.30f+.40f*Noise(i+j+k)),.68f+.21f*Noise(i+2*k),-.20f).normalized;
                        GinkgoFan(pet,up,.056f+.030f*Noise(i*4+j+k),open,1+(i+j+k)%3);}
                }
            }
        }
        float SeamAt(float x)
        {
            for(int i=1;i<layout.seamX.Length;i++)if(x<=layout.seamX[i])
                return Mathf.Lerp(layout.seamZ[i-1],layout.seamZ[i],Mathf.InverseLerp(layout.seamX[i-1],layout.seamX[i],x));
            return layout.seamZ[layout.seamZ.Length-1];
        }
        void Cushion(Vector3 root,float radius,float height,int slot,int seed)
        {
            int start=vertices.Count;
            for(int k=0;k<4;k++)for(int j=0;j<8;j++){
                float t=k/3f*Mathf.PI*.5f,v=j*Mathf.PI/4;
                float irregular=.85f+.25f*Noise(seed+j);
                vertices.Add(root+V(Mathf.Cos(t)*Mathf.Cos(v)*radius*irregular,Mathf.Sin(t)*height*(.84f+.22f*Noise(seed+j+k)),Mathf.Cos(t)*Mathf.Sin(v)*radius*.72f));}
            for(int k=0;k<3;k++)for(int j=0;j<8;j++)
            {int p=start+k*8+j,q=start+k*8+(j+1)%8;Quad(slot,p,p+8,q+8,q);}
        }
        void Seam(float a)
        {
            for(int i=0;i<83;i++)
            {
                float x=Mathf.Lerp(-.865f,.865f,(i+.36f*(Noise(i+4)-.5f))/82f);
                float delay=Mathf.Min(Mathf.Abs(x+.53f)*.91f,Mathf.Abs(x-.51f)*1.05f+.26f);
                float f=Phase(a,delay-.11f,delay+.22f);bool founder=i==16;
                if(founder)f=Mathf.Max(.58f,f);if(f<=0)continue;
                Vector3 root=V(x,.431f,SeamAt(x)+(Noise(i+13)-.5f)*.033f);
                Cushion(root,(.016f+.019f*Noise(i))*f+.005f,(.021f+.021f*Noise(i+15))*f+.005f,1+i%2,i);
                Cushion(root+V(.010f,0,-.007f),.014f*f+.002f,.020f*f+.003f,2+i%2,2*i);
                if(i%6!=0&&!founder)continue;
                float rachis=Phase(a,delay-.16f,delay+.29f);
                if(founder)rachis=Mathf.Max(.46f,rachis);
                Vector3 delta=V((i%8==0?1:-1)*.075f,.077f+.047f*Noise(i),.012f);
                Vector3 tip=root+delta*rachis;
                Twig(root,tip,.003f,.0016f);
                for(int j=1;j<=4;j++)for(int s=-1;s<=1;s+=2){
                    var basePoint=Vector3.Lerp(root,tip,j*.17f);
                    float open=Phase(a,delay+.026f*j,delay+.026f*j+.23f);
                    Blade(basePoint,V(-delta.x*.17f,.020f,s*.026f),V(1,.2f,0),.009f,open,2+i%2,2);}
            }
        }
        void WashFern(float a)
        {
            for(int n=0;n<3;n++)for(int i=0;i<8;i++)
            {
                float delay=n==1?-.18f:n==0?.04f:.21f;
                float f=Phase(a,delay+i*.056f,delay+i*.056f+.53f);if(f<=0)continue;
                float angle=i*2.40f+n;Vector3 root=V(.467f,.800f,-.179f+n*.148f);
                Vector3 d=V(.019f+.135f*Mathf.Cos(angle),.20f+.22f*Noise(n*9+i),.155f*Mathf.Sin(angle));
                Vector3 Stem(float t)=>root+new Vector3(d.x*t,d.y*(1.85f*t-1.08f*t*t),d.z*t);
                for(int j=0;j<9;j++){
                    float start=j/9f;if(start>=f)break;float end=Mathf.Min(f,(j+1)/9f);
                    Twig(Stem(start),Stem(end),.0043f*(1-start)+.0013f,.0029f);
                    float leaf=Phase(f,start+.015f,start+.18f);
                    for(int s=-1;s<=1;s+=2){var origin=Stem(start);
                        Vector3 pinna=V(.018f,.035f,s*(.038f+.025f*Mathf.Sin(Mathf.PI*start)));
                        Twig(origin,origin+pinna*leaf,.0017f,.0008f);
                        for(int k=0;k<3;k++){
                            var at=origin+pinna*(k+1)/3f*leaf;
                            GinkgoFan(at,V(.44f,.61f,s*.30f).normalized,.030f*(1-.12f*k),leaf,1+(n+i+k)%2);}}
                }
            }
        }
    }
}
