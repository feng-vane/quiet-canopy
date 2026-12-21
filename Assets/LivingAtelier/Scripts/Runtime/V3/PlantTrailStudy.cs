using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        IEnumerator PlantTrail()
        {
            yield return TapKey(Key.G);yield return TourFinishedRooms();
            foreach(var exhibit in FindObjectsOfType<Exhibit>().Where(e=>e.isSample))
            {
                var card=GameObject.Find("Label "+exhibit.itemId);
                var ink=card?card.GetComponentInChildren<TextMeshPro>():null;
                Check(ink&&ink.text.Contains(a.Catalog[exhibit.itemId].title)&&ink.color.maxColorComponent<.25f,
                    "馆藏统一深色铭牌 "+exhibit.itemId);
                if(exhibit.itemId=="F14"||a.Catalog[exhibit.itemId].wallMounted)continue;
                var mounts=FindObjectsOfType<MeshRenderer>().Where(r=>r.name=="标牌 "+exhibit.itemId||r.name=="融合展签 "+exhibit.itemId||r.name=="苗圃展签 "+exhibit.itemId);
                var original=mounts.Single().transform;
                Check(Vector3.Distance(card.transform.position,original.position)<.07f&&Quaternion.Angle(card.transform.rotation,original.rotation)<.1f,
                    "铭牌贴回原展台下沿 "+exhibit.itemId);
            }
            foreach(var name in new[]{"Arrival title","Living furniture title"}){
                var stand=GameObject.Find(name).transform;var centre=a.plan.gallery.center;
                var aim=new Vector3(centre.x-stand.position.x,0,centre.y-stand.position.z);
                Check(Vector3.Dot(Vector3.ProjectOnPlane(-stand.forward,Vector3.up).normalized,aim.normalized)>.99f,"独立立牌朝展厅中央 "+name);
            }
            var headings=FindObjectsOfType<TextMeshPro>().Where(t=>t.name=="题字").ToArray();
            Check(headings.Length>=8&&headings.All(t=>!t.text.Any(char.IsDigit)&&t.font.name.Contains("Cormorant")),"Unnumbered wall titles use the exhibition serif");
            foreach(string id in new[]{"family-violet","family-lavender"})
            {
                var pot=a.plan.Slot(id);var support=a.plan.Slot(pot.parentSlot);
                var ghost=GameObject.Find("目标 / "+id);var centre=SpatialVisual.BoundsOf(ghost).center;
                yield return new WaitForSecondsRealtime(.3f);
                Check(a.GuidanceDestination.HasValue&&Vector2.Distance(SpatialPlan.XZ(a.GuidanceDestination.Value),SpatialPlan.XZ(pot.position))<.35f,"先引向本株虚影 "+id);
                AtTarget(centre,2);yield return Aim(centre);yield return new WaitForSecondsRealtime(2);
                Check(a.State.garden.guidance.observedPlantSlots.Contains(id),"注视成年轮廓后记住本株 "+id);
                if(id=="family-violet")yield return Shot("辨形_房间虚影");
                var sample=Sample(pot.itemId);
                yield return new WaitForSecondsRealtime(.55f);
                Check(a.GuidanceDestination.HasValue&&Vector2.Distance(SpatialPlan.XZ(a.GuidanceDestination.Value),SpatialPlan.XZ(sample.transform.position))<1f,"回到正确的苗圃标本 "+pot.itemId+" / "+a.GuidanceDestination+" / "+sample.transform.position+" / "+a.State.garden.Find(pot.itemId)?.studied);
                var nav=new GalleryDirections(a);var path=nav.Find(a.GuidanceDestination.Value);
                Check(path.Length>=3&&Enumerable.Range(1,path.Length-1).All(i=>nav.Visible(path[i-1]+Vector3.up,path[i]+Vector3.up)),"从房间至苗圃每段经过门洞 "+pot.itemId);
                yield return StudySpecies(pot.itemId,id=="family-violet");
                yield return ClickStation(a.nursery.can);
                if(id=="family-violet"){
                    Check(a.GetComponentsInChildren<AudioSource>().Any(v=>v.clip&&v.clip.name=="steel"),"拿起水壶触发金属轻响");
                    AtExhibit(sample);yield return Frames(6);yield return Press(.46f);
                    var stream=a.GetComponentsInChildren<AudioSource>().Single(v=>v.name=="水流落土");
                    Check(stream.isPlaying&&Vector3.Distance(stream.transform.position,sample.transform.position)<1.5f,"浇水声在本盆播出");
                    yield return Release();Check(!stream.isPlaying,"中断浇水即停止水声");
                }
                yield return WaterSpecies(pot.itemId);yield return Right();
                yield return HoldClock();yield return AimSpecimen(pot.itemId);yield return SpinCurrent(pot.itemId,a.Catalog[pot.itemId].botany.days);
                yield return Right();yield return Collect(pot.itemId);yield return new WaitForSecondsRealtime(.4f);
                Check(a.GuidanceDestination.HasValue&&Vector2.Distance(SpatialPlan.XZ(a.GuidanceDestination.Value),SpatialPlan.XZ(Sample(support.itemId).transform.position))<1f,"培养完才取对应承托件 "+support.itemId);
                yield return Collect(support.itemId);yield return Match(support);yield return Match(pot);
                Check(a.GetComponentsInChildren<AudioSource>().Any(v=>v.clip&&v.clip.name=="clay"),"落盆使用陶质接触声");
                Check(SpatialPlan.Occupied(a.State,pot.id),"盆栽随承托件优先落位 "+id);
            }
            Check(a.plan.Count(a.State,2)==4,"两个盆栽和承托件先就位，其余家具仍待陈列");
            Stage(new Vector3(7.65f,0,-10.9f),new Vector3(7.8f,1.85f,-7.2f));yield return Frames(8);yield return Shot("展签_北墙",false);
            var plaque=GameObject.Find("Label P02").transform;
            Stage(plaque.position+Vector3.ProjectOnPlane(-plaque.forward,Vector3.up).normalized*1.65f,plaque.position+Vector3.up*.34f);yield return Frames(8);yield return Shot("展签_苗圃",false);
            var lectern=GameObject.Find("Living furniture title").transform;
            Stage(lectern.position+Vector3.ProjectOnPlane(-lectern.forward,Vector3.up).normalized*1.45f,lectern.position);yield return Frames(8);yield return Shot("展签_展厅立牌",false);
        }
    }
}
