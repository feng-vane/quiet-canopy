using System.Collections.Generic;
using UnityEngine;

namespace Atelier.V2
{
    // The gallery quality presets support light cookies. Project the actual growing leaf triangles
    // into the lamp cone, retaining spill around the plant even on presets without local shadow maps.
    public sealed class FusionLampShadow : MonoBehaviour
    {
        const int Size=96;
        Texture2D cookie;
        readonly byte[] mask=new byte[Size*Size];
        readonly Color32[] pixels=new Color32[Size*Size];
        Vector2[] projected;
        public int ShadedTexels{get;private set;}
        static float Side(Vector2 a,Vector2 b,Vector2 p)=>(b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x);
        public void UpdateLeaves(Light head,List<Vector3> leaves,List<int>[] surfaces,Transform plant)
        {
            if(!cookie){cookie=new Texture2D(Size,Size,TextureFormat.RGBA32,false,true){name="活叶柔影",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};head.cookie=cookie;}
            if(projected==null||projected.Length<leaves.Count)projected=new Vector2[Mathf.NextPowerOfTwo(Mathf.Max(1,leaves.Count))];
            var lampFromPlant=head.transform.worldToLocalMatrix*plant.localToWorldMatrix;
            float focal=.5f/Mathf.Tan(Mathf.Deg2Rad*head.spotAngle*.5f);
            for(int i=0;i<leaves.Count;i++)
            {
                var v=lampFromPlant.MultiplyPoint3x4(leaves[i]);
                projected[i]=new Vector2(.5f+v.x*focal/Mathf.Max(.035f,v.z),.5f+v.y*focal/Mathf.Max(.035f,v.z))*Size;
            }
            System.Array.Clear(mask,0,mask.Length);
            for(int slot=1;slot<surfaces.Length;slot++)for(int i=0;i<surfaces[slot].Count;i+=3)
            {
                var face=surfaces[slot];var a=projected[face[i]];var b=projected[face[i+1]];var c=projected[face[i+2]];
                var min=Vector2.Min(a,Vector2.Min(b,c));var max=Vector2.Max(a,Vector2.Max(b,c));
                for(int y=Mathf.Max(0,Mathf.FloorToInt(min.y));y<=Mathf.Min(Size-1,Mathf.CeilToInt(max.y));y++)
                for(int x=Mathf.Max(0,Mathf.FloorToInt(min.x));x<=Mathf.Min(Size-1,Mathf.CeilToInt(max.x));x++)
                {
                    var p=new Vector2(x+.5f,y+.5f);float s=Side(a,b,p),t=Side(b,c,p),u=Side(c,a,p);
                    if((s>=0&&t>=0&&u>=0)||(s<=0&&t<=0&&u<=0))mask[y*Size+x]=1;
                }
            }
            ShadedTexels=0;
            for(int y=0;y<Size;y++)for(int x=0;x<Size;x++)
            {
                int i=y*Size+x;ShadedTexels+=mask[i];int sum=0;
                for(int j=-1;j<=1;j++)for(int k=-1;k<=1;k++)sum+=mask[Mathf.Clamp(y+j,0,Size-1)*Size+Mathf.Clamp(x+k,0,Size-1)]*(j==0?2:1)*(k==0?2:1);
                byte light=(byte)(255-sum*7);pixels[i]=new Color32(light,light,light,255);
            }
            cookie.SetPixels32(pixels);cookie.Apply(false,false);
        }
        void OnDestroy(){if(cookie)Destroy(cookie);}
    }
}
