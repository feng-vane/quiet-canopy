using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Atelier
{
    public static class CaptureService
    {
        public static IEnumerator Frame(StudioApp app,string file,bool ui,Action<string> done)
        {
            bool visible=app.Hud.Canvas.enabled;app.Hud.Canvas.enabled=ui;
            yield return new WaitForEndOfFrame();
            Texture2D tex=null;string error=null;
            try
            {
                tex=ScreenCapture.CaptureScreenshotAsTexture();
                float lo=1,hi=0;
                for(int yy=1;yy<12;yy++)for(int xx=1;xx<16;xx++)
                {var v=tex.GetPixel(xx*tex.width/16,yy*tex.height/12).grayscale;lo=Mathf.Min(lo,v);hi=Mathf.Max(hi,v);}
                if(hi-lo<.013f)throw new InvalidDataException("没有捕获到可见画面。请将程序窗口切到前台，再试一次。");
                Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllBytes(file,tex.EncodeToPNG());
                var cam=app.mainCamera;
                var meta=new CaptureRecord{utc=DateTime.UtcNow.ToString("O"),source=Application.isEditor?"Editor Game View final frame":"Windows Player final frame",
                    scene=SceneManager.GetActiveScene().path,version=Application.version,position=cam.transform.position,euler=cam.transform.eulerAngles,
                    fov=cam.fieldOfView,environment=app.Displayed.environmentPresetId,ui=ui,width=tex.width,height=tex.height};
                File.WriteAllText(Path.ChangeExtension(file,"json"),JsonUtility.ToJson(meta,true));
            }
            catch(Exception e){error=StudioLanguage.FileProblem(e);}
            finally{if(tex)UnityEngine.Object.Destroy(tex);app.Hud.Canvas.enabled=visible;}
            done?.Invoke(error);
        }
        [Serializable] class CaptureRecord
        {public string utc,source,scene,version,environment;public Vector3 position,euler;public float fov;public bool ui;public int width,height;}
    }
}
