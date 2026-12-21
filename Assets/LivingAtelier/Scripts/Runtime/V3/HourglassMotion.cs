using UnityEngine;
using UnityEngine.Rendering;

namespace Atelier.V2
{
    // The station and the visitor hold the same object. Sand levels and orientation travel with it.
    public sealed class HourglassMotion : MonoBehaviour
    {
        const float Centre=.196f,Throat=.203f;
        Transform art,halo;
        SandChamber upper,lower;
        Mesh grainMesh;
        ParticleSystem grains;
        MeshRenderer veil;
        MaterialPropertyBlock tint;
        int emitted;
        float upperShare=.61f,emissionRemainder,turnPhase,fromAngle,toAngle;
        public int Direction {get;private set;}=1;
        public int Turns {get;private set;}
        public bool Turning {get;private set;}
        public float Flow {get;private set;}
        public float Halo {get;private set;}
        public float Lift {get;private set;}
        public float Angle {get;private set;}
        public int GrainCount=>grains?grains.particleCount:0;

        public void Bind(Material atmosphere)
        {
            tint=new MaterialPropertyBlock();
            art=transform.Find("Authored mesh");
            var lowerSand=art.Find("Lower sand");
            var sandMaterial=lowerSand.GetComponent<MeshRenderer>().sharedMaterial;
            lower=new SandChamber(lowerSand,art,-1,sandMaterial);
            upper=new SandChamber(art.Find("Upper sand"),art,1,sandMaterial);
            art.Find("Sand thread").gameObject.SetActive(false);

            grains=new GameObject("颈口流沙").AddComponent<ParticleSystem>();
            grains.transform.SetParent(art,false);
            grains.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=grains.main;main.playOnAwake=false;main.loop=true;main.useUnscaledTime=true;
            main.simulationSpace=ParticleSystemSimulationSpace.Local;main.gravityModifier=0;
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;main.maxParticles=150;
            var emission=grains.emission;emission.enabled=false;
            var shape=grains.shape;shape.enabled=false;
            var renderer=grains.GetComponent<ParticleSystemRenderer>();
            grainMesh=GrainMesh();renderer.renderMode=ParticleSystemRenderMode.Mesh;
            renderer.mesh=grainMesh;renderer.sharedMaterial=sandMaterial;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            grains.Play();

            var bill=GameObject.CreatePrimitive(PrimitiveType.Quad);bill.name="琥珀色薄光";
            var collider=bill.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
            halo=bill.transform;halo.SetParent(transform,false);halo.localScale=new Vector3(.55f,.60f,1);
            veil=bill.GetComponent<MeshRenderer>();veil.sharedMaterial=atmosphere;
            veil.shadowCastingMode=ShadowCastingMode.Off;veil.receiveShadows=false;veil.enabled=false;
            SetPiles();
        }
        static Mesh GrainMesh()
        {
            var mesh=new Mesh{name="细沙颗粒"};
            mesh.vertices=new[]{Vector3.up*.53f,Vector3.down*.53f,Vector3.left*.46f,Vector3.forward*.48f,Vector3.right*.46f,Vector3.back*.48f};
            mesh.triangles=new[]{0,2,3,0,3,4,0,4,5,0,5,2,1,3,2,1,4,3,1,5,4,1,2,5};
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        void OnDestroy(){if(grainMesh)Destroy(grainMesh);upper?.Dispose();lower?.Dispose();}
        static float Ease(float t)=>t*t*t*(t*(6*t-15)+10);
        static float Bump(float t){float s=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t));return s*s;}
        public void TurnTo(int direction)
        {
            if(Turning||direction==Direction)return;
            fromAngle=Angle;toAngle=direction<0?180:0;Direction=direction;
            turnPhase=0;Turning=true;Turns++;
            grains.Clear();emissionRemainder=0;
        }
        void SetPiles()
        {
            float inverted=(1-Mathf.Cos(Angle*Mathf.Deg2Rad))*.5f;
            upper.Shape(upperShare,inverted);lower.Shape(1-upperShare,1-inverted);
        }
        void PourSand(float dt)
        {
            float available=Direction>0?upperShare:1-upperShare;
            float moved=(available-.055f)*(1-Mathf.Exp(-.13f*Flow*dt));
            upperShare=Mathf.Clamp(upperShare-Direction*moved,.055f,.945f);SetPiles();
            emissionRemainder+=210f*Flow*dt;
            int count=(int)emissionRemainder;emissionRemainder-=count;
            float distance=Direction>0?lower.Tip:upper.Tip;
            for(int i=0;i<count;i++)
            {
                float p=Mathf.Repeat(++emitted*.618034f,1);
                float a=p*2*Mathf.PI;float speed=.36f+p*.09f;
                var grain=new ParticleSystem.EmitParams{
                    position=new Vector3(Mathf.Sin(a)*.0017f,Throat-Direction*.002f,Mathf.Cos(a)*.0017f),
                    velocity=new Vector3(Mathf.Cos(a)*.006f,-Direction*speed,Mathf.Sin(a)*.006f),
                    startSize=.0033f+.0019f*p,startLifetime=distance/speed,
                    startColor=Color.Lerp(new Color(.93f,.81f,.61f),new Color(1,.96f,.84f),p)};
                grains.Emit(grain,1);
            }
        }
        public void Tick(float dt,bool working,int queueLength,Transform eye)
        {
            if(Turning)
            {
                turnPhase=Mathf.Min(1,turnPhase+dt*(queueLength>1?1.75f:1.30f));
                float spin=Ease(Mathf.InverseLerp(.10f,.90f,turnPhase));
                Angle=Mathf.Lerp(fromAngle,toAngle,spin);
                Lift=-.015f*Bump(turnPhase/.16f)+.132f*Bump((turnPhase-.12f)/.72f)-.012f*Bump((turnPhase-.82f)/.18f);
                var rotation=Quaternion.Euler(3.8f*Bump(turnPhase),0,Angle);
                art.localRotation=rotation;
                var center=Vector3.up*Centre;
                art.localPosition=center-rotation*center+Vector3.up*Lift+Vector3.right*(.014f*Bump(turnPhase));
                SetPiles();
                if(turnPhase>=1){Turning=false;Lift=0;}
            }
            Flow=Mathf.MoveTowards(Flow,working&&!Turning?1:0,dt*(working?11:6));
            if(!Turning && Flow>.02f)PourSand(dt);
            float glow=Turning?.55f:Flow;
            Halo=Mathf.Lerp(Halo,glow,1-Mathf.Exp(-10*dt));veil.enabled=Halo>.008f;
            if(veil.enabled)
            {
                halo.position=art.TransformPoint(Vector3.up*Throat);halo.rotation=eye.rotation;
                tint.SetFloat("_Strength",Halo*(.94f+.06f*Mathf.Sin(Time.unscaledTime*4)));
                veil.SetPropertyBlock(tint);
            }
        }

        // In either orientation the donor fills the neck and the receiving sand builds a cone at the foot.
        sealed class SandChamber
        {
            const int Sides=24,Rings=8;
            readonly Mesh mesh;
            readonly Vector3[] vertices=new Vector3[Rings*Sides+2];
            readonly Vector2[] circle=new Vector2[Sides];
            readonly int side;
            float lastShare=-1,lastShape=-1;
            public float Tip{get;private set;}
            public SandChamber(Transform original,Transform art,int side,Material sand)
            {
                this.side=side;original.GetComponent<Renderer>().enabled=false;
                var node=new GameObject(original.name+" · 流动沙面");node.transform.SetParent(art,false);
                mesh=new Mesh{name=node.name};mesh.MarkDynamic();
                node.AddComponent<MeshFilter>().sharedMesh=mesh;node.AddComponent<MeshRenderer>().sharedMaterial=sand;
                var triangles=new int[6*Sides*Rings];int cursor=0;
                void Triangle(int a,int b,int c)
                {triangles[cursor++]=a;triangles[cursor++]=side>0?b:c;triangles[cursor++]=side>0?c:b;}
                for(int j=0;j<Sides;j++)
                {
                    float angle=j*(2*Mathf.PI/Sides);circle[j]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                    int next=(j+1)%Sides;
                    for(int k=0;k<Rings-1;k++)
                    {
                        int a=k*Sides+j,b=k*Sides+next;
                        Triangle(a,a+Sides,b);Triangle(b,a+Sides,b+Sides);
                    }
                    Triangle(Rings*Sides,j,next);
                    Triangle(Rings*Sides+1,(Rings-1)*Sides+next,(Rings-1)*Sides+j);
                }
                mesh.vertices=vertices;mesh.triangles=triangles;
            }
            public void Shape(float share,float receiving)
            {
                if(Mathf.Abs(lastShare-share)<.00035f&&Mathf.Abs(lastShape-receiving)<.001f)return;
                lastShare=share;lastShape=receiving;
                float depth=side>0?.145f:.155f;
                float donorHeight=.022f+.104f*Mathf.Pow(share,.38f);
                Tip=depth-(.022f+.067f*Mathf.Sqrt(share));
                float baseRadius=.035f+.035f*Mathf.Sqrt(share);
                for(int k=0;k<Rings;k++)
                {
                    float t=k/(float)(Rings-1);
                    float donor=t*donorHeight;
                    float h=Mathf.Lerp(donor,Mathf.Lerp(Tip,depth,t),receiving);
                    float radius=Mathf.Lerp(Mathf.Min(.070f,.0034f+donor*.76f),
                        Mathf.Lerp(.001f,baseRadius,Mathf.Pow(t,.90f)),receiving);
                    float y=Throat+side*h;
                    for(int j=0;j<Sides;j++)vertices[k*Sides+j]=new Vector3(circle[j].x*radius,y,circle[j].y*radius);
                    if(k==0||k==Rings-1)vertices[Rings*Sides+(k==0?0:1)]=Vector3.up*y;
                }
                mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();
            }
            public void Dispose(){Object.Destroy(mesh);}
        }
    }
}
