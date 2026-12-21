using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Atelier.Authoring
{
    public static partial class ArchitectureRefinement
    {
        const float SouthSill=.74f;

        static void AlpineGround(Transform root, Material stone, Material oak)
        {
            // The union of the three floor plates. All glazed extensions also bear on this plinth.
            var outline = new [] {
                new Vector2(-13.49f,-27.96f), new Vector2(13.49f,-27.96f), new Vector2(13.49f,-24.41f),
                new Vector2(25.48f,-24.41f), new Vector2(25.48f,-9.59f), new Vector2(13.49f,-9.59f),
                new Vector2(13.49f,-6.94f), new Vector2(9.41f,-6.94f), new Vector2(9.41f,7.21f),
                new Vector2(-9.41f,7.21f), new Vector2(-9.41f,-6.94f), new Vector2(-13.49f,-6.94f) };
            float Grade(float x,float z,out float distance,out float noise)
            {
                var point=new Vector2(x,z);
                distance=float.MaxValue;
                for(int i=0;i<outline.Length;i++){
                    var a=outline[i];var ab=outline[(i+1)%outline.Length]-a;
                    distance=Mathf.Min(distance,Vector2.Distance(point,a+ab*Mathf.Clamp01(Vector2.Dot(point-a,ab)/ab.sqrMagnitude)));
                }
                // The grading beneath each slab must stay beneath the finished floor.
                bool inside=(x>=-13.49f&&x<=13.49f&&z>=-27.96f&&z<=-6.94f)||
                    (x>=13.49f&&x<=25.48f&&z>=-24.41f&&z<=-9.59f)||
                    (x>=-9.41f&&x<=9.41f&&z>=-6.94f&&z<=7.21f);
                if(inside){noise=.5f;return -.245f;}
                float fade=Mathf.SmoothStep(0,1,distance/20f);
                noise=Mathf.PerlinNoise(x*.048f+37,z*.048f+19);
                // Twelve centimetres of exposed curb at the flags, then a planted, gently graded lawn.
                float verge=-.245f - .010f*Mathf.Min(distance,8f);
                return Mathf.Lerp(verge,-.39f+(noise-.5f)*.52f,fade)-Mathf.Max(0,distance-32)*.008f;
            }
            var stonework=new MeshDraft();
            for(int i=0;i<outline.Length;i++)
            {
                var a=outline[i];var b=outline[(i+1)%outline.Length];
                var p=new Vector3(a.x,-.007f,a.y);var q=new Vector3(b.x,-.007f,b.y);
                stonework.Quad(p,q,q+Vector3.down*3.25f,p+Vector3.down*3.25f);
                // The top ledge spans the offset between the curtain posts and the legacy slab edge.
                var inward=new Vector3(-(b.y-a.y),0,b.x-a.x).normalized*.86f;
                stonework.Quad(p,p+inward,q+inward,q);
            }
            Store(root,"Continuous stone foundation",stonework.Build(true),stone);
            var ground=new Mesh{name="Alpine ground"};
            var vertices=new List<Vector3>();var indices=new List<int>();var colors=new List<Color>();
            // Fine near the visitor, coarser outwards. The meadow falls below the photographed horizon.
            var axis=new List<float>();
            for(int n=-75;n<=75;n++){float v=Mathf.Abs(n);axis.Add(Mathf.Sign(n)*(v*.55f+.055f*Mathf.Pow(Mathf.Max(0,v-31),2)));}
            // Split the terrain at both banks before omitting the old apron footprint.
            var outer=Enumerable.Range(0,outline.Length).Select(i=>PoolEdge(outline,i,PoolWidth)).ToArray();
            var corners=outline.Concat(outer).ToArray();
            var xs=axis.Select(d=>d+4).Concat(corners.Select(p=>p.x)).Distinct().OrderBy(x=>x).ToArray();
            var zs=axis.Select(d=>d-10).Concat(corners.Select(p=>p.y)).Distinct().OrderBy(z=>z).ToArray();
            for(int iz=0;iz<zs.Length;iz++)for(int ix=0;ix<xs.Length;ix++)
            {
                float x=xs[ix],z=zs[iz];
                float elevation=Grade(x,z,out var distance,out var noise);
                float verge=Mathf.SmoothStep(0,1,(distance-1.73f-.24f*noise)/.46f);
                vertices.Add(new Vector3(x,elevation,z));colors.Add(new Color(verge,noise,0,1));
                if(ix+1==xs.Length||iz+1==zs.Length)continue;
                var mid=new Vector2((x+xs[ix+1])*.5f,(z+zs[iz+1])*.5f);
                if(InsideCourtLoop(mid,outer)&&!InsideCourtLoop(mid,outline))continue;
                int side=xs.Length,k=iz*side+ix;indices.Add(k);indices.Add(k+side);indices.Add(k+1);indices.Add(k+1);indices.Add(k+side);indices.Add(k+side+1);
            }
            ground.SetVertices(vertices);ground.SetColors(colors);ground.SetTriangles(indices,0);ground.RecalculateNormals();ground.RecalculateBounds();
            string path=AssetRoot+"Park lawn and gravel.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(Shader.Find("Atelier/Park lawn"));AssetDatabase.CreateAsset(mat,path);}
            mat.SetTexture("_CutTurf",AssetDatabase.LoadAssetAtPath<Texture2D>(AssetRoot+"Cut garden sward.jpg"));
            mat.SetTexture("_Meadow",AssetDatabase.LoadAssetAtPath<Texture2D>(AssetRoot+"Alpine meadow.jpg"));
            mat.SetTexture("_Gravel",AssetDatabase.LoadAssetAtPath<Texture2D>(AssetRoot+"Court gravel.jpg"));
            // The western mountain and surrounding forest belong exclusively to the sky.
            // All visible turf winds up against the estate wall in world space.
            EditorUtility.SetDirty(mat);Store(root,"Alpine meadow and gravel margin",ground,mat);
            EstateCourt(root,(x,z)=>Grade(x,z,out _,out _),oak,stone);
            PerimeterPool(root,outline);
            ParkBorders(root,(x,z)=>Grade(x,z,out _,out _),oak,stone,mat);
            PlantCourtTurf(root,outline,(x,z)=>Grade(x,z,out _,out _));

        }

        static void SouthParapet(Transform root,Material stone,Material plaster)
        {
            // The two ends turn back to the adjoining flank walls. Shared corner vertices
            // give the render skin and stone coping a closed mitre without a daylight slit.
            const float westReturn=-23.69f, eastReturn=-24.41f;
            var outside=new[]{new Vector3(-13.49f,0,westReturn),new Vector3(-13.49f,0,-27.96f),
                new Vector3(13.49f,0,-27.96f),new Vector3(13.49f,0,eastReturn)};
            var inside=new[]{new Vector3(-13.02f,0,westReturn),new Vector3(-13.02f,0,-27.52f),
                new Vector3(13.02f,0,-27.52f),new Vector3(13.02f,0,eastReturn)};
            var walls=new MeshDraft();var coping=new MeshDraft();
            void Band(MeshDraft mesh,float low,float high,bool lid)
            {
                var down=Vector3.up*low;var up=Vector3.up*high;
                for(int i=0;i<outside.Length-1;i++)
                {
                    var a=outside[i];var b=outside[i+1];var c=inside[i+1];var d=inside[i];
                    if(i==1){
                        var leftA=new Vector3(-1.32f,0,a.z);var leftD=new Vector3(-1.32f,0,d.z);
                        var rightB=new Vector3(1.32f,0,b.z);var rightC=new Vector3(1.32f,0,c.z);
                        mesh.Quad(a+down,a+up,leftA+up,leftA+down);mesh.Quad(leftD+down,leftD+up,d+up,d+down);
                        mesh.Quad(rightB+down,rightB+up,b+up,b+down);mesh.Quad(c+down,c+up,rightC+up,rightC+down);
                        if(lid){mesh.Quad(d+up,leftD+up,leftA+up,a+up);mesh.Quad(rightC+up,c+up,b+up,rightB+up);}
                        continue;
                    }
                    mesh.Quad(a+down,a+up,b+up,b+down);
                    mesh.Quad(c+down,c+up,d+up,d+down);
                    if(lid)mesh.Quad(d+up,c+up,b+up,a+up);
                }
                mesh.Quad(inside[0]+down,inside[0]+up,outside[0]+up,outside[0]+down);
                int end=outside.Length-1;
                mesh.Quad(outside[end]+down,outside[end]+up,inside[end]+up,inside[end]+down);
            }
            Band(walls,-.012f,SouthSill-.048f,false);
            Band(coping,SouthSill-.048f,SouthSill,true);
            Store(root,"South continuous spandrel",walls.Build(),plaster);
            Store(root,"South sill coping",coping.Build(),stone);
        }

        static void GlazedFacade(MeshDraft frame, MeshDraft glass, Vector3 start,Vector3 end,
            float sill,int bays,System.Func<float,float> head, RoofSection? structural=null)
        {
            for(int i=0;i<bays;i++)
            {
                float u=i/(float)bays,v=(i+1)/(float)bays;
                Vector3 Point(float t){
                    var p=Vector3.Lerp(start,end,t);
                    if(structural.HasValue)p.z=Mathf.Clamp(Mathf.Lerp(structural.Value.footprint.yMin,structural.Value.footprint.yMax,t),start.z,end.z);
                    return p+Vector3.up*sill;
                }
                Vector3 a=Point(u),b=Point(v);
                Vector3 c=b+Vector3.up*(head(v)-sill),d=a+Vector3.up*(head(u)-sill);
                glass.Quad(a,d,c,b);glass.Quad(b,c,d,a);
                if(!structural.HasValue||i%2!=0)Section(frame,a,d,.060f,.070f);
                Section(frame,a,b,.077f,.067f);Section(frame,d,c,.075f,.068f);
                if(i==bays-1&&!structural.HasValue)Section(frame,b,c,.06f,.07f);
            }
        }

        static void LandscapeWindows(Transform root,Material glass,Material metal)
        {
            var frame=new MeshDraft();var panes=new MeshDraft();
            foreach(int side in new[]{-1,1}){
                float start=side<0?-12.99f:1.32f,end=side<0?-1.32f:12.99f;
                GlazedFacade(frame,panes,new Vector3(start,0,-27.58f),new Vector3(end,0,-27.58f),SouthSill,5,
                    u=>GalleryVault.HeightAt(Mathf.Lerp(start,end,u))-.055f);
            }
            GlazedFacade(frame,panes,new Vector3(-1.32f,0,-27.58f),new Vector3(1.32f,0,-27.58f),2.80f,2,
                u=>GalleryVault.HeightAt(Mathf.Lerp(-1.32f,1.32f,u))-.055f);
            GlazedFacade(frame,panes,new Vector3(-12.98f,0,-27.58f),new Vector3(-12.98f,0,-7.08f),1.025f,10,u=>GalleryVault.HeightAt(-12.98f)-.055f,GalleryVault);
            GlazedFacade(frame,panes,new Vector3(25,0,-24f),new Vector3(25,0,-10f),.83f,6,u=>4.71f,new RoofSection(Rect.MinMaxRect(13.39f,-24.30f,25.37f,-9.70f),6,4.66f,.93f));
            Store(root,"Landscape window frames",frame.Build(),metal);
            Store(root,"Landscape window glass",panes.Build(),glass);
            root.Find("Landscape window glass").GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}