using UnityEngine;
using UnityEngine.Rendering;

namespace Atelier
{
    public sealed class StudioEnvironment : MonoBehaviour
    {
        public Light sun;
        public Light[] accents;
        public Renderer[] wallFaces;
        public Material warmPlaster,softStone,sky;
        public AudioSource morningAir,duskAir;
        public float volume=.55f;
        public float DaylightTransmission { get; set; }=1f;
        public float PanoramaExposure { get; set; }=1f;
        public float EveningBlend => Mathf.SmoothStep(0f,1f,dusk);
        float dusk,target,nextBirdCall;
        readonly System.Random birdTiming=new System.Random();
        bool clockDriven;float dialElevation,dialAzimuth,dialIntensity,dialWarmth;
        public void Apply(DesignDocument state,bool instant=false)
        {
            target=state.environmentPresetId=="Dusk"?1:0;
            Clock(state);
            if(instant)dusk=target;
            foreach(var r in wallFaces)r.sharedMaterial=state.wallFinishId=="Warm Plaster"?warmPlaster:softStone;
            Paint();
        }
        void Update()
        {
            if(!clockDriven&&!Mathf.Approximately(dusk,target)){dusk=Mathf.MoveTowards(dusk,target,Time.unscaledDeltaTime/1.55f);Paint();}
            AudioListener.volume=Mathf.Clamp01(volume);
            if(!morningAir||!duskAir)return;
            morningAir.volume=.32f*(1-dusk);
            duskAir.volume=.23f*dusk;
            if(Time.unscaledTime<nextBirdCall)return;
            var source=dusk>.5f?duskAir:morningAir;
            if(volume>.001f && source.clip)source.Play();
            nextBirdCall=Time.unscaledTime+Mathf.Lerp(24f,39f,dusk)+(float)birdTiming.NextDouble()*18f;
        }
        public void Clock(DesignDocument state)
        {
            var g=state.garden;clockDriven=state.schemaVersion==3&&g!=null&&g.days>g.lightOrigin+.0000001;
            if(!clockDriven)return;
            double phase=(g.days-g.lightOrigin+(state.environmentPresetId=="Dusk"?.50:0))%1;
            // A phase just below 1 can round up in single precision. Pick the interval before converting.
            double segment=phase*cycle.Length;int i=Mathf.Min((int)segment,cycle.Length-1);
            float f=Mathf.SmoothStep(0,1,(float)(segment-i));
            var a=cycle[i];var b=cycle[(i+1)%cycle.Length];
            dialElevation=Mathf.Lerp(a.x,b.x,f);dialAzimuth=Mathf.LerpAngle(a.y,b.y,f);
            dialIntensity=Mathf.Lerp(a.z,b.z,f);dialWarmth=Mathf.Lerp(a.w,b.w,f);
            dusk=dialWarmth;Paint();
        }
        static readonly Vector4[] cycle={new Vector4(49,-39,2.15f,0),new Vector4(74,18,2.32f,.06f),new Vector4(14,-72,.63f,1),new Vector4(5,-116,.25f,1)};
        void Paint()
        {
            float t=Mathf.SmoothStep(0,1,dusk);
            sun.transform.rotation=Quaternion.Euler(Mathf.Lerp(49,14,t),Mathf.Lerp(-39,-72,t),0);
            sun.intensity=Mathf.Lerp(2.15f,.63f,t);
            sun.shadows=LightShadows.Soft;sun.shadowStrength=.73f;
            sun.color=Color.Lerp(new Color(1,.934f,.82f),new Color(1,.61f,.40f),t);
            if(clockDriven){sun.transform.rotation=Quaternion.Euler(dialElevation,dialAzimuth,0);sun.intensity=dialIntensity;}
            float transmission=Mathf.Lerp(DaylightTransmission,1f,t);
            sun.intensity*=transmission;
            float ambient=Mathf.Sqrt(transmission);
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=ambient*Color.Lerp(new Color(.82f,.88f,.92f),new Color(.40f,.45f,.57f),t);
            RenderSettings.ambientEquatorColor=ambient*Color.Lerp(new Color(.63f,.62f,.54f),new Color(.38f,.35f,.35f),t);
            RenderSettings.ambientGroundColor=ambient*Color.Lerp(new Color(.41f,.39f,.34f),new Color(.23f,.22f,.25f),t);
            RenderSettings.fogColor=Color.Lerp(new Color(.79f,.83f,.80f),new Color(.48f,.48f,.53f),t);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.0065f;
            foreach(var light in accents)light.intensity=Mathf.Lerp(.65f,3.5f,t);
            if(sky&&sky.HasProperty("_SkyTint")){sky.SetColor("_SkyTint",Color.Lerp(new Color(.60f,.68f,.70f),new Color(.35f,.40f,.57f),t));sky.SetFloat("_Exposure",transmission*Mathf.Lerp(.9f,.53f,t));}
            else if(sky){sky.SetColor("_Tint",Color.Lerp(new Color(.54f,.55f,.55f),new Color(.45f,.42f,.43f),t));sky.SetFloat("_Exposure",PanoramaExposure*transmission*Mathf.Lerp(.80f,.39f,t));}
        }
        void Awake()
        {
            AudioListener.volume=Mathf.Clamp01(volume);
            nextBirdCall=Time.unscaledTime+12f;
            foreach(var air in new[]{morningAir,duskAir})
                if(air){air.playOnAwake=false;air.loop=false;air.Stop();}
            if(sky){sky=new Material(sky);RenderSettings.skybox=sky;}
        }
        void OnDestroy(){if(Application.isPlaying){AudioListener.volume=1f;if(sky)Destroy(sky);}}
    }
}
