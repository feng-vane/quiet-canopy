using System.Collections;
using System.Linq;
using UnityEngine;
namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        IEnumerator LookAtPlaced(string id)
        {
            var live=a.View.Get(id);var point=live.GetComponent<Collider>().bounds.center;
            AtTarget(point,-1,id);yield return Frames(6);yield return Aim(point);
            Check(a.LookAtExhibit(NurseryGallery.DialReach)?.instanceId==id,"准星分辨工坊中的确切实例 "+id);
        }
        IEnumerator SameSpeciesInstances()
        {
            yield return SystemMenu();yield return Click("load");yield return ClosePages();
            const string one="specimen-test-one",two="specimen-test-two";
            bool created=a.Commit(d=>{
                d.placedPlants.Add(new Plant{instanceId=one,plantId="P02",onFloor=true,position=new Vector3(18.6f,0,-12.05f),cultivation=new Cultivation()});
                d.placedPlants.Add(new Plant{instanceId=two,plantId="P02",onFloor=true,position=new Vector3(18.6f,0,-13.55f),cultivation=new Cultivation()});
            });
            Check(created,"在隔离测试中布置两株同品种幼株");
            foreach(string id in new[]{one,two})
            {
                yield return LookAtPlaced(id);yield return Press();yield return Release();
                Check(a.Panel.Page==PanelPage.Inspect&&a.State.Plant(id).cultivation.studied,"查阅该实例资料 "+id);yield return Right();
            }
            yield return ClickStation(a.nursery.can);
            foreach(string id in new[]{one,two})
            {
                yield return LookAtPlaced(id);yield return Press(4.23f);yield return Release();
                Check(a.State.Plant(id).cultivation.moisture==1,"该实例单独完成浇水 "+id);
            }
            yield return HoldClock();yield return LookAtPlaced(one);
            var first=a.State.Plant(one).cultivation;var second=a.State.Plant(two).cultivation;double exhibition=a.State.garden.Find("P02").age;
            for(int i=0;i<5;i++){Input(scroll:120);yield return Frames(3);Input();yield return new WaitForSecondsRealtime(.21f);}
            yield return Aim(a.eye.transform.position+Vector3.up*1.35f+Vector3.forward*.9f);yield return BlankWheel();
            Check(first.age>.15&&second.age==0&&second.moisture==1&&a.State.garden.Find("P02").age==exhibition,"同品种的另一个已浇水实例完全不变，展厅同种也不变");
            double old=first.age;yield return LookAtPlaced(two);
            yield return new WaitForSecondsRealtime(.35f);Check(second.age==0,"切换到同种实例不继承轮量");
            Input(scroll:120);yield return Frames(3);Input();yield return new WaitForSecondsRealtime(.52f);
            Check(second.age>.05&&first.age==old,"新刻度只推进第二个实例");
            yield return Shot("15_同种单株选择");
            double twoAge=second.age,twoWater=second.moisture;
            yield return LookAtPlaced(one);yield return WheelNotches(-1);yield return new WaitForSecondsRealtime(1.35f);
            Check(first.age<old-.06&&second.age==twoAge&&second.moisture==twoWater&&a.State.garden.Find("P02").age==exhibition,"同种盆栽回溯只改变准星选中的实例");
            yield return Right();
        }
    }
}
