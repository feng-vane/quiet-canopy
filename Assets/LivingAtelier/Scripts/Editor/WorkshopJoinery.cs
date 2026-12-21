using System;
using UnityEditor;
using UnityEngine;

namespace Atelier.Authoring
{
    public static partial class ArchitectureRefinement
    {
        const float WorkshopDoorZ=-16.4f;

        // Dimensions are clear opening coordinates. The two leaves travel into the adjoining wall.
        static void WorkshopDoorway(Transform root, Material bronze, Renderer[] originals)
        {
            var keeper=root.GetComponent<Atelier.PavilionDaylight>();
            keeper.workshopDoor=Array.Find(originals,r=>r.name=="自由工坊 / 解锁门").gameObject;
            var wall=UnityEngine.Object.FindObjectOfType<Atelier.StudioEnvironment>();
            var wood=SurfaceScan("Shoji oiled pale timber","oak_veneer_01",new Color(.91f,.85f,.71f),1.1f,.13f,.65f);
            var paper=Finish("Shoji ivory washi","Plaster",new Color(.96f,.935f,.85f),.11f);
            paper.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(AssetRoot+"Washi fibres.png"));
            paper.SetColor("_EmissionColor",new Color(.058f,.054f,.043f));paper.EnableKeyword("_EMISSION");
            paper.SetFloat("_SpecularHighlights",0);paper.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            EditorUtility.SetDirty(paper);
            var pull=Finish("Shoji oxidised bronze","Metal",new Color(.19f,.17f,.13f),.36f);
            const float centre=WorkshopDoorZ;
            void Member(MeshDraft m,float z0,float z1,float y0,float y1,float depth,float x=13f)
            {
                var p=new Vector3(x,(y0+y1)*.5f,centre+z0);
                Section(m,p,p+Vector3.forward*(z1-z0),depth,y1-y0);
            }
            var fixedFrame=new MeshDraft();var upper=new MeshDraft();var upperPaper=new MeshDraft();
            foreach(int sign in new[]{-1,1}){
                float edge=sign*1.414f;
                Member(fixedFrame,edge-.026f,edge+.026f,.008f,3.945f,.162f);
            }
            Member(fixedFrame,-1.44f,1.44f,.003f,.015f,.143f);
            Member(fixedFrame,-1.44f,1.44f,2.32f,2.408f,.166f);
            Member(fixedFrame,-1.44f,1.44f,2.884f,2.948f,.162f);
            Member(upper,-1.44f,1.44f,2.947f,3.947f,.158f);
            Member(upperPaper,-1.39f,1.39f,2.408f,2.884f,.016f);
            for(int i=-12;i<=12;i++){
                float s=i*.107f;Member(fixedFrame,s-.008f,s+.008f,2.405f,2.888f,.044f);
            }
            Store(root,"Workshop timber casing and ranma",fixedFrame.Build(),wood);
            Store(root,"Workshop transom paper",upperPaper.Build(),paper);
            Store(root,"Workshop transom infill",upper.Build(),wall.warmPlaster);
            var faces=new System.Collections.Generic.List<Renderer>(wall.wallFaces){root.Find("Workshop transom infill").GetComponent<Renderer>()};
            wall.wallFaces=faces.ToArray();EditorUtility.SetDirty(wall);
            foreach(int sign in new[]{-1,1})
            {
                string name=sign<0?"Shoji south leaf":"Shoji north leaf";
                var wing=new GameObject(name).transform;
                wing.SetParent(root,false);
                var joinery=new MeshDraft();var backing=new MeshDraft();var inset=new MeshDraft();var socket=new MeshDraft();
                void Part(MeshDraft m,float z0,float z1,float y0,float y1,float d,float x=13f){
                    Member(m,sign<0?-z1:z0,sign<0?-z0:z1,y0,y1,d,x);
                }
                const float outer=1.396f,inner=.003f, rail=.056f;
                Part(joinery,inner,inner+rail,.018f,2.321f,.062f);
                Part(joinery,outer-rail,outer,.018f,2.321f,.062f);
                Part(joinery,inner+rail,outer-rail,.018f,.083f,.054f);
                Part(joinery,inner+rail,outer-rail,.315f,.362f,.060f);
                Part(joinery,inner+rail,outer-rail,2.269f,2.321f,.056f);
                Part(backing,inner+rail,outer-rail,.36f,2.270f,.012f);
                // A framed lower timber panel protects the paper near the floor.
                Part(joinery,inner+rail,outer-rail,.083f,.315f,.030f);
                for(int j=1;j<4;j++){
                    float z=Mathf.Lerp(inner+rail,outer-rail,j/4f);
                    Part(joinery,z-.007f,z+.007f,.362f,2.269f,.036f);
                }
                for(int j=1;j<6;j++){
                    float y=Mathf.Lerp(.362f,2.269f,j/6f);
                    Part(joinery,inner+rail,outer-rail,y-.0065f,y+.0065f,.031f);
                }
                foreach(int face in new[]{-1,1}){
                    float x=13f+face*.0325f;
                    Part(inset,.013f,.046f,.919f,1.039f,.005f,x);
                    Part(socket,.018f,.041f,.927f,1.031f,.002f,x+face*.0033f);
                }
                Store(wing,name+" timber",joinery.Build(),wood);
                Store(wing,name+" paper",backing.Build(),paper);
                Store(wing,name+" recessed pull",inset.Build(),bronze);
                Store(wing,name+" pull recess",socket.Build(),pull);
                if(sign<0)keeper.southLeaf=wing;else keeper.northLeaf=wing;
            }
            EditorUtility.SetDirty(keeper);
        }
    }
}
