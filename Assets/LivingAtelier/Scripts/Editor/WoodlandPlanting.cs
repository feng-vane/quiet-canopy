using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Atelier.Authoring
{
    public static partial class ArchitectureRefinement
    {
        static float MarshRadius(float x,float z)
        {
            float a=(x+26.6f)/6.9f,b=(z+16.6f+.21f*(x+26.6f))/10.1f;
            return Mathf.Sqrt(a*a+b*b);
        }

        static void WoodlandPlanting(Transform root, Func<float,float,float> grade)
        {
            var rng=new System.Random(48629);
            float Rand(float low,float high)=>Mathf.Lerp(low,high,(float)rng.NextDouble());
            var verts=new List<Vector3>();var triangles=new List<int>();var uv=new List<Vector2>();var tint=new List<Color>();
            void Plant(int kind,float x,float z,float h,float width)
            {
                Vector3 basePoint=new Vector3(x,grade(x,z)-.06f,z);
                var viewer=new Vector3(Mathf.Clamp(x,-8,19),0,Mathf.Clamp(z,-23,4));
                var right=Vector3.Cross(Vector3.up,viewer-basePoint).normalized;
                right=Quaternion.Euler(0,Rand(-16,16),0)*right;
                if(rng.Next(2)==0)right=-right;
                // Anchor each specimen at its own root position within its atlas quadrant.
                float anchor=kind==0?.30f:kind==2?.25f:.50f;
                var a=basePoint-right*anchor*width;var b=a+right*width;
                float loX=kind%2*.5f+.004f,hiX=loX+.491f;
                float loY=kind<2?.509f:kind==3?.069f:.009f;
                float hiY=kind<2?.995f:kind==3?.363f:.494f;
                int k=verts.Count;
                verts.Add(a);verts.Add(b);verts.Add(b+Vector3.up*h);verts.Add(a+Vector3.up*h);
                uv.Add(new Vector2(loX,loY));uv.Add(new Vector2(hiX,loY));uv.Add(new Vector2(hiX,hiY));uv.Add(new Vector2(loX,hiY));
                var col=new Color(Rand(.79f,1f),Rand(.84f,1f),Rand(.83f,1f),0);
                tint.Add(col);tint.Add(col);col.a=1;tint.Add(col);tint.Add(col);
                triangles.Add(k);triangles.Add(k+1);triangles.Add(k+2);triangles.Add(k);triangles.Add(k+2);triangles.Add(k+3);
            }

            // Close groups frame each principal window. Leave the middle of the west pond
            // and the two valley saddles open, then overlap tall stands at several depths.
            var groups=new[]{
                new Vector3(-21,0,-31),new Vector3(-31,2,2),new Vector3(-40,1,-34),new Vector3(-43,2,12),
                new Vector3(-16,0,12),new Vector3(11,1,21),new Vector3(22,2,16),new Vector3(32,0,-6),
                new Vector3(39,2,-29),new Vector3(22,1,-41),new Vector3(-8,0,-39),new Vector3(-33,2,-43),
                new Vector3(49,1,-7),new Vector3(1,2,39),new Vector3(37,2,26),
                new Vector3(-19,1,35),new Vector3(6,2,-56),new Vector3(-47,1,-50)};
            foreach(var g in groups)
            {
                int count=rng.Next(2,5);
                for(int j=0;j<count;j++)
                {
                    float x=g.x+Rand(-3.8f,3.8f),z=g.z+Rand(-4.8f,4.8f);
                    if(MarshRadius(x,z)<1.12f)continue;
                    int kind=j==0?(int)g.y:rng.NextDouble()<.14?0:rng.Next(1,3);
                    float h=kind==0?Rand(4.3f,7.2f):Rand(5.1f,10.8f);
                    Plant(kind,x,z,h,h*(kind==2?.84f:Rand(.80f,1.05f)));
                }
            }
            // Irregular drifts follow the pond bank, then reappear below the other windows.
            foreach(var patch in new[]{new Vector2(-16.7f,-18),new Vector2(-18,-25),new Vector2(-15,-9),
                new Vector2(-25,-30),new Vector2(-32,-8),new Vector2(-11.9f,3),new Vector2(-3,10.2f),new Vector2(7,12.2f),
                new Vector2(28.7f,-18),new Vector2(30,-12),new Vector2(9,-32),new Vector2(-6.7f,-31.8f)})
            for(int j=0;j<19;j++)
            {
                float x=patch.x+Rand(-2.1f,2.1f),z=patch.y+Rand(-2.45f,2.45f);
                if(MarshRadius(x,z)<1.04f)continue;
                float w=Rand(.61f,1.28f);Plant(3,x,z,w*Rand(.37f,.53f),w);
            }
            var mesh=new Mesh();mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetColors(tint);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
            string path=AssetRoot+"Woodland leaves.mat";
            var leaves=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!leaves){leaves=new Material(Shader.Find("Atelier/Spring woodland"));AssetDatabase.CreateAsset(leaves,path);}
            leaves.SetTexture("_Atlas",AssetDatabase.LoadAssetAtPath<Texture2D>(AssetRoot+"Spring woodland.png"));EditorUtility.SetDirty(leaves);
            Store(root,"Woodland trees and flowering banks",mesh,leaves);

            var water=new MeshDraft();var middle=new Vector3(-26.6f,-.68f,-16.6f);
            Vector3 Bank(float angle){float x=Mathf.Cos(angle)*7.7f;return middle+new Vector3(x,0,11.2f*Mathf.Sin(angle)-.21f*x);}
            for(int i=0;i<72;i++)water.Triangle(middle,Bank((i+1)*Mathf.PI/36),Bank(i*Mathf.PI/36));
            path=AssetRoot+"Woodland pool.mat";var pool=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!pool){pool=new Material(Shader.Find("Atelier/Woodland pond"));AssetDatabase.CreateAsset(pool,path);}
            pool.SetTexture("_Vista",AssetDatabase.LoadAssetAtPath<Texture2D>(AssetRoot+"Spring lake vista.png"));
            pool.SetTexture("_Bed",AssetDatabase.LoadAssetAtPath<Texture2D>(AssetRoot+"Court gravel.jpg"));
            pool.SetTexture("_Sky",AssetDatabase.LoadAssetAtPath<Cubemap>(AssetRoot+"Alpine valley.hdr"));
            EditorUtility.SetDirty(pool);Store(root,"Woodland spring pool",water.Build(),pool);
            void Scatter(string id,string name,List<Matrix4x4> transforms)
            {
                string art=AssetRoot+"Woodland/"+id;
                var source=AssetDatabase.LoadAssetAtPath<GameObject>(art+".fbx");
                var forms=source.GetComponentsInChildren<MeshFilter>();
                var parts=new CombineInstance[transforms.Count];
                for(int i=0;i<parts.Length;i++){
                    var form=forms[rng.Next(forms.Length)];
                    parts[i]=new CombineInstance{mesh=form.sharedMesh,transform=transforms[i]*form.transform.localToWorldMatrix};
                }
                var batch=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                batch.CombineMeshes(parts,true,true);batch.RecalculateBounds();
                var finish=AssetDatabase.LoadAssetAtPath<Material>(art+".mat");
                if(!finish){finish=new Material(Shader.Find("Atelier/Forest understory"));AssetDatabase.CreateAsset(finish,art+".mat");}
                finish.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(art+"_color.jpg"));
                var mask=AssetDatabase.LoadAssetAtPath<Texture2D>(art+"_mask.jpg");
                finish.SetTexture("_Cutout",mask?mask:Texture2D.whiteTexture);EditorUtility.SetDirty(finish);
                Store(root,name,batch,finish);
            }
            Matrix4x4 Form(float x,float z,float size,float sink)
            {
                return Matrix4x4.TRS(new Vector3(x,grade(x,z)-sink,z),Quaternion.Euler(0,Rand(0,360),0),Vector3.one*size);
            }
            var stones=new List<Matrix4x4>();var fronds=new List<Matrix4x4>();var shrubs=new List<Matrix4x4>();
            for(int j=0;j<39;j++){
                float angle=Rand(0,Mathf.PI*2),r=Rand(.93f,1.16f),dx=Mathf.Cos(angle)*r*6.9f;
                float x=middle.x+dx,z=middle.z+Mathf.Sin(angle)*r*10.1f-.21f*dx;
                float diameter=Rand(.72f,1.80f);stones.Add(Form(x,z,diameter,diameter*.32f));
                if(j%3==0)fronds.Add(Form(x+.51f,z+.28f,Rand(.38f,.86f),.035f));
            }
            foreach(var patch in new[]{new Vector2(-16,-11),new Vector2(-16.5f,-20),new Vector2(-20,-30),
                new Vector2(-12.8f,4.7f),new Vector2(-2,11),new Vector2(26.9f,-23),new Vector2(27.9f,-12),
                new Vector2(-4,-32.4f),new Vector2(5.8f,-31.6f),new Vector2(17,-27.5f)})
            {
                for(int j=0;j<5;j++){float x=patch.x+Rand(-1.6f,1.6f),z=patch.y+Rand(-1.6f,1.6f);
                    fronds.Add(Form(x,z,Rand(.45f,.83f),.025f));}
                for(int j=0;j<2;j++){float x=patch.x+Rand(-1.3f,1.3f),z=patch.y+Rand(-1.5f,1.5f);
                    shrubs.Add(Form(x,z,Rand(.64f,1.27f),.05f));}
            }
            Scatter("rock_moss_set_01","Mossy shoreline boulders",stones);
            Scatter("fern_02","Woodland fern drifts",fronds);
            Scatter("shrub_02","Spring understory shrubs",shrubs);
        }
    }
}
