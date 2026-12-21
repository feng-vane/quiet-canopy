using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        Vector3 AvailableStand(Exhibit e,int room=-1)
        {
            var b=e.GetComponent<Collider>().bounds;
            var floor=room<0?a.plan.gallery:a.plan.rooms[room].floor;
            foreach(float distance in new[]{1.32f,.92f,1.72f})
            for(int i=0;i<20;i++)
            {
                Vector3 dir=Quaternion.Euler(0,i*18,0)*Vector3.back;
                var pos=b.center+dir*(Mathf.Abs(dir.x)*b.extents.x+Mathf.Abs(dir.z)*b.extents.z+distance);pos.y=.035f;
                if(!SpatialPlan.Inside(floor,pos)||Physics.CheckCapsule(pos+Vector3.up*.27f,pos+Vector3.up*1.45f,.25f,1<<0|1<<8|1<<9,QueryTriggerInteraction.Ignore))continue;
                var eye=pos+Vector3.up*1.65f;var v=b.center-eye;
                if(Physics.Raycast(eye,v.normalized,out var h,SpatialPlan.Reach,1<<0|1<<8|1<<9|1<<SpatialPlan.FloorLayer,QueryTriggerInteraction.Ignore) && h.collider.GetComponentInParent<Exhibit>()==e)return pos;
            }
            throw new Exception("展品没有安全观察位 "+e.itemId);
        }
        List<Vector3> PathTo(Vector3 goal)
        {
            const float step=.33f,x0=-12.87f,z0=-27.46f;const int nx=115,nz=104;
            Vector3 At(int id)=>new Vector3(x0+(id%nx)*step,.035f,z0+(id/nx)*step);
            var ok=new bool[nx*nz];int start=-1,end=-1;float nearestStart=float.MaxValue,nearestGoal=float.MaxValue;
            var from=a.visitor.transform.position;goal.y=from.y;
            a.visitor.enabled=false;Physics.SyncTransforms();
            try
            {
                for(int i=0;i<ok.Length;i++)
                {
                    var p=At(i);
                    if(!Physics.Raycast(p+Vector3.up*.55f,Vector3.down,.75f,1<<SpatialPlan.FloorLayer,QueryTriggerInteraction.Ignore) ||
                       Physics.CheckCapsule(p+Vector3.up*.28f,p+Vector3.up*1.47f,.27f,1<<0|1<<9,QueryTriggerInteraction.Ignore))continue;
                    ok[i]=true;float ds=(p-from).sqrMagnitude,de=(p-goal).sqrMagnitude;
                    if(ds<nearestStart){nearestStart=ds;start=i;}if(de<nearestGoal){nearestGoal=de;end=i;}
                }
            }
            finally{a.visitor.enabled=true;}
            if(start<0 || end<0 || nearestGoal>.65f*.65f)throw new Exception("没有可站立的行走终点 "+goal);
            var prev=Enumerable.Repeat(-1,ok.Length).ToArray();var q=new Queue<int>();q.Enqueue(start);prev[start]=start;
            while(q.Count>0 && prev[end]<0)
            {
                int u=q.Dequeue();
                foreach(int next in new[]{u+nx,u-nx,u+1,u-1})
                {
                    if(next<0||next>=ok.Length||Math.Abs(next%nx-u%nx)>1||!ok[next]||prev[next]>=0)continue;
                    prev[next]=u;q.Enqueue(next);
                }
            }
            if(prev[end]<0)
            {
                var rows=new string[nz];
                for(int z=0;z<nz;z++)rows[nz-z-1]=new string(Enumerable.Range(0,nx).Select(x=>{
                    int i=z*nx+x;return i==start?'S':i==end?'E':!ok[i]?'#':prev[i]>=0?'.':' ';
                }).ToArray());
                File.WriteAllLines(Path.Combine(output,"walk-grid.txt"),rows);
                throw new Exception("墙体或门截断路线 "+from+" -> "+goal);
            }
            var path=new List<int>();for(int at=end;at!=start;at=prev[at])path.Add(at);path.Add(start);path.Reverse();
            var turns=new List<Vector3>();
            for(int i=1;i<path.Count-1;i++)if(path[i]-path[i-1]!=path[i+1]-path[i])turns.Add(At(path[i]));
            turns.Add(At(end));return turns;
        }
        IEnumerator Walk(Vector3 goal,string label)
        {
            bool measure=job=="motion"&&a.nursery&&a.nursery.HeldInstrument;
            float low=float.PositiveInfinity,high=float.NegativeInfinity;
            foreach(var point in PathTo(goal))
            {
                var v=point-a.visitor.transform.position;v.y=0;
                if(v.magnitude<.10f)continue;yield return Aim(a.eye.transform.position+v.normalized*4);
                float deadline=Time.realtimeSinceStartup+v.magnitude/2.60f+1.5f;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
                while(Time.realtimeSinceStartup<deadline)
                {
                    var d=point-a.visitor.transform.position;d.y=0;if(d.magnitude<.085f||Vector3.Dot(d,v)<=0)break;
                    if(measure)
                    {
                        float x=a.nursery.HeldInstrument.transform.localPosition.x;
                        low=Mathf.Min(low,x);high=Mathf.Max(high,x);
                    }
                    yield return null;
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Frames(3);
                var remaining=point-a.visitor.transform.position;remaining.y=0;
                if(remaining.magnitude>.22f)throw new Exception("真实漫游被阻挡 "+label+" at "+a.visitor.transform.position+" -> "+point);
            }
            Check(Vector2.Distance(SpatialPlan.XZ(a.visitor.transform.position),SpatialPlan.XZ(goal))<.67f,"连续 WASD 到达 "+label);
            if(measure)
            {
                Check(high-low>.008f&&high-low<.030f,"真实步行中器物随步伐轻摆 "+label+" / "+((high-low)*100).ToString("F2")+" 厘米");
                yield return new WaitForSecondsRealtime(.7f);
                var rest=a.nursery.HeldInstrument.transform.localPosition;
                yield return new WaitForSecondsRealtime(.2f);
                Check(Vector3.Distance(rest,a.nursery.HeldInstrument.transform.localPosition)<.0007f,"停止步行后器物平稳归位 "+label);
            }
        }
        IEnumerator Walkthrough()
        {
            var e=Sample("F07");yield return Walk(AvailableStand(e),"沙发展台");yield return Aim(SamplePoint(e));yield return Press(.26f);
            Check(a.Mode==SpatialMode.CollectDrag,"漫游路线中真实抓取沙发");yield return Aim(a.Panel.Get("receive").Point);yield return Release();yield return new WaitForSecondsRealtime(.3f);
            Check(a.State.selectedCatalogIds.Contains("F07"),"连续路线收藏成功");
            var slot=a.plan.Slot("L-sofa");yield return Walk(slot.position+Vector3.forward*1.85f,"第一训练室");
            yield return Take("F07");yield return Aim(slot.position);Check(a.Drag.Valid,"实走到客厅后命中沙发虚影");yield return Release();
            Check(SpatialPlan.Done(a.State,slot.id),"未移动观察者位置的完整收藏到摆放流程");
            yield return Walk(a.plan.rooms[0].entry,"客厅门内安全查看点");var beforeLoad=a.visitor.transform.position;
            yield return SystemMenu();yield return Click("load");Check(a.plan.Unlocked(a.State)==3,"已完成方案重新开放各门");yield return Middle();
            Check(Vector3.Distance(beforeLoad,a.visitor.transform.position)<.10f,"读取完成方案时仍停在原参观位置");
            yield return Walk(a.plan.rooms[1].entry,"第二训练室");yield return Walk(a.plan.rooms[2].entry,"第三训练室");yield return Walk(a.plan.freeEntry,"自由工坊");
            yield return Shot("13_连续漫游终点",false);
        }
        IEnumerator ScreenStudy()
        {
            var screen=a.State.Piece(a.State.placedFurniture.Single(p=>p.targetSlot=="B-screen").instanceId);
            var reed=a.State.placedPlants.Single(p=>p.targetSlot=="B-reed");
            IEnumerator SetFin(float position)
            {
                var at=screen.position+new Vector3(.24f,.84f,0);AtTarget(at,2,screen.instanceId);yield return Frames();
                yield return Press();yield return Release();var h=a.Panel.Get("openness");Check(h!=null,"百叶开合空间控件可见");
                var rt=(RectTransform)h.transform;yield return Aim(h.Point);
                Check(a.Panel.Hit(a.Aim)?.key=="openness","准星命中开合轨道");
                yield return Press(.10f);yield return Aim(rt.TransformPoint(new Vector3(rt.rect.width*position,-rt.rect.height*.5f,-5)));
                yield return Release();Debug.Log("V2_VANE actual="+a.State.Piece(screen.instanceId).screenOpenness+" expected="+position);
                yield return Middle();
            }
            yield return SetFin(.025f);Check(a.State.Piece(screen.instanceId).screenOpenness<.10f,"空间滑轨实际关闭叶片 "+a.State.Piece(screen.instanceId).screenOpenness);
            var plantCenter=a.View.Get(reed.instanceId).GetComponent<Collider>().bounds.center;
            AtTarget(plantCenter,2,reed.instanceId);yield return Frames();yield return Press();yield return Release();
            var water=a.Panel.Get("water");Check(water!=null,"隔断附属植物可用准星检查");yield return Aim(water.Point);
            yield return Press(.38f);yield return Aim(a.Panel.Get("left").Point);yield return new WaitForSecondsRealtime(1.32f);yield return Release();
            Check(!a.State.Plant(reed.instanceId).wateredSinceLastGrowth,"移开准星会取消未完成浇水");
            yield return Aim(a.Panel.Get("water").Point);yield return Press(1.68f);yield return Release();yield return Middle();
            yield return Middle();yield return Click("environment");yield return Click("growth");yield return Middle();
            Check(a.State.Plant(reed.instanceId).stage==GrowthStage.Seedling&&a.State.Plant(reed.instanceId).wateredSinceLastGrowth,"关闭百叶时已浇水的芦草仍不成长");
            yield return SetFin(.96f);yield return Middle();yield return Click("environment");yield return Click("growth");yield return Middle();
            Check(a.State.Plant(reed.instanceId).stage==GrowthStage.Developing&&!a.State.Plant(reed.instanceId).wateredSinceLastGrowth,"打开百叶后同一株芦草成长并消耗浇水标志");
        }

        IEnumerator ControlsFixture()
        {
            // A short replay fixture for diagnosing the partition independently of the full user-input run.
            a.Commit(d=>{
                foreach(var s in a.plan.slots)
                {
                    if(!a.Catalog[s.itemId].IsPlant)d.placedFurniture.Add(new Piece{instanceId=s.id,itemId=s.itemId,targetSlot=s.id,position=s.position,rotationY=s.yaw});
                    else d.placedPlants.Add(new Plant{instanceId=s.id,plantId=s.itemId,targetSlot=s.id,position=s.position,rotationY=s.yaw,onFloor=string.IsNullOrEmpty(s.parentSlot),parentFurnitureInstanceId=s.parentSlot,socketId=string.IsNullOrEmpty(s.parentSlot)?null:"S"+s.socket});
                }
            });
            Check(a.plan.Unlocked(a.State)==3,"诊断场景已加载十二个有效训练位");
            if(job=="free")
            {
                a.Commit(d=>d.selectedCatalogIds.AddRange(a.Catalog.Keys));
                yield return FreePiece("H02",new Vector3(19,0,-17.7f),30);yield return FreePiece("F07",new Vector3(21.1f,0,-20),75);
                yield return FreePiece("P12",new Vector3(22.4f,0,-15.7f),0);yield return FreeActions();yield break;
            }
            yield return ScreenStudy();
            yield return Middle();var anchor=a.Panel.Anchor.position;
            var away=a.eye.transform.position+Quaternion.Euler(0,108,0)*a.eye.transform.forward*5;
            yield return Aim(away);yield return new WaitForSecondsRealtime(1.65f);
            Check(Vector3.Distance(a.Panel.Anchor.position,anchor)>.25f && Vector3.Dot(a.Aim.direction,(a.Panel.Anchor.position-a.Aim.origin).normalized)>.75f,"明显转开视角后面板平滑重新定位");
            yield return Middle();
        }
        bool monitoring;readonly List<float> frameTimes=new List<float>(90000);
        void LateUpdate(){if(monitoring)frameTimes.Add(Time.unscaledDeltaTime);}
        IEnumerator Endurance()
        {
            yield return SystemMenu();yield return Click("load");yield return Middle();
            Check(a.plan.Unlocked(a.State)==3,"从磁盘恢复全部挑战后开始满载测试");
            var d=a.State.Copy();var r=a.plan.freeFloor;
            for(float z=r.yMin+.75f;z<r.yMax-.60f && d.placedFurniture.Count(p=>string.IsNullOrEmpty(p.targetSlot))<14;z+=1.27f)
            for(float x=r.xMin+.75f;x<r.xMax-.60f && d.placedFurniture.Count(p=>string.IsNullOrEmpty(p.targetSlot))<14;x+=1.29f)
            {
                var pos=new Vector3(x,0,z);string id="capacity-"+d.placedFurniture.Count;
                if(!SpatialPlan.Fits(r,pos,a.Catalog["F06"].footprint,0)||a.plan.NearDoor(pos,a.Catalog["F06"].footprint,0)||a.plan.FloorConflict(d,a.Catalog,"F06",pos,0,id)!=null)continue;
                var piece=new Piece{itemId="F06",instanceId=id,position=pos};d.placedFurniture.Add(piece);
                try{SpatialStorage.Parse(JsonUtility.ToJson(d),a.plan,a.Catalog);}catch{d.placedFurniture.Remove(piece);}
            }
            foreach(var host in d.placedFurniture.Where(p=>p.itemId=="F06" && string.IsNullOrEmpty(p.targetSlot)))
            {
                if(d.placedPlants.Count(p=>string.IsNullOrEmpty(p.targetSlot))>=8)break;
                var p=new Plant{instanceId="capacity-plant-"+host.instanceId,plantId="P12",socketId="S0",parentFurnitureInstanceId=host.instanceId,stage=GrowthStage.Mature};
                if(a.nursery)p.cultivation=new Cultivation{studied=true,age=a.Catalog["P12"].botany.days};
                if(a.plan.CanopyConflict(d,a.Catalog,p,host,host.position,host.rotationY)==null)d.placedPlants.Add(p);
            }
            a.Commit(s=>{s.placedFurniture=d.placedFurniture;s.placedPlants=d.placedPlants;});Check(a.FreePieces==14&&a.FreePlants==8,"满载：三间训练室另有 14 件自由家具、8 株自由植物");
            var at=new Vector3(23,0,-11.7f);AtTarget(at,-1);yield return Frames();
            foreach(string id in new[]{"F01","P02"})
            {
                yield return Take(id);yield return Aim(at);yield return Frames();
                Check(!a.Drag.Valid && a.Drag.Feedback.Contains(id=="F01"?"14":"8"),"达到上限拒绝继续放置 "+id+" / "+a.Drag.Feedback);
                yield return Right();yield return Release();
            }
            float start=Time.realtimeSinceStartup,checkpoint=start;int cycles=0,min=int.MaxValue,max=0;monitoring=true;
            Stage(new Vector3(23.6f,.035f,-22.6f),new Vector3(19,.8f,-17));yield return Shot("14_满载工坊",false);
            while(Time.realtimeSinceStartup-start<900)
            {
                if(Time.realtimeSinceStartup>=checkpoint)
                {
                    cycles++;checkpoint+=3;
                    if(a.Panel.IsOpen)yield return Middle();
                    if(cycles%5!=0)
                    {
                        yield return Middle();yield return Click(new[]{"","library","progress","environment","summary"}[cycles%5]);
                        if(cycles%5==1)yield return Click("cat"+((cycles/5)%3));
                        if(cycles%5==3)yield return Click((cycles/5)%2==0?"morning":"dusk");
                        if(cycles%5==4)yield return Click("compare");
                    }
                    int count=FindObjectsOfType<GameObject>().Length;min=Math.Min(min,count);max=Math.Max(max,count);
                    if(cycles%20==0)File.WriteAllText(Path.Combine(output,"endurance-progress.txt"),$"{Time.realtimeSinceStartup-start:F1}s / 900; {cycles} cycles; {frameTimes.Count} frames; {errors.Count} errors");
                }
                yield return null;
            }
            monitoring=false;frameTimes.Sort();float sum=frameTimes.Sum();
            var line=$"设备 {SystemInfo.graphicsDeviceName}；显存 {SystemInfo.graphicsMemorySize} MB；系统内存 {SystemInfo.systemMemorySize} MB\n"+
                $"Windows 发布版 {Application.unityVersion}；{Screen.width}×{Screen.height}；画质 {QualitySettings.names[QualitySettings.GetQualityLevel()]}；VSync {QualitySettings.vSyncCount}；帧率上限 {Application.targetFrameRate}\n"+
                $"采样 {Time.realtimeSinceStartup-start:F2} 秒；{frameTimes.Count} 帧；平均 {frameTimes.Count/sum:F2} FPS；P95 {1000*frameTimes[(int)(frameTimes.Count*.95f)]:F2} ms；P99 {1000*frameTimes[(int)(frameTimes.Count*.99f)]:F2} ms；最长 {1000*frameTimes.Last():F2} ms\n"+
                $"自由区 {a.FreePieces} 件家具 / {a.FreePlants} 株植物；12 个已完成训练槽位；{cycles} 次操作周期；活动对象范围 {min}–{max}；错误 {errors.Count}";
            File.WriteAllText(Path.Combine(output,"performance.txt"),line);
            Check(errors.Count==0&&a.FreePieces==14&&a.FreePlants==8&&a.plan.Unlocked(a.State)==3,"十五分钟后容量与进度一致，无运行错误");
        }
    }
}
