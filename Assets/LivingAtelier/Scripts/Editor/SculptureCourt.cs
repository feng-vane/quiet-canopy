using UnityEditor;
using UnityEngine;

namespace Atelier.Authoring
{
    public static partial class ArchitectureRefinement
    {
        static void SculptureCourt(Transform root,Material stone)
        {
            const float left=-19.41f,right=-15.65f,near=-23.68f,far=-11.88f,lip=-.124f;
            var coping=new MeshDraft();var lining=new MeshDraft();
            void Edge(Vector3 a,Vector3 b,Vector3 inward)
            {
                int courses=Mathf.CeilToInt(Vector3.Distance(a,b)/1.11f);
                for(int i=0;i<courses;i++){
                    var first=Vector3.Lerp(a,b,(i+.003f)/courses);
                    var last=Vector3.Lerp(a,b,(i+.997f)/courses);
                    var inset=inward*.138f;
                    coping.Quad(first,last,last+inset,first+inset);
                    coping.Quad(first,first+Vector3.down*.20f,last+Vector3.down*.20f,last);
                    coping.Quad(first+inset,last+inset,last+inset+Vector3.down*.12f,first+inset+Vector3.down*.12f);
                }
                lining.Quad(a+inward*.13f+Vector3.down*.034f,b+inward*.13f+Vector3.down*.034f,
                    b+inward*.13f+Vector3.down*.28f,a+inward*.13f+Vector3.down*.28f);
            }
            var sw=new Vector3(left,lip,near);var nw=new Vector3(left,lip,far);
            var se=new Vector3(right,lip,near);var ne=new Vector3(right,lip,far);
            Edge(sw,nw,Vector3.right);Edge(ne,se,Vector3.left);
            Edge(nw+Vector3.right*.138f,ne+Vector3.left*.138f,Vector3.back);
            Edge(se+Vector3.left*.138f,sw+Vector3.right*.138f,Vector3.forward);
            Store(root,"Reflecting basin honed coping",coping.Build(true),Limestone("Charcoal basin limestone",new Color(.45f,.47f,.45f)));
            Store(root,"Reflecting basin dark lining",lining.Build(true),Finish("Basin inner stone","Stone",new Color(.22f,.26f,.24f),.39f));
            var water=new MeshDraft();float y=Atelier.CourtWaterReflection.SurfaceHeight;
            water.Quad(new Vector3(left+.133f,y,near+.133f),new Vector3(left+.133f,y,far-.133f),
                new Vector3(right-.133f,y,far-.133f),new Vector3(right-.133f,y,near+.133f));
            string path=AssetRoot+"Reflecting water.mat";
            var waterMat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!waterMat){waterMat=new Material(Shader.Find("Atelier/Court reflecting water"));AssetDatabase.CreateAsset(waterMat,path);}
            Store(root,"West reflecting water",water.Build(),waterMat);
            var basin=root.Find("West reflecting water");basin.gameObject.layer=4;
            basin.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            basin.gameObject.AddComponent<Atelier.CourtWaterReflection>();

            // A single off-axis cast work catches the light on its folded rim. The hollow middle
            // frames the masonry while its lower return sinks into a stone-set bronze shoe.
            var casting=new MeshDraft();const int rings=128,sides=28;
            Vector3 Point(int i,int j){
                float u=i*2*Mathf.PI/rings,v=j*2*Mathf.PI/sides;
                float sn=Mathf.Sin(u),cs=Mathf.Cos(u);
                var axis=new Vector3(sn*.79f+(1-cs)*.205f,1.025f*(1-cs)+.065f*Mathf.Sin(2*u),.32f*sn+.15f*Mathf.Sin(2*u));
                var outwards=new Vector3(sn,-cs,.14f*sn).normalized;
                var tangent=new Vector3(.79f*cs+.205f*sn,1.025f*sn+.13f*Mathf.Cos(2*u),.32f*cs+.30f*Mathf.Cos(2*u)).normalized;
                var depth=Vector3.Cross(tangent,outwards).normalized;
                float ribbon=.238f+.154f*Mathf.Sin(u+.18f)+.11f*(.5f+.5f*cs);
                float thickness=.125f+.063f*(.5f+.5f*Mathf.Cos(u-.77f));
                var twist=Quaternion.AngleAxis(43*Mathf.Sin(u-.45f)+14*Mathf.Cos(u*2),tangent);
                float ridge=Mathf.Sign(Mathf.Cos(v))*Mathf.Pow(Mathf.Abs(Mathf.Cos(v)),.67f);
                float cheek=Mathf.Sign(Mathf.Sin(v))*Mathf.Pow(Mathf.Abs(Mathf.Sin(v)),.72f);
                return axis+twist*(outwards*ribbon*ridge+depth*thickness*cheek);
            }
            for(int i=0;i<rings;i++)for(int j=0;j<sides;j++)
                casting.Quad(Point(i,j),Point(i,(j+1)%sides),Point((i+1)%rings,(j+1)%sides),Point((i+1)%rings,j));
            var mat=AssetDatabase.LoadAssetAtPath<Material>(AssetRoot+"Hand rubbed sculpture bronze.mat");
            var bronzeShader=Shader.Find("Atelier/Cast garden bronze");
            if(!mat){mat=new Material(bronzeShader);AssetDatabase.CreateAsset(mat,AssetRoot+"Hand rubbed sculpture bronze.mat");}
            mat.shader=bronzeShader;EditorUtility.SetDirty(mat);
            var mesh=casting.Build(false,true);
            float lowest=mesh.bounds.min.y;
            Store(root,"South bronze aperture",mesh,mat);
            var work=root.Find("South bronze aperture");
            work.SetPositionAndRotation(new Vector3(5.25f,-.142f-lowest,-32.43f),Quaternion.Euler(0,-17,0));
            var plinth=new MeshDraft();
            var at=new Vector3(5.41f,-.179f,-32.40f);
            Section(plinth,at-Vector3.right*1.43f,at+Vector3.right*1.43f,1.28f,.182f);
            var footing=at+Vector3.down*.177f;
            Section(plinth,footing-Vector3.right*1.40f,footing+Vector3.right*1.40f,1.24f,.21f);
            Store(root,"Bronze sculpture stone socle",plinth.Build(true),stone);
        }
    }
}
