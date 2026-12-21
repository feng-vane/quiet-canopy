using System;
using System.IO;
using System.Collections;
using System.Globalization;
using UnityEngine;

namespace Atelier.V2
{
    // Only used by the opt-in walkthrough fixture. Capture the application's
    // final buffer, never the desktop or other windows.
    public sealed class SpatialFilm : MonoBehaviour
    {
        StreamWriter times;
        public void Begin(string directory,float framesPerSecond=10)
        {
            Directory.CreateDirectory(directory);
            times=new StreamWriter(Path.Combine(directory,"times.csv"),false);
            times.WriteLine("frame,realtime_seconds");StartCoroutine(Frames(directory,1/framesPerSecond));
        }
        IEnumerator Frames(string path,float interval)
        {
            float start=Time.realtimeSinceStartup,next=start;int n=0;
            while(n<2200)
            {
                if(Time.realtimeSinceStartup<next){yield return null;continue;}
                yield return new WaitForEndOfFrame();float now=Time.realtimeSinceStartup;
                var frame=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(path,$"frame{n:D5}.jpg"),frame.EncodeToJPG(83));Destroy(frame);
                times.WriteLine(n+","+((double)(now-start)).ToString("F4",CultureInfo.InvariantCulture));times.Flush();
                n++;next+=interval;if(next<now)next=now+interval;
            }
        }
        void OnDestroy(){times?.Dispose();}
    }
}
