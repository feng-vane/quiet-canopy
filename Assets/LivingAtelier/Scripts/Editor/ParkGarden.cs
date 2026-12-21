using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Atelier.Authoring
{
    public static partial class ArchitectureRefinement
    {
        static void ParkBorders(Transform root, Func<float,float,float> grade, Material oak, Material stone, Material lawn)
        {
            var rand=new System.Random(8241);
            float Range(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rand.NextDouble());
            var bank=new MeshDraft();var colors=new List<Color>();
            var planting=new GameObject("Wall foot shade planting").transform;planting.SetParent(root,false);
            var ids=new[]{"fern_02","shrub_03","grass_medium_01"};
            var forms=ids.Select(id=>AssetDatabase.LoadAssetAtPath<GameObject>(AssetRoot+"Woodland/"+id+".fbx").GetComponentsInChildren<MeshFilter>()).ToArray();
            var materials=ids.Select(id=>AssetDatabase.LoadAssetAtPath<Material>(AssetRoot+"Woodland/"+id+".mat")).ToArray();
            void Plant(int kind,Vector2 at,float size)
            {
                var f=forms[kind][rand.Next(forms[kind].Length)];
                var specimen=new GameObject(f.name);specimen.layer=2;specimen.transform.SetParent(planting,false);
                var src=f.transform.localToWorldMatrix;
                specimen.transform.SetPositionAndRotation(Site(at,grade(at.x,at.y)-.022f),
                    Quaternion.Euler(0,Range(0,360),0)*src.rotation);
                specimen.transform.localScale=src.lossyScale*size;
                specimen.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;specimen.AddComponent<MeshRenderer>().sharedMaterial=materials[kind];
            }
            for(int edge=0;edge<EstateBoundary.Length;edge++){
                var a=EstateBoundary[edge];var b=EstateBoundary[(edge+1)%EstateBoundary.Length];
                var d=(b-a).normalized;var inside=new Vector2(-d.y,d.x);
                float dist=Vector2.Distance(a,b);
                float Width(float along)=>1.44f+.28f*Mathf.Sin(along*.195f+edge*2)+.18f*Mathf.Cos(along*.29f-edge*.55f);
                Vector3 Soil(float along,bool outer){
                    var p=a+d*along+inside*(outer?Width(along):.29f);
                    return Site(p,grade(p.x,p.y)+(outer?.012f:.041f));
                }
                int strips=Mathf.CeilToInt(dist/.66f);
                for(int k=0;k<strips;k++){
                    float x0=dist*k/strips,x1=dist*(k+1)/strips;
                    if(edge==0 && Mathf.Abs((a+d*((x0+x1)*.5f)).x)<3.8f)continue;
                    bank.Quad(Soil(x0,false),Soil(x0,true),Soil(x1,true),Soil(x1,false));
                    var back=new Color(1,0,.59f);var front=new Color(1,0,.03f);
                    colors.AddRange(new[]{back,front,front,back,front,back});
                }
                for(float t=.4f;t<dist-.25f;t+=Range(.33f,.52f)){
                    var wallPoint=a+d*t;
                    if(edge==0 && Mathf.Abs(wallPoint.x)<3.8f)continue;
                    // Coherent drifts of a single species follow each stretch of wall.
                    float rhythm=Mathf.Sin(t*.19f+edge);
                    int kind=rhythm>-.02f?0:2;
                    float front=Width(t)-Range(.21f,.48f);
                    Plant(kind,wallPoint+inside*front,kind==0?Range(.36f,.53f):Range(.35f,.49f));
                    if(rhythm<.6f && rand.Next(3)!=0)
                        Plant(1,wallPoint+inside*Range(.49f,.77f),Range(.56f,.92f));
                }
            }
            var bed=bank.Build();bed.SetColors(colors);Store(root,"Continuous garden wall border",bed,lawn);
            var timber=new MeshDraft(); var piers=new MeshDraft();
            void Seat(Vector3 middle, Vector3 axis)
            {
                var across=Vector3.Cross(axis,Vector3.up);
                for(int n=0;n<5;n++)
                {
                    var p=middle+across*(n-2)*.090f+Vector3.up*.414f;
                    Section(timber,p-axis*1.37f,p+axis*1.37f,.080f,.075f);
                }
                foreach(float u in new[]{-.94f,.94f}){
                    var p=middle+axis*u;
                    Section(piers,p+Vector3.down*.08f,p+Vector3.up*.382f,.28f,.40f);
                }
            }
            Seat(new Vector3(-17.28f,grade(-17.28f,-26.1f),-26.1f),Vector3.forward);
            Store(root,"Garden oak seats",timber.Build(),oak);
            Store(root,"Garden seat stone piers",piers.Build(),stone);
        }
    }
}
