using System;
using UnityEngine;

namespace Atelier.Authoring
{
    public static partial class ArchitectureRefinement
    {
        // Hand-split limestone facing between the piers. The continuous wall remains behind
        // the lime joints; stones turn the light with clipped arrises and unequal face depths.
        static void CourtWallFacing(Transform root)
        {
            var batches=new[]{new MeshDraft(),new MeshDraft(),new MeshDraft(),new MeshDraft()};
            var mortar=new MeshDraft();
            var random=new System.Random(41182);
            float R(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)random.NextDouble());
            for(int edge=0;edge<EstateBoundary.Length;edge++)
            {
                var a=EstateBoundary[edge];var b=EstateBoundary[(edge+1)%EstateBoundary.Length];
                var dir=(b-a).normalized;var normal=new Vector2(-dir.y,dir.x);
                float span=Vector2.Distance(a,b),crown=3.20f+(edge==0?.16f:edge==4?.08f:0);
                int bays=Mathf.RoundToInt(span/5.8f);
                Vector3 P(float along,float y,float depth)=>Site(a+dir*along+normal*depth,y);
                mortar.Quad(P(0,.024f,.298f),P(span,.024f,.298f),P(span,crown-.098f,.298f),P(0,crown-.098f,.298f));
                for(int bay=0;bay<bays;bay++)
                {
                    float start=bay*span/bays+.35f,end=(bay+1)*span/bays-.35f;
                    int rows=10;
                    var beds=new float[rows+1,6];
                    for(int row=0;row<=rows;row++){
                        float h=Mathf.Lerp(.031f,crown-.09f,row/(float)rows);
                        float shift=row==0||row==rows?0:R(-.042f,.042f);
                        for(int k=0;k<6;k++)beds[row,k]=h+shift+(row==0||row==rows?0:R(-.026f,.026f));
                    }
                    float Bed(int row,float s){
                        float u=Mathf.Clamp01((s-start)/(end-start))*5;
                        int k=Mathf.Min(4,(int)u);return Mathf.Lerp(beds[row,k],beds[row,k+1],u-k);
                    }
                    for(int row=0;row<rows;row++)
                    {
                        float left=start;
                        while(left<end-.02f)
                        {
                            float right=Mathf.Min(end,left+R(.37f,.91f));
                            if(end-right<.28f)right=end;
                            float l=left+.004f,r=right-.004f;
                            float y0=Bed(row,l)+.006f,y1=Bed(row,r)+.006f;
                            float h0=Bed(row+1,l)-.005f,h1=Bed(row+1,r)-.005f;
                            float mid=Mathf.Lerp(l,r,R(.32f,.65f));
                            float midTop=Mathf.Lerp(l,r,R(.34f,.61f));
                            // Long beds break at shallow spalls. Opposite beds are cut independently.
                            var contour=new[]{new Vector2(l+R(.006f,.024f),y0),new Vector2(mid,Bed(row,mid)+R(.006f,.016f)),
                                new Vector2(r-R(.008f,.028f),y1),new Vector2(r,y1+R(.008f,.027f)),
                                new Vector2(r-R(.001f,.009f),(y1+h1)*.50f),new Vector2(r,h1-R(.006f,.021f)),
                                new Vector2(r-R(.005f,.030f),h1),new Vector2(midTop,Bed(row+1,midTop)-R(.005f,.018f)),
                                new Vector2(l+R(.006f,.032f),h0),new Vector2(l,h0-R(.006f,.023f)),
                                new Vector2(l+R(.001f,.010f),(y0+h0)*.50f),new Vector2(l,y0+R(.008f,.023f))};
                            var centre=new Vector2((l+r)*.5f,(y0+y1+h0+h1)*.25f);
                            float depth=R(.308f,.336f);
                            var face=batches[random.Next(batches.Length)];
                            var shoulder=new Vector3[contour.Length];var front=new Vector3[contour.Length];
                            for(int k=0;k<contour.Length;k++){
                                var q=contour[k];var inset=Vector2.MoveTowards(q,centre,R(.006f,.019f));
                                shoulder[k]=P(q.x,q.y,depth-R(.009f,.017f));
                                front[k]=P(inset.x,inset.y,depth+R(-.006f,.006f));
                            }
                            var middle=P(centre.x,centre.y,depth+R(0,.006f));
                            for(int k=0;k<contour.Length;k++){
                                int n=(k+1)%contour.Length;var q=contour[k];var t=contour[n];
                                face.Quad(P(q.x,q.y,.280f),P(t.x,t.y,.280f),shoulder[n],shoulder[k]);
                                face.Quad(shoulder[k],shoulder[n],front[n],front[k]);
                                face.Triangle(front[k],front[n],middle);
                            }
                            left=right;
                        }
                    }
                }
            }
            Store(root,"Recessed lime joints",mortar.Build(),Finish("Warm lime pointing","Plaster",new Color(.49f,.465f,.42f),.13f));
            Color[] colours={new Color(.84f,.83f,.78f),new Color(.78f,.78f,.74f),new Color(.79f,.75f,.68f),new Color(.88f,.85f,.79f)};
            for(int i=0;i<batches.Length;i++){
                string name="Split limestone "+(i+1);
                var stone=SurfaceScan(name,"split_quarry_face",colours[i],1.69f,.78f,1f);
                stone.SetTextureOffset("_BaseMap",new Vector2(.317f*i,.213f*i));
                Store(root,name,batches[i].Build(),stone);
            }
        }
    }
}
