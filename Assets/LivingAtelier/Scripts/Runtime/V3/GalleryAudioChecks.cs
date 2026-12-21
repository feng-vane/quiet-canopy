using System.Collections;
using UnityEngine;

namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        IEnumerator GalleryAudioRoute()
        {
            var env=a.environment;
            var air=new[]{env.morningAir,env.duskAir};
            foreach(var source in air)
                Check(source && !source.loop && !source.playOnAwake && source.clip.length<4 && !source.isPlaying,
                    "入场没有持续循环的环境声 / "+source.name);
            foreach(var v in a.GetComponentsInChildren<AudioSource>())
                if(v.name=="器物接触"||v.name=="水流落土")Check(!v.isPlaying&&!v.playOnAwake,"交互声源入场静止");
            Check(GalleryFoley.Surface(a.Catalog["A01"],false)=="wood"&&GalleryFoley.Surface(a.Catalog["F02"],false)=="stone"&&
                GalleryFoley.Surface(a.Catalog["P02"],true)=="leaf"&&GalleryFoley.Surface(a.Catalog["P02"],false)=="clay"&&
                GalleryFoley.Surface(a.Catalog["A05"],true)=="linen","不同材质及抓取、落位使用对应音色");
            var samples=new float[1024];
            float peak=0;
            IEnumerator Measure(float seconds)
            {
                peak=0;
                float until=Time.realtimeSinceStartup+seconds;
                while(Time.realtimeSinceStartup<until)
                {
                    AudioListener.GetOutputData(samples,0);
                    foreach(var value in samples)peak=Mathf.Max(peak,Mathf.Abs(value));
                    yield return null;
                }
            }
            yield return Measure(1f);
            Check(peak<.00004f,"白天静置时主混音为静音 / peak "+peak.ToString("F7"));
            yield return new WaitUntil(()=>env.morningAir.isPlaying);
            yield return Measure(1.8f);
            Check(peak>.00006f,"自然调度的白天鸟声到达主混音 / peak "+peak.ToString("F7"));
            yield return new WaitForSecondsRealtime(3.5f);
            yield return Measure(.5f);
            Check(peak<.00004f&&!env.morningAir.isPlaying,"录音结束后还原安静间隔");
            a.Commit(d=>d.environmentPresetId="Dusk");yield return new WaitForSecondsRealtime(2f);
            yield return Measure(.55f);Check(peak<.00004f,"傍晚静置时主混音为静音 / peak "+peak.ToString("F7"));
            env.duskAir.Play();yield return Measure(1.1f);
            Check(peak>.00006f,"傍晚鸟声到达主混音 / peak "+peak.ToString("F7"));
            env.volume=0;yield return new WaitForSecondsRealtime(.25f);
            yield return Measure(.6f);
            Check(peak<.00004f&&AudioListener.volume==0,"主音量归零时正在播放的声音也静音 / peak "+peak.ToString("F7"));
            env.volume=.55f;env.duskAir.Stop();yield return Frames(3);
            AudioSource.PlayClipAtPoint(a.waterSound,a.eye.transform.position,.4f);yield return Measure(.4f);
            Check(peak>.00006f,"恢复音量后浇水短音能听到 / peak "+peak.ToString("F7"));
        }
    }
}
