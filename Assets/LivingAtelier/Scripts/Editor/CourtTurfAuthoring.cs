using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Atelier.Authoring
{
    public static partial class ArchitectureRefinement
    {
        static void PlantCourtTurf(Transform root, Vector2[] outline, Func<float,float,float> grade)
        {
            const float originX=-30f, originZ=-44f, cell=.08f;
            const int nx=890, nz=840;
            var excluded=new bool[nx,nz];
            float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
            bool Inside(Vector2 p,Vector2[] loop)
            {
                bool inside=false;
                for(int i=0,j=loop.Length-1;i<loop.Length;j=i++)
                {
                    Vector2 a=loop[i],b=loop[j];
                    if((a.y>p.y)!=(b.y>p.y) && p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x) inside=!inside;
                }
                return inside;
            }
            // Rasterise the actual paving and planting bed footprints, including the curving spur.
            foreach(var name in new[]{"Estate winding gravel circuit","Estate hand laid sett edges","Perimeter reflecting water","Perimeter pool basalt coping",
                "Garden threshold bridge","Garden bridge abutment","Reflecting basin honed coping","West reflecting water","Bronze sculpture stone socle",
                "Continuous garden wall border","Estate ashlar piers and plinths","Garden seat stone piers"})
            {
                var filter=root.Find(name).GetComponent<MeshFilter>();var mesh=filter.sharedMesh;
                var vertices=mesh.vertices;var tris=mesh.triangles;
                Vector2 Grid(int i){
                    var p=filter.transform.TransformPoint(vertices[i]);
                    return new Vector2((p.x-originX)/cell,(p.z-originZ)/cell);
                }
                for(int i=0;i<tris.Length;i+=3)
                {
                    Vector2 a=Grid(tris[i]),b=Grid(tris[i+1]),c=Grid(tris[i+2]);
                    float area=Cross(b-a,c-a);
                    if(Mathf.Abs(area)<.0001f)continue;
                    float sign=Mathf.Sign(area);
                    int x0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.x,Mathf.Min(b.x,c.x))));
                    int x1=Mathf.Min(nx-1,Mathf.CeilToInt(Mathf.Max(a.x,Mathf.Max(b.x,c.x))));
                    int z0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.y,Mathf.Min(b.y,c.y))));
                    int z1=Mathf.Min(nz-1,Mathf.CeilToInt(Mathf.Max(a.y,Mathf.Max(b.y,c.y))));
                    for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){
                        var p=new Vector2(x+.5f,z+.5f);
                        if(sign*Cross(b-a,p-a)>=0 && sign*Cross(c-b,p-b)>=0 && sign*Cross(a-c,p-c)>=0) excluded[x,z]=true;
                    }
                }
            }
            var rand=new System.Random(13915);
            float R(float a,float b)=>Mathf.Lerp(a,b,(float)rand.NextDouble());
            var verts=new List<Vector3>();var colors=new List<Color32>();var triangles=new List<int>();
            for(int bunch=0;bunch<12;bunch++)
            {
                float t=bunch*2.39996f+R(-.32f,.32f),radius=.145f*Mathf.Sqrt((bunch+.5f)/12f);
                var centre=new Vector3(Mathf.Cos(t),0,Mathf.Sin(t))*radius;
                for(int b=0;b<4;b++)
                {
                    float a=R(0,6.283f),h=R(.054f,.094f),halfWidth=R(.0028f,.0053f);
                    var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var side=new Vector3(-dir.z,0,dir.x)*halfWidth;
                    var foot=centre+dir*R(.003f,.018f);var bend=dir*R(.015f,.040f);
                    var mid=foot+Vector3.up*h*.57f+bend*.23f;
                    int k=verts.Count;verts.Add(foot-side);verts.Add(foot+side);
                    verts.Add(mid-side*.68f);verts.Add(mid+side*.68f);verts.Add(foot+Vector3.up*h+bend);
                    byte v=(byte)R(0,255);foreach(byte weight in new byte[]{21,30,172,155,250}) colors.Add(new Color32(weight,v,0,255));
                    triangles.AddRange(new[]{k,k+2,k+1,k+2,k+3,k+1,k+2,k+4,k+3});
                }
            }
            var blades=new Mesh{name="Mown grass blades"};blades.SetVertices(verts);blades.SetColors(colors);
            blades.SetTriangles(triangles,0);blades.RecalculateBounds();
            string path=AssetRoot+"Mown grass blades.asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved){EditorUtility.CopySerialized(blades,saved);UnityEngine.Object.DestroyImmediate(blades);}
            else {saved=blades;AssetDatabase.CreateAsset(saved,path);}
            path=AssetRoot+"Clipped park turf.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(Shader.Find("Atelier/Clipped park turf"));AssetDatabase.CreateAsset(mat,path);}
            mat.enableInstancing=true;EditorUtility.SetDirty(mat);
            var spots=new List<Vector4>();
            const float spacing=.235f;const int parcel=12;
            for(int bz=0;bz<285;bz+=parcel)for(int bx=0;bx<303;bx+=parcel)
                for(int j=0;j<parcel;j++)for(int i=0;i<parcel;i++)
                {
                    float x=originX+(bx+i+R(.10f,.90f))*spacing,z=originZ+(bz+j+R(.10f,.90f))*spacing;
                    int ix=Mathf.FloorToInt((x-originX)/cell),iz=Mathf.FloorToInt((z-originZ)/cell);
                    if(ix<2||iz<2||ix>=nx-2||iz>=nz-2 || excluded[ix,iz] || excluded[ix-1,iz] || excluded[ix+1,iz] ||
                        excluded[ix,iz-1]||excluded[ix,iz+1]) continue;
                    var pos=new Vector2(x,z);
                    if(!Inside(pos,EstateBoundary)||Inside(pos,outline))continue;
                    spots.Add(new Vector4(x,grade(x,z)-.009f,z,R(0,360)));
                }
            var go=new GameObject("Low court turf");go.layer=2;go.transform.SetParent(root,false);
            var turf=go.AddComponent<Atelier.CourtTurf>();turf.blades=saved;turf.material=mat;turf.plantings=spots.ToArray();
        }
    }
}
