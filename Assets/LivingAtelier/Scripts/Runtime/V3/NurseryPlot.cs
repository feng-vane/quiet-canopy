using UnityEngine;

namespace Atelier.V2
{
    [RequireComponent(typeof(Exhibit),typeof(BoxCollider))]
    public sealed class NurseryPlot : MonoBehaviour
    {
        public ItemDefinition definition;
        public Transform soil;
        public GameObject seedling;
        Transform foliage,previous;
        int visibleStage=-1,previousStage=-1;
        float emerged;
        public bool MatureShapeOpen=>visibleStage==(int)GrowthStage.Mature&&foliage&&!previous&&emerged>=.72f;
        public void Present(Accession record,bool instant=false)
        {
            float ratio=Mathf.Clamp01((float)(record?.age??0)/definition.botany.days);
            int stage=(int)BotanicalCycle.Stage(record,definition.botany.days);
            if(visibleStage!=stage)
            {
                if(previous&&stage==previousStage&&!instant)
                {
                    // Turn around inside a blend without replacing a partly visible silhouette.
                    var swap=foliage;foliage=previous;previous=swap;emerged=.72f-emerged;
                }
                else
                {
                    if(previous)DesignView.Retire(previous.gameObject);
                    previous=foliage;
                    if(visibleStage<0 && seedling && stage==0)foliage=seedling.transform;
                    else
                    {
                        if(visibleStage<0 && seedling)DesignView.Retire(seedling);
                        foliage=DesignView.Spawn(definition.stages[stage],soil).transform;
                    }
                    emerged=instant?.72f:0;
                }
                previousStage=visibleStage;visibleStage=stage;
                if(instant&&previous){DesignView.Retire(previous.gameObject);previous=null;}
                var col=GetComponent<BoxCollider>();var bounds=SpatialVisual.BoundsOf(foliage.gameObject);
                bounds.Encapsulate(transform.position+Vector3.up*.04f);
                col.center=transform.InverseTransformPoint(bounds.center);
                col.size=new Vector3(Mathf.Max(.20f,bounds.size.x+.035f),Mathf.Max(.20f,bounds.size.y+.025f),Mathf.Max(.20f,bounds.size.z+.035f));
            }
            emerged=Mathf.Min(.72f,emerged+Time.unscaledDeltaTime);
            float blend=Mathf.SmoothStep(0,1,emerged/.72f);
            float localFraction=stage==0?ratio*2:stage==1?(ratio-.5f)*2:1;
            float scale=Mathf.Lerp(.84f,1,localFraction);
            foliage.localScale=Vector3.one*(previous?Mathf.Lerp(.08f,scale,blend):scale);
            if(previous)
            {
                previous.localScale=Vector3.one*Mathf.Max(.015f,1-blend);
                if(blend>=1){DesignView.Retire(previous.gameObject);previous=null;}
            }
        }
    }
}
