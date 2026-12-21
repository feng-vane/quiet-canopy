using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Atelier.Authoring
{
    public static partial class ArchitectureRefinement
    {
        // The old apron was 2.12 m wide. These mitres follow the same twelve facade runs.
        const float PoolWidth=2.12f;
        static Vector2 PoolEdge(Vector2[] outline,int i,float offset)
        {
            var p=outline[i];int count=outline.Length;
            var incoming=(p-outline[(i+count-1)%count]).normalized;
            var outgoing=(outline[(i+1)%count]-p).normalized;
            return p+new Vector2(incoming.y+outgoing.y,-incoming.x-outgoing.x)*offset;
        }

        static bool InsideCourtLoop(Vector2 point,Vector2[] polygon)
        {
            bool inside=false;
            for(int i=0,j=polygon.Length-1;i<polygon.Length;j=i++){
                var a=polygon[i];var b=polygon[j];
                if((a.y>point.y)!=(b.y>point.y)&&point.x<(b.x-a.x)*(point.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
            }
            return inside;
        }

        static void PerimeterPool(Transform root,Vector2[] outline)
        {
            var water=new MeshDraft();var tank=new MeshDraft();var caps=new MeshDraft();var deck=new MeshDraft();
            const float rim=-.125f, bottom=-.57f, capWidth=.123f;
            float level=Atelier.CourtWaterReflection.SurfaceHeight;
            var runs=new Bounds[outline.Length];
            for(int i=0;i<outline.Length;i++){
                int j=(i+1)%outline.Length;
                var a=outline[i];var b=outline[j];
                var c=PoolEdge(outline,j,PoolWidth);var d=PoolEdge(outline,i,PoolWidth);
                var e=PoolEdge(outline,i,PoolWidth-capWidth);var f=PoolEdge(outline,j,PoolWidth-capWidth);
                Vector3 P(Vector2 p,float h)=>new Vector3(p.x,h,p.y);
                water.Quad(P(a,level),P(b,level),P(f,level),P(e,level));
                var run=new Bounds(P(a,level),Vector3.zero);
                run.Encapsulate(P(b,level));run.Encapsulate(P(f,level));run.Encapsulate(P(e,level));
                run.Expand(.02f);runs[i]=run;
                tank.Quad(P(a,bottom),P(b,bottom),P(f,bottom),P(e,bottom));
                tank.Quad(P(a,-.012f),P(b,-.012f),P(b,bottom),P(a,bottom));
                tank.Quad(P(e,bottom),P(f,bottom),P(f,rim-.022f),P(e,rim-.022f));
                // A continuous stone bed closes the 3 mm joints. The coping has a 6 mm arris
                // and a dark vertical return which conceals the change in lawn grade.
                tank.Quad(P(e,rim-.006f),P(f,rim-.006f),P(c,rim-.006f),P(d,rim-.006f));
                tank.Quad(P(d,rim-.022f),P(c,rim-.022f),P(c,bottom),P(d,bottom));
                int courses=Mathf.Max(1,Mathf.RoundToInt(Vector2.Distance(c,d)/1.36f));
                for(int k=0;k<courses;k++){
                    float joint=.0015f/Vector2.Distance(c,d);
                    float t0=k/(float)courses+(k==0?0:joint),t1=(k+1f)/courses-(k==courses-1?0:joint);
                    var l=Vector2.Lerp(e,f,t0);var r=Vector2.Lerp(e,f,t1);
                    var u=Vector2.Lerp(d,c,t0);var v=Vector2.Lerp(d,c,t1);
                    var li=Vector2.Lerp(l,u,.052f);var ri=Vector2.Lerp(r,v,.052f);
                    caps.Quad(P(li,rim),P(ri,rim),P(v,rim),P(u,rim));
                    caps.Quad(P(l,rim-.006f),P(r,rim-.006f),P(ri,rim),P(li,rim));
                    caps.Quad(P(r,rim-.006f),P(l,rim-.006f),P(l,rim-.101f),P(r,rim-.101f));
                    caps.Quad(P(u,rim),P(v,rim),P(v,rim-.155f),P(u,rim-.155f));
                }
            }
            var basalt=Limestone("Honed basalt water lip",new Color(.36f,.39f,.375f));
            Store(root,"Perimeter pool basalt coping",caps.Build(true),basalt);
            Store(root,"Perimeter pool tank",tank.Build(true),Finish("Water court dark stone","Stone",new Color(.185f,.205f,.20f),.32f));
            var west=root.Find("West reflecting water");
            Store(root,"Perimeter reflecting water",water.Build(),west.GetComponent<Renderer>().sharedMaterial);
            var surface=root.Find("Perimeter reflecting water").GetComponent<Renderer>();
            surface.gameObject.layer=west.gameObject.layer;surface.shadowCastingMode=ShadowCastingMode.Off;
            var mirror=west.GetComponent<Atelier.CourtWaterReflection>();
            mirror.perimeterSurface=surface;mirror.perimeterBays=runs;EditorUtility.SetDirty(mirror);

            // One stone crossing at the functional alignment of the south door. The water and
            // basin continue underneath the slab, with a daylight gap at each cheek.
            const float near=-28.08f,far=-30.24f,half=1.08f;
            Vector3 Edge(float x,float z,float drop=0)=>new Vector3(x,Mathf.Lerp(-.011f,-.028f,Mathf.InverseLerp(near,far,z))+drop,z);
            var sw=Edge(-half,far);var se=Edge(half,far);var nw=Edge(-half,near);var ne=Edge(half,near);
            Vector3 soffit=Vector3.down*.090f;
            deck.Quad(nw,ne,se,sw);deck.Quad(sw+soffit,se+soffit,ne+soffit,nw+soffit);
            deck.Quad(nw,sw,sw+soffit,nw+soffit);deck.Quad(se,ne,ne+soffit,se+soffit);
            deck.Quad(sw,se,se+soffit,sw+soffit);deck.Quad(ne,nw,nw+soffit,ne+soffit);
            Store(root,"Garden threshold bridge",deck.Build(true),Limestone("Bush hammered bridge stone",new Color(.60f,.60f,.55f)));
            var landing=new MeshDraft();
            var end=Vector3.back*.62f+Vector3.down*.177f;
            landing.Quad(sw,se,se+end,sw+end);
            landing.Quad(sw,sw+end,sw+end+soffit,sw+soffit);landing.Quad(se+end,se,se+soffit,se+end+soffit);
            Section(landing,new Vector3(-half,-.255f,far+.012f),new Vector3(half,-.255f,far+.012f),.20f,.277f);
            Store(root,"Garden bridge abutment",landing.Build(true),basalt);
        }
    }
}
