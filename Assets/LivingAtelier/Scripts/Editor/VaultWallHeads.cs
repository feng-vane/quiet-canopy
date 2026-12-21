using System.Linq;
using UnityEngine;
using UnityEditor;

namespace Atelier.Authoring
{
    public static partial class ArchitectureRefinement
    {
        // Every pane is planar between two glazing bars. Wall cuts use those same chords.
        readonly struct RoofSection
        {
            public readonly Rect footprint;
            public readonly int spans;
            readonly float spring, rise;

            public RoofSection(Rect footprint, int spans, float spring, float rise)
            {
                this.footprint=footprint;this.spans=spans;this.spring=spring;this.rise=rise;
            }
            public float X(int bar)=>Mathf.Lerp(footprint.xMin,footprint.xMax,bar/(float)spans);
            public float Height(int bar)
            {
                float u=bar/(float)spans;return spring+4f*rise*u*(1f-u);
            }
            public float HeightAt(float x)
            {
                float p=Mathf.InverseLerp(footprint.xMin,footprint.xMax,x)*spans;
                int bar=Mathf.Min(Mathf.FloorToInt(p),spans-1);
                return Mathf.Lerp(Height(bar),Height(bar+1),p-bar);
            }
        }

        static readonly RoofSection GalleryVault=new RoofSection(Rect.MinMaxRect(-13.39f,-27.85f,13.39f,-7.06f),12,4.75f,1.55f);
        static readonly RoofSection ResidentialVault=new RoofSection(Rect.MinMaxRect(-9.30f,-7.06f,9.30f,7.10f),8,4.65f,1.12f);

        // A solid masonry head with room and gallery faces, reveals, soffit and raking top.
        // The top beds 4 mm into the inside lite, beneath the exterior glazing cap.
        static void WallHead(MeshDraft mesh, RoofSection roof, float left, float right, float front, float back, float bottom)
        {
            float x=left;
            for(int i=1;i<=roof.spans;i++)
            {
                float end=Mathf.Min(right,roof.X(i));if(end<=x+.0001f)continue;
                var a=new Vector3(x,bottom,front);var b=new Vector3(end,bottom,front);
                var c=new Vector3(end,bottom,back);var d=new Vector3(x,bottom,back);
                float h0=roof.HeightAt(x)+.004f,h1=roof.HeightAt(end)+.004f;
                var A=new Vector3(x,h0,front);var B=new Vector3(end,h1,front);
                var C=new Vector3(end,h1,back);var D=new Vector3(x,h0,back);
                mesh.Quad(a,A,B,b);mesh.Quad(d,c,C,D);
                mesh.Quad(A,D,C,B);mesh.Quad(a,b,c,d);
                if(x==left)mesh.Quad(a,d,D,A);
                if(end==right)mesh.Quad(b,B,C,c);
                x=end;
                if(x>=right)break;
            }
        }

        const float LiningUnderside=.138f;
        static void ResidentialCeilings(Transform root,Material plaster,Material oak)
        {
            var panels=new MeshDraft();var rails=new MeshDraft();var roof=ResidentialVault;
            var bounds=roof.footprint;
            float front=bounds.yMin+.075f,back=bounds.yMax-.105f;
            foreach(int side in new[]{-1,1})
            {
                float windowEdge=side*8.22f,wallEdge=side<0?-2.54f:2.57f;
                float west=Mathf.Min(windowEdge,wallEdge),east=Mathf.Max(windowEdge,wallEdge);
                for(int i=0;i<roof.spans;i++)
                {
                    float x=Mathf.Max(west,roof.X(i)),end=Mathf.Min(east,roof.X(i+1));
                    if(end<=x)continue;
                    var a=new Vector3(x,roof.HeightAt(x)-LiningUnderside,front);
                    var b=new Vector3(end,roof.HeightAt(end)-LiningUnderside,front);
                    var c=new Vector3(end,b.y,back);var d=new Vector3(x,a.y,back);
                    var t=Vector3.up*.054f;
                    panels.Quad(a,b,c,d);panels.Quad(a+t,d+t,c+t,b+t);
                    panels.Quad(a,a+t,b+t,b);panels.Quad(d,c,c+t,d+t);
                    if(x==west)panels.Quad(a,d,d+t,a+t);
                    if(end==east)panels.Quad(b,b+t,c+t,c);
                }
                // A timber trimmer receives the exposed panel edge beside the strip of roof glass.
                // Its top intersects the lining, and both ends bear on the transverse gable walls.
                float h=roof.HeightAt(windowEdge)-LiningUnderside-.008f;
                Section(rails,new Vector3(windowEdge,h,front),new Vector3(windowEdge,h,back),.095f,.105f);
                float plate=roof.HeightAt(wallEdge)-LiningUnderside-.045f;
                Section(rails,new Vector3(wallEdge,plate,front),new Vector3(wallEdge,plate,back),.235f,.16f);
            }
            Store(root,"Residential vaulted ceiling lining",panels.Build(),plaster,true);
            Store(root,"Residential vault bearing plates",rails.Build(),oak,true);
        }

        static void EncloseResidentialWalls(Transform root,Renderer[] originals)
        {
            Bounds Wall(string name)=>originals.Single(r=>r.name==name).bounds;
            var frontWalls=originals.Where(r=>r.name=="展馆 / 北翼").OrderBy(r=>r.bounds.center.x).ToArray();
            var west=frontWalls[0].bounds;var east=frontWalls[1].bounds;
            float join=GalleryVault.footprint.yMax;
            const float lap=.004f, lintel=3.40f;
            var gallery=new MeshDraft();var south=new MeshDraft();var sidewalls=new MeshDraft();var north=new MeshDraft();
            // Set the gallery face just behind the front edge of its end beam. The lower study
            // vault meets its opposite face; the difference between the two crowns is solid.
            void Front(float left,float right,float y)=>WallHead(gallery,GalleryVault,left,right,join-.052f,join,y);
            Front(GalleryVault.footprint.xMin,west.max.x,west.max.y-lap);
            Front(west.max.x,east.min.x,lintel);
            Front(east.min.x,GalleryVault.footprint.xMax,east.max.y-lap);

            var sw=Wall("Entry wall west");var se=Wall("Entry wall east");
            void Entrance(float left,float right,float y)=>WallHead(south,ResidentialVault,left,right,join,sw.max.z-.020f,y);
            Entrance(ResidentialVault.footprint.xMin,sw.max.x,sw.max.y-lap);
            Entrance(sw.max.x,se.min.x,lintel);
            Entrance(se.min.x,ResidentialVault.footprint.xMax,se.max.y-lap);

            // All three partitions continue above the existing door heads; their openings
            // retain the original width and height. The rear cross-wall separates the two west rooms.
            foreach(string name in new[]{"客厅侧墙","书房侧墙","休闲室侧墙"})
            {
                var first=Wall(name+" south");var last=Wall(name+" north");
                WallHead(sidewalls,ResidentialVault,first.min.x+.002f,first.max.x-.002f,
                    first.min.z<0?sw.max.z-.024f:first.min.z,
                    last.max.z>6?Wall("Gallery wing").min.z+.024f:last.max.z,first.max.y-lap);
            }
            var partition=Wall("客厅书房分隔");
            WallHead(sidewalls,ResidentialVault,partition.min.x,partition.max.x,partition.min.z+.002f,partition.max.z-.002f,partition.max.y-lap);
            foreach(var header in originals.Where(r=>r.name=="Clerestory header"))
            {
                var h=header.bounds;
                WallHead(sidewalls,ResidentialVault,h.center.x-.083f,h.center.x+.083f,
                    sw.max.z-.024f,ResidentialVault.footprint.yMax-.045f,h.max.y-lap);
            }

            var nw=Wall("Gallery wing");var ne=Wall("Atelier wing");var window=Wall("Header over landscape");
            void Rear(float left,float right,float y)=>WallHead(north,ResidentialVault,left,right,nw.min.z+.016f,ResidentialVault.footprint.yMax-.045f,y);
            Rear(ResidentialVault.footprint.xMin,nw.max.x,nw.max.y-lap);
            Rear(nw.max.x,ne.min.x,window.max.y-lap);
            Rear(ne.min.x,ResidentialVault.footprint.xMax,ne.max.y-lap);

            var environment=Object.FindObjectOfType<Atelier.StudioEnvironment>();
            var faces=environment.wallFaces.Where(r=>r).ToList();
            void Install(string name,MeshDraft draft)
            {
                Store(root,name,draft.Build(),frontWalls[0].sharedMaterial);
                faces.Add(root.Find(name).GetComponent<Renderer>());
            }
            Install("Gallery arched portal wall",gallery);
            Install("Residential entrance gable",south);
            Install("Residential partition heads",sidewalls);
            Install("Residential rear gable",north);
            environment.wallFaces=faces.ToArray();EditorUtility.SetDirty(environment);
        }
    }
}
