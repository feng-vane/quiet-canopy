using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Atelier
{
    [Serializable] public sealed class BotanyProfile
    {
        public string latin, form, lightLabel, habit, change;
        public int days;
        public float potScale;
        public Material planterGlaze;
        public Texture2D[] adultViews;
    }
    [Serializable] public class Cultivation
    {
        public bool studied;
        public double age, moisture, availableUtc, furthestAge;
        public Cultivation CopyGrowth()=>new Cultivation{studied=studied,age=age,moisture=moisture,availableUtc=availableUtc,furthestAge=furthestAge};
    }
    [Serializable] public sealed class Accession : Cultivation
    {
        public string id;
        public bool collectedMature;
    }
    [Serializable] public sealed class GardenJournal
    {
        public GuidanceJournal guidance=new GuidanceJournal();
        public double days,lightOrigin;
        public bool fullCycleWatering;
        public bool matureRoomInstalls;
        public bool canUnlocked,clockUnlocked;
        public int dock=-1;
        public bool fusionLampOff;
        public bool fusionTapOn;
        public List<Accession> specimens=new List<Accession>();
        public List<Accession> workshopSamples=new List<Accession>();
        public Accession WorkshopSample(string id,bool mature=false)=>workshopSamples?.Find(s=>s!=null&&s.id==id&&s.collectedMature==mature);
        public void StoreWorkshop(string id,Cultivation growth,bool mature)
        {
            workshopSamples??=new List<Accession>();
            var sample=WorkshopSample(id,mature);
            if(sample==null){sample=new Accession{id=id,collectedMature=mature};workshopSamples.Add(sample);}
            sample.age=growth.age;sample.moisture=growth.moisture;sample.studied=growth.studied;
            sample.availableUtc=growth.availableUtc;sample.furthestAge=BotanicalCycle.Furthest(growth);
        }
        public Accession Find(string id)=>specimens.Find(s=>s.id==id);
        public Accession Study(string id)
        {
            var record=Find(id);
            if(record==null){record=new Accession{id=id};specimens.Add(record);}
            record.studied=true;return record;
        }
    }
    public static class BotanicalCycle
    {
        public const float PourSeconds=4, CooldownSeconds=20;
        public static double Now=>(DateTime.UtcNow-new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc)).TotalSeconds;
        public static GrowthStage Stage(Cultivation c,int days)
        {
            double age=c?.age??0;
            return age>=days-.000001?GrowthStage.Mature:age>=days*.5-.000001?GrowthStage.Developing:GrowthStage.Seedling;
        }
        public static bool CanWater(Cultivation c,int days,double now)
        {return c!=null && c.studied && !WateredToMaturity(c,days) && now>=c.availableUtc;}
        public static bool WateredToMaturity(Cultivation c,int days)
        {return c!=null && Furthest(c)+c.moisture>=days-.000001;}
        // The current age in an older save also proves that this age was reached.
        public static double Furthest(Cultivation c)=>c==null?0:Math.Max(c.age,c.furthestAge);
        public static double ForwardRoom(Cultivation c)=>c==null?0:Furthest(c)-c.age+c.moisture;
        public static bool Water(Cultivation c,int days,double now)
        {
            if(!CanWater(c,days,now))return false;
            c.moisture=days-Furthest(c);c.availableUtc=now+CooldownSeconds;return true;
        }
        public static void Advance(Cultivation c,int days,double delta)
        {
            if(c==null||delta<=0)return;
            double known=Furthest(c);
            double step=Math.Min(delta,Math.Min(ForwardRoom(c),Math.Max(0,days-c.age)));
            c.age=Math.Min(days,c.age+step);
            c.moisture=Math.Max(0,c.moisture-Math.Max(0,c.age-known));
            if(days-c.age<.000001){c.age=days;c.moisture=0;}
            c.furthestAge=Math.Max(known,c.age);
        }
        public static void Rewind(Cultivation c,double delta)
        {
            if(c==null||!c.studied||delta<=0||c.age<=0)return;
            c.furthestAge=Furthest(c);
            c.age=Math.Max(0,c.age-delta);
            if(c.age<.000001)c.age=0;
        }
        public static void Validate(Cultivation c,int days)
        {
            if(c==null||!Valid(c.age,days)||!Valid(c.furthestAge,days)||!Valid(c.moisture,days)||!Valid(c.availableUtc,90000000000d)||
                Furthest(c)+c.moisture>days+.00001||(!c.studied&&(Furthest(c)>0||c.moisture>0)))throw new System.IO.InvalidDataException("Invalid plant growth record.");
        }
        public static bool Valid(double value,double max)=>!double.IsNaN(value)&&!double.IsInfinity(value)&&value>=0&&value<=max;
        public static void FinishPot(GameObject pot,ItemDefinition plant)
        {
            var glaze=plant.botany?.planterGlaze;
            if(!glaze)return;
            foreach(var r in pot.GetComponentsInChildren<MeshRenderer>(true)){
                if(r.name!="Wheel-thrown vessel")continue;
                var finishes=r.sharedMaterials;
                if(finishes.Length!=2)continue;
                finishes[0]=glaze;r.sharedMaterials=finishes;
            }
        }
        public static float Pot(ItemDefinition item)=>item.botany!=null&&item.botany.days>0?item.botany.potScale:.70f;
        public static float Soil(ItemDefinition item)=>Pot(item)*.52f;
    }
}
