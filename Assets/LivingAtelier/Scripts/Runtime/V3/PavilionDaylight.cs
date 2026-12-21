using UnityEngine;
using UnityEngine.Rendering;

namespace Atelier
{
    [DefaultExecutionOrder(-60)]
    public sealed class PavilionDaylight : MonoBehaviour
    {
        public Material panorama,guideOutline;
        public ReflectionProbe gallery;
        public Light[] eveningAccents,gardenAccents;
        float[] gardenOutput;
        float[] eveningOutput;
        float lastEvening=-1;
        public GameObject workshopDoor;
        public Transform southLeaf,northLeaf;
        float openFraction;
        void SetWorkshopOpening(float opening)
        {
            float travel=1.42f*Mathf.SmoothStep(0,1,opening);
            southLeaf.localPosition=Vector3.back*travel;
            northLeaf.localPosition=Vector3.forward*travel;
        }
        StudioEnvironment environment;
        float lastExposure=-10, nextUpdate;
        void Awake()
        {
            if(eveningAccents!=null)
            {
                eveningOutput=new float[eveningAccents.Length];
                for(int i=0;i<eveningAccents.Length;i++)
                {
                    eveningOutput[i]=eveningAccents[i].intensity;
                    eveningAccents[i].enabled=false;
                }
            }
            if(gardenAccents!=null){
                gardenOutput=new float[gardenAccents.Length];
                for(int i=0;i<gardenOutput.Length;i++){gardenOutput[i]=gardenAccents[i].intensity;gardenAccents[i].enabled=false;}
            }
            environment=FindObjectOfType<StudioEnvironment>();

            if(environment){environment.DaylightTransmission=.70f;environment.PanoramaExposure=1.06f;if(panorama)environment.sky=panorama;}
        }
        void Start()
        {
            if(workshopDoor && southLeaf && northLeaf){openFraction=workshopDoor.activeSelf?0:1;SetWorkshopOpening(openFraction);}
        }
        void LateUpdate()
        {
            if(workshopDoor && southLeaf && northLeaf){
                float next=Mathf.MoveTowards(openFraction,workshopDoor.activeSelf?0:1,Time.deltaTime*1.15f);
                if(next!=openFraction){openFraction=next;SetWorkshopOpening(next);}
            }
            if(!environment||!environment.sky)return;
            float evening=environment.EveningBlend;
            if(eveningOutput!=null && evening!=lastEvening)
            {
                for(int i=0;i<eveningAccents.Length;i++)
                {
                    eveningAccents[i].enabled=evening>.003f;
                    eveningAccents[i].intensity=eveningOutput[i]*evening;
                }
                if(gardenOutput!=null)for(int i=0;i<gardenOutput.Length;i++){
                    gardenAccents[i].enabled=evening>.003f;gardenAccents[i].intensity=gardenOutput[i]*evening;
                }
                lastEvening=evening;
            }
            if(!gallery||Time.unscaledTime<nextUpdate)return;
            float exposure=environment.sky.GetFloat("_Exposure");
            if(Mathf.Abs(lastExposure-exposure)<.12f)return;
            gallery.RenderProbe();
            lastExposure=exposure;nextUpdate=Time.unscaledTime+2;
        }
    }
}