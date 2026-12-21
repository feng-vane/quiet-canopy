using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Atelier.V2
{
    internal sealed class AirborneGoldDust
    {
        readonly Mesh mesh;
        readonly Material material;
        readonly MeshRenderer renderer;
        static readonly Vector2[] Corners={new Vector2(-1,-1),new Vector2(-1,1),new Vector2(1,1),new Vector2(1,-1)};
        static readonly int Front=Shader.PropertyToID("_Front"),Tail=Shader.PropertyToID("_Tail"),Moment=Shader.PropertyToID("_Moment"),Flying=Shader.PropertyToID("_Flying");
        readonly List<Vector3> positions=new List<Vector3>();
        readonly List<Vector3> flow=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Vector4> grain=new List<Vector4>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<int> triangles=new List<int>();
        public AirborneGoldDust(Transform parent)
        {
            var obj=new GameObject("空中金粉");obj.layer=2;obj.transform.SetParent(parent,false);
            obj.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            mesh=new Mesh{name="悬浮金粉颗粒"};obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=obj.AddComponent<MeshRenderer>();renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            material=new Material(Resources.Load<Shader>("CanopyGoldDust")){hideFlags=HideFlags.HideAndDontSave};
            renderer.sharedMaterial=material;
        }
        public void Seed(float length,Func<float,Vector3> at)
        {
            mesh.Clear();positions.Clear();flow.Clear();uv.Clear();grain.Clear();colors.Clear();triangles.Clear();
            if(length<=0){renderer.enabled=false;return;}
            var rng=new System.Random(1093);
            float Rand()=>(float)rng.NextDouble();
            // Dense, curved threads read at a doorway; looser, uneven motes become visible up close.
            int n=Mathf.Clamp(Mathf.CeilToInt(length*106),90,6500);
            for(int g=0;g<n+55;g++)
            {
                bool end=g>=n;
                float s=end?Mathf.Max(0,length-Rand()*.4f):(g+Rand())/n*length;
                float phase=Rand()*Mathf.PI*2,family=Rand(),j=Rand();
                Vector3 center=at(s),direction=(at(Mathf.Min(length,s+.08f))-at(Mathf.Max(0,s-.08f))).normalized;
                Vector3 side=Vector3.Cross(Vector3.up,direction).normalized;
                float twist=s*2.15f+.75f*Mathf.Sin(s*.7f)+(g%3)*2.0944f;
                float width=.046f+.037f*Mathf.Sin(s*.83f+.6f);
                center+=side*(Mathf.Sin(twist)*width)+Vector3.up*(Mathf.Cos(twist)*width*.61f);
                float scatter=family<.64f?.024f:family>.93f?.16f:.072f;
                if(end)scatter+=.08f;
                center+=side*((Rand()+Rand()-1)*scatter)+Vector3.up*((Rand()+Rand()-1)*scatter);
                float size=Mathf.Lerp(.009f,.022f,j*j)*(family>.78f?1.75f:1f);
                Color pigment=Color.Lerp(new Color(.57f,.115f,.002f),new Color(1,.48f,.012f),Rand());
                if(family>.78f)pigment=Color.Lerp(pigment,new Color(1,.66f,.045f),.67f);
                pigment.a=Mathf.Lerp(.88f,1,Rand());
                var data=new Vector4(s,phase,size,family);
                int start=positions.Count;
                for(int i=0;i<4;i++){positions.Add(center);flow.Add(direction);uv.Add(Corners[i]);grain.Add(data);colors.Add(pigment);}
                triangles.Add(start);triangles.Add(start+1);triangles.Add(start+2);
                triangles.Add(start);triangles.Add(start+2);triangles.Add(start+3);
            }
            mesh.SetVertices(positions);mesh.SetNormals(flow);mesh.SetUVs(0,uv);mesh.SetUVs(1,grain);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);
            var bounds=mesh.bounds;bounds.Expand(.9f);mesh.bounds=bounds;renderer.enabled=true;
        }
        public void Show(float from,float until,bool inFlight)
        {
            renderer.enabled=mesh.vertexCount>0;
            material.SetFloat(Front,until);material.SetFloat(Tail,from);material.SetFloat(Flying,inFlight?1:0);material.SetFloat(Moment,Time.unscaledTime);
        }
        public void Hide(){renderer.enabled=false;}
        public void Dispose(){UnityEngine.Object.Destroy(mesh);UnityEngine.Object.Destroy(material);}
    }
}
