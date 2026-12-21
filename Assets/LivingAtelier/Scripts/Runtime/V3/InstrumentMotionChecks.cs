using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        IEnumerator WheelNotches(int notches)
        {Input(scroll:notches*120);yield return Frames(2);Input();yield return Frames(2);}
        IEnumerator MotionUntil(Func<bool> condition,float seconds,string fact)
        {
            float end=Time.realtimeSinceStartup+seconds;
            while(!condition()&&Time.realtimeSinceStartup<end)yield return null;
            Check(condition(),fact);
        }
        bool ActualSandFalls(HourglassMotion glass,int sign)
        {
            var ps=glass.GetComponentInChildren<ParticleSystem>();
            var grains=new ParticleSystem.Particle[32];int count=ps.GetParticles(grains);
            for(int i=0;i<count;i++)
            {
                Vector3 realVelocity=ps.transform.TransformVector(grains[i].velocity);
                if(grains[i].velocity.y*sign<-.2f && realVelocity.y<-.15f)return true;
            }
            return false;
        }
        IEnumerator InstrumentMotionRoute()
        {
            var violet=Sample("P02");var soil=violet.GetComponent<NurseryPlot>().soil.position+Vector3.up*.025f;
            yield return StudySpecies("P02");
            yield return ClickStation(a.nursery.can);
            yield return Walk(AvailableStand(violet),"持壶走向紫罗兰");
            yield return Aim(soil);yield return Press(1.35f);
            yield return ConfirmWaterPath(violet,"步行后对准花盆",true);yield return Shot("16_花洒重力水弧");
            yield return new WaitForSecondsRealtime(3);yield return Release();
            Check(a.State.garden.Find("P02").moisture==1,"连续演示完成真实浇水");yield return Right();

            // Start at a repeatable intermediate age, then use only real wheel input.
            Check(a.Commit(d=>{
                var c=d.garden.Find("P02");c.age=.55;c.moisture=.45;
                var neighbor=d.garden.Study("P04");neighbor.age=.31;neighbor.moisture=.69;d.garden.days=.86;
            }),"准备两个有独立年龄的展样");
            yield return HoldClock();yield return Walk(AvailableStand(violet),"持沙漏走向紫罗兰");
            yield return Aim(soil);Check(a.LookAtExhibit(NurseryGallery.DialReach)==violet,"手持沙漏准星命中紫罗兰土面");
            var glass=a.nursery.ClockMotion;var plant=a.State.garden.Find("P02");
            var neighborBefore=JsonUtility.ToJson(a.State.garden.Find("P04"));
            yield return WheelNotches(1);
            yield return MotionUntil(()=>glass.Halo>.13f&&ActualSandFalls(glass,1),.8f,"前滚时沙粒从颈口下落并出现微光");
            yield return Shot("17_前滚流沙");yield return new WaitForSecondsRealtime(.45f);
            yield return WheelNotches(1);yield return new WaitForSecondsRealtime(.48f);
            Check(Math.Abs(plant.age-(.55+2d/12))<.002&&glass.Turns==0,"中段同向前滚两格不重复翻转");
            yield return WheelNotches(-1);
            yield return MotionUntil(()=>glass.Lift>.08f&&glass.Angle>40&&glass.Angle<145,.9f,"反向时沙漏离手轻抛并在空中翻转");
            yield return Shot("18_换向抛转");
            yield return MotionUntil(()=>!glass.Turning&&glass.Direction==-1&&ActualSandFalls(glass,-1),1.35f,"沙漏倒置接稳后沙粒仍向地面下落");
            yield return Shot("19_接稳后回溯流沙");yield return new WaitForSecondsRealtime(.38f);
            Check(Math.Abs(plant.age-(.55+1d/12))<.002&&glass.Turns==1,"中段后滚一格只回溯一格");
            yield return WheelNotches(-1);yield return new WaitForSecondsRealtime(.49f);
            Check(Math.Abs(plant.age-.55)<.002&&glass.Turns==1,"同向连续后滚保持倒置");
            int beforeTurns=glass.Turns;
            yield return WheelNotches(1);yield return WheelNotches(-1);yield return WheelNotches(1);
            yield return MotionUntil(()=>glass.Turns==beforeTurns+3&&!glass.Turning&&plant.age>.631,4.4f,"上一次翻转未落定时再换三次方向，每次都完成翻转");
            yield return new WaitForSecondsRealtime(.42f);
            Check(Math.Abs(plant.age-(.55+1d/12))<.002,"快速往返的净位移正确");
            Check(neighborBefore==JsonUtility.ToJson(a.State.garden.Find("P04")),"前滚回溯与快速换向全程只改变瞄准的一株");

            yield return WheelNotches(12);yield return MotionUntil(()=>plant.age==1,3.5f,"从中段继续前滚直至成年上限");
            Check(a.Commit(d=>d.selectedCatalogIds.Add("P02")),"成年标本已登记后仍能回溯");
            plant=a.State.garden.Find("P02");
            yield return WheelNotches(-12);yield return MotionUntil(()=>plant.age==0,5.6f,"成年株逐步退回幼年下限");
            yield return new WaitForSecondsRealtime(.8f);yield return Shot("20_成年回到幼年");
            Check(plant.furthestAge==1&&plant.moisture==0&&a.State.selectedCatalogIds.Contains("P02"),"回到幼年保留既有收藏和历史年龄");
            var file=Path.Combine(output,"双向样本.json");SpatialStorage.Save(a.State,a.plan,a.Catalog,file);
            var reload=SpatialStorage.Parse(File.ReadAllText(file),a.plan,a.Catalog);
            Check(reload.garden.Find("P02").age==0&&reload.garden.Find("P02").furthestAge==1,"重读真实文件保留可重新前滚的区间");
            yield return WheelNotches(2);yield return new WaitForSecondsRealtime(1.8f);
            Check(Math.Abs(plant.age-2d/12)<.002&&plant.moisture==0,"从幼年立即重新前滚，无需重浇已经历的区间");
            double beforeLeave=plant.age;
            yield return WheelNotches(-1);yield return Aim(a.eye.transform.position+Vector3.up*1.1f+a.eye.transform.forward*.78f);
            yield return new WaitForSecondsRealtime(1.15f);
            Check(Math.Abs(plant.age-beforeLeave)<.000001&&neighborBefore==JsonUtility.ToJson(a.State.garden.Find("P04")),"抛转中移开准星，余量取消且不会串株");
            Check(glass.Halo<.02f&&glass.GrainCount==0,"停止操作后光晕淡出，余沙落尽");
            yield return Right();
        }
    }
}
