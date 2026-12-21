using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Atelier.V2
{
    // The wings share a hand-drawn planform. All markings move with the wing membrane.
    internal sealed class GalleryButterfly
    {
        readonly Transform body, left, right;
        readonly Mesh wing, spindle;
        readonly Material ink,wingFinish;
        public Transform Body=>body;

        public GalleryButterfly(Transform parent,Material material)
        {
            ink=material;wingFinish=new Material(Resources.Load<Shader>("CanopyButterflyWing")){hideFlags=HideFlags.HideAndDontSave};
            body=Node("引路金蝶",parent);
            wing=WingMesh();spindle=BodyMesh();
            left=Part("左翼",wing,body);
            right=Part("右翼",wing,body);left.localScale=new Vector3(-1,1,1);
            Part("蝶身",spindle,body);
            for(int side=-1;side<=1;side+=2)
            {
                var feeler=Node("触须",body).gameObject.AddComponent<LineRenderer>();
                feeler.useWorldSpace=false;feeler.sharedMaterial=ink;feeler.widthMultiplier=.0026f;
                feeler.startColor=feeler.endColor=new Color(.37f,.24f,.10f);
                feeler.positionCount=3;feeler.SetPositions(new[]{new Vector3(0,.003f,.037f),new Vector3(side*.009f,.017f,.063f),new Vector3(side*.023f,.018f,.074f)});
                feeler.shadowCastingMode=ShadowCastingMode.Off;feeler.receiveShadows=false;
            }
        }

        static Transform Node(string name,Transform parent)
        {
            var node=new GameObject(name);node.layer=2;node.transform.SetParent(parent,false);return node.transform;
        }
        Transform Part(string name,Mesh mesh,Transform parent)
        {
            var part=Node(name,parent);part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=part.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=wingFinish;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;return part;
        }
        static Mesh WingMesh()
        {
            var pos=new List<Vector3>();var col=new List<Color>();var indices=new List<int>();
            Color edge=new Color(.29f,.108f,.024f),gold=new Color(.98f,.46f,.036f),ivory=new Color(1,.74f,.248f);
            void Tri(Vector2 a,Vector2 b,Vector2 c,float lift,Color ca,Color cb,Color cc)
            {
                int i=pos.Count;
                pos.Add(new Vector3(a.x,lift,a.y));pos.Add(new Vector3(b.x,lift,b.y));pos.Add(new Vector3(c.x,lift,c.y));
                col.Add(ca);col.Add(cb);col.Add(cc);indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            }
            void Lobe(Vector2 basePoint,Vector2[] rim)
            {
                for(int i=0;i<rim.Length;i++)
                {
                    Vector2 a=rim[i],b=rim[(i+1)%rim.Length];
                    Vector2 aa=Vector2.Lerp(basePoint,a,.78f),bb=Vector2.Lerp(basePoint,b,.78f);
                    Tri(basePoint,aa,bb,0,gold,ivory,ivory);
                    Tri(aa,a,b,0,ivory,edge,edge);Tri(aa,b,bb,0,ivory,edge,ivory);
                    if(i%2==0)
                    {
                        Vector2 normal=new Vector2(-(aa-basePoint).y,(aa-basePoint).x).normalized*.00125f;
                        Tri(basePoint-normal,aa,basePoint+normal,.0008f,edge,gold,edge);
                    }
                    if(i%2==1)
                    {
                        var mid=Vector2.Lerp(basePoint,(a+b)*.5f,.94f);
                        Tri(mid+new Vector2(-.002f,0),mid+new Vector2(0,.003f),mid+new Vector2(.002f,-.002f),.001f,ivory,ivory,ivory);
                    }
                }
            }
            Lobe(new Vector2(.019f,-.020f),new[]{new Vector2(.002f,.008f),new Vector2(.071f,.012f),
                new Vector2(.109f,-.012f),new Vector2(.119f,-.028f),new Vector2(.110f,-.045f),new Vector2(.097f,-.052f),
                new Vector2(.082f,-.055f),new Vector2(.073f,-.078f),new Vector2(.066f,-.051f),new Vector2(.038f,-.047f),new Vector2(.005f,-.035f)});
            Lobe(new Vector2(.015f,.010f),new[]{new Vector2(.001f,.024f),new Vector2(.055f,.052f),
                new Vector2(.100f,.078f),new Vector2(.137f,.095f),new Vector2(.152f,.095f),new Vector2(.147f,.075f),
                new Vector2(.138f,.046f),new Vector2(.125f,.023f),new Vector2(.107f,.009f),new Vector2(.079f,-.003f),new Vector2(.007f,-.016f)});
            void Spot(Vector2 center,float rx,float rz,Color color,float lift)
            {
                const int sides=12;
                for(int i=0;i<sides;i++)
                {
                    float a=2*Mathf.PI*i/sides,b=2*Mathf.PI*(i+1)/sides;
                    Tri(center,center+new Vector2(rx*Mathf.Cos(a),rz*Mathf.Sin(a)),center+new Vector2(rx*Mathf.Cos(b),rz*Mathf.Sin(b)),lift,color,color,color);
                }
            }
            var umber=new Color(.32f,.18f,.08f);
            Spot(new Vector2(.099f,-.027f),.010f,.007f,umber,.0013f);
            Spot(new Vector2(.099f,-.027f),.0047f,.0035f,new Color(.99f,.77f,.36f),.0018f);
            Spot(new Vector2(.120f,.041f),.0065f,.0048f,umber,.0013f);
            Spot(new Vector2(.131f,.059f),.0047f,.003f,umber,.0013f);
            var mesh=new Mesh{name="金蝶翅膜与翅脉"};mesh.SetVertices(pos);mesh.SetColors(col);mesh.SetTriangles(indices,0);
            mesh.RecalculateBounds();return mesh;
        }
        static Mesh BodyMesh()
        {
            const int slices=10;
            var vertices=new List<Vector3>();var colors=new List<Color>();var tris=new List<int>();
            float[] radii={.0008f,.0045f,.007f,.010f,.0075f,.001f},z={-.053f,-.039f,-.012f,.010f,.030f,.042f};
            for(int j=0;j<radii.Length;j++)for(int i=0;i<slices;i++)
            {
                float theta=2*Mathf.PI*i/slices;
                vertices.Add(new Vector3(Mathf.Cos(theta)*radii[j],Mathf.Sin(theta)*radii[j],z[j]));
                colors.Add(Color.Lerp(new Color(.26f,.16f,.07f),new Color(.69f,.45f,.16f),.5f+.5f*Mathf.Sin(theta)));
                if(j==0)continue;
                int a=(j-1)*slices+i,b=(j-1)*slices+(i+1)%slices;
                tris.Add(a);tris.Add(b);tris.Add(a+slices);tris.Add(b);tris.Add(b+slices);tris.Add(a+slices);
            }
            var mesh=new Mesh{name="蝶身体节"};mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(tris,0);mesh.RecalculateBounds();return mesh;
        }
        public void Pose(Vector3 position,Vector3 direction,bool waiting,bool reset,bool perched=false)
        {
            float t=Time.unscaledTime;
            float yaw=direction.sqrMagnitude>.0001f?Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg:body.eulerAngles.y;
            float pitch=perched?-49f:-33f;
            float turn=perched?10f:waiting?32f:14f;
            var rotation=Quaternion.Euler(pitch+6f*Mathf.Sin(t*2.3f),yaw+turn*Mathf.Sin(t*1.8f),12f*Mathf.Sin(t*2.6f));
            body.position=position;body.rotation=reset?rotation:Quaternion.Slerp(body.rotation,rotation,1-Mathf.Exp(-9f*Time.unscaledDeltaTime));
            float beat=22f+33f*Mathf.Sin(t*22f+1.4f*Mathf.Sin(t*1.1f));
            left.localRotation=Quaternion.Euler(0,0,-beat);right.localRotation=Quaternion.Euler(0,0,beat);
        }
        public void Dispose(){Object.Destroy(wing);Object.Destroy(spindle);Object.Destroy(wingFinish);}
    }
}
