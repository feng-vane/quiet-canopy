using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        IEnumerator VerifyLuminaire(string name,Vector3 stand,Vector3 target,Light[] sources)
        {
            Stage(stand,target);a.ShowCaptureInterface(false);yield return Frames(5);
            var camera=a.eye;var previous=camera.targetTexture;var active=RenderTexture.active;
            const int width=768,height=432;
            var buffer=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
            var image=new Texture2D(width,height,TextureFormat.RGB24,false);
            var folder=Path.Combine(output,"灯光对照");Directory.CreateDirectory(folder);
            try
            {
                Color32[] dark=null;
                foreach(bool lit in new[]{false,true})
                {
                    foreach(var light in sources)light.enabled=lit;
                    camera.targetTexture=buffer;camera.Render();RenderTexture.active=buffer;
                    image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
                    File.WriteAllBytes(Path.Combine(folder,name+(lit?"_开灯.png":"_关灯.png")),image.EncodeToPNG());
                    var pixels=image.GetPixels32();
                    if(!lit){dark=pixels;continue;}
                    int changed=0,strong=0;
                    for(int y=height/6;y<height*5/6;y++)
                    for(int x=width/6;x<width*5/6;x++)
                    {
                        int k=y*width+x;
                        float delta=(pixels[k].r-dark[k].r)*.2126f+(pixels[k].g-dark[k].g)*.7152f+(pixels[k].b-dark[k].b)*.0722f;
                        if(delta>5)changed++;
                        if(delta>13)strong++;
                    }
                    Check(changed>1100&&strong>220,"实景开关灯产生可见受光面 / "+name+" / 提亮像素 "+changed+" / 强亮像素 "+strong);
                }
            }
            finally
            {
                foreach(var light in sources)light.enabled=true;
                camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(buffer);Destroy(image);
                a.ShowCaptureInterface(true);
            }
        }
    }
}
