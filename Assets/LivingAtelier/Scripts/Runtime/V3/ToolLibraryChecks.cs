using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        void CheckToolGuideLayout(Transform card)
        {
            var corners=new Vector3[4];((RectTransform)card).GetWorldCorners(corners);
            Check(corners.All(p=>{var v=a.eye.WorldToViewportPoint(p);return v.z>0&&v.x>=.005f&&v.x<=.995f&&v.y>=.005f&&v.y<=.995f;}),
                "工具说明完整位于屏幕安全区 / "+Screen.width+" × "+Screen.height);
            foreach(var label in card.GetComponentsInChildren<TMP_Text>())
            {
                label.ForceMeshUpdate();var rect=label.rectTransform.rect;
                var desired=label.GetPreferredValues(label.text,Mathf.Infinity,Mathf.Infinity);
                Check(!label.isTextOverflowing&&desired.x<=rect.width+.1f&&desired.y<=rect.height+.1f,
                    "工具说明完整显示中文行高与操作 / "+label.name+" / "+label.text);
            }
        }

        IEnumerator CheckRunSpeed()
        {
            var start=new Vector3(.65f,.035f,-25.85f);
            foreach(var sprint in new[]{Key.None,Key.LeftShift,Key.RightShift,Key.None})
            {
                Stage(start,start+Vector3.forward*5+Vector3.up*1.65f);yield return Frames(3);
                InputSystem.QueueStateEvent(keyboard,sprint==Key.None?new KeyboardState(Key.W):new KeyboardState(Key.W,sprint));
                yield return Frames(3);float from=a.visitor.transform.position.z,clock=Time.time;
                while(Time.time-clock<.48f)yield return null;
                float speed=(a.visitor.transform.position.z-from)/(Time.time-clock);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Frames(2);
                Check(Mathf.Abs(speed-(sprint==Key.None?2.65f:4.40f))<.17f,$"实走 {sprint} 速度 {speed:F2} 米/秒");
            }
        }
        IEnumerator ToolLibraryRoute()
        {
            var card=a.eye.transform.Find("准星全息说明 · 养护工具");var title=card.Find("工具名称").GetComponent<TMP_Text>();
            var can=a.nursery.can;var clock=a.nursery.clock;
            Check(!card.gameObject.activeSelf&&!GameObject.Find("时间座指引 1"),"开场无工具说明、无旧用法立牌");
            var top=(can.transform.position+clock.transform.position)*.5f;
            var stand=top+Vector3.right*1.85f;
            Stage(stand,can.GetComponent<Collider>().bounds.center);yield return new WaitForSecondsRealtime(3.7f);
            Check(card.gameObject.activeSelf&&title.text=="Watering Can"&&!a.Panel.IsOpen,"瞄准水壶显示非模态操作说明");
            CheckToolGuideLayout(card);
            yield return GalleryPlate("01_瞄准水壶",true);
            Stage(stand,top);yield return null;
            Check(!a.nursery.FocusedStation()&&!card.gameObject.activeSelf,"准星移到两件工具之间的桌面，当帧隐藏 / "+a.nursery.FocusedStation()?.name);
            yield return GalleryPlate("02_准星移开",true);
            Stage(stand,clock.GetComponent<Collider>().bounds.center);yield return new WaitForSecondsRealtime(.2f);
            Check(card.gameObject.activeSelf&&title.text=="Time Hourglass","瞄准另一件工具切换到沙漏说明");
            CheckToolGuideLayout(card);
            yield return GalleryPlate("03_瞄准沙漏",true);
            yield return Middle();Check(a.Panel.Page==PanelPage.Library&&!card.gameObject.activeSelf,"中键直达设计库，工具浮层消失");
            yield return TapKey(Key.E);Check(a.Panel.Category==CatalogueWing.Botanical&&!a.nursery.HasClock,"E 切植物分类");
            yield return TapKey(Key.E);Check(a.Panel.Category==CatalogueWing.Hybrid,"E 切融合家具分类");
            yield return TapKey(Key.E);Check(a.Panel.Category==CatalogueWing.Furniture,"E 在末尾回到家具");
            yield return TapKey(Key.Q);Check(a.Panel.Category==CatalogueWing.Hybrid&&!a.nursery.HasCan,"Q 从家具回到融合家具");
            yield return Click("cat1");Check(a.Panel.Category==CatalogueWing.Botanical,"准星点击仍能切分类");
            Check(!a.State.garden.canUnlocked&&!a.State.garden.clockUnlocked,"切分类不会拿取或提前解锁道具");
            yield return Escape();Check(a.Panel.Page==PanelPage.Home,"Esc 打开主菜单");yield return Click("pause");
            Check(a.Panel.Page==PanelPage.Pause&&a.Panel.Get("save")&&a.Panel.Get("exit"),"主菜单可进保存和退出");yield return ClosePages();

            foreach(var d in a.Catalog.Values.Where(d=>d.HasCultivation))
            {
                a.Drag.Collect(d,Sample(d.id).transform.position);
                Check(a.Mode==SpatialMode.Explore&&!a.Drag.HasGhost&&!a.State.selectedCatalogIds.Contains(d.id),"未成熟不能入库 "+d.id);
            }
            yield return StudySpecies("P02");yield return WorkAim("X01");yield return Press();yield return Release();
            Check(a.Panel.Page==PanelPage.Inspect&&!a.Panel.Get("grab"),"幼年花屏档案没有收纳抓手");yield return Right();
            yield return AtStation(can);yield return TapKey(Key.E);
            Check(a.nursery.HasCan&&!card.gameObject.activeSelf,"按 E 拿起水壶的同时说明关闭");
            yield return WaterSpecies("P02");yield return WorkAim("X01");yield return Press(4.25f);yield return Release();
            yield return HoldClock();yield return AimSpecimen("P02");yield return SpinCurrent("P02",a.Catalog["P02"].botany.days);
            yield return WorkAim("X01");yield return SpinCurrent("X01",a.Catalog["X01"].botany.days);yield return Right();
            Check(a.Drag.LibraryRestriction(a.Catalog["P02"])!=null&&a.Drag.LibraryRestriction(a.Catalog["X01"])!=null,"已经长成但尚未收纳的两件作品也不能从库中取出");
            yield return Collect("P02");yield return Collect("X01");yield return Collect("A01");
            yield return Middle();yield return Click("cat2");yield return new WaitForSecondsRealtime(.36f);
            yield return GalleryPlate("04_设计库与分类键",true);yield return Middle();
            yield return SystemMenu();yield return Click("save");yield return Click("load");yield return ClosePages();
            Check(a.State.garden.Find("X01").collectedMature&&a.State.garden.Find("P02").collectedMature,"成熟收纳记录可存档读回");
            yield return HoldClock();yield return AimSpecimen("P02");yield return WheelNotches(-2);
            yield return MotionUntil(()=>a.State.garden.Find("P02").age<.99,5,"已收藏的紫罗兰可以回溯");
            yield return WorkAim("X01");yield return WheelNotches(-2);
            yield return MotionUntil(()=>a.State.garden.Find("X01").age<.99,5,"已收藏的花屏可以回溯");yield return Right();
            foreach(var id in new[]{"P02","X01"})
            {
                yield return Middle();yield return Click("cat"+(int)a.Catalog[id].wing);
                var tile=a.Panel.Get("take:"+id);yield return Aim(tile.Point);yield return Press(.27f);yield return Release();
                Check(a.Mode==SpatialMode.Panel&&!a.Drag.HasGhost,"回溯后库中保留档案但不能拖出 "+id);yield return ClosePages();
            }
            yield return HoldClock();yield return AimSpecimen("P02");yield return SpinCurrent("P02",1);
            yield return WorkAim("X01");yield return SpinCurrent("X01",1);yield return Right();
            yield return Match(a.plan.Slot("room-screen"));yield return Match(a.plan.Slot("family-wall"));yield return Match(a.plan.Slot("family-violet"));
            var flower=a.State.placedPlants.Single(p=>p.targetSlot=="family-violet");
            Check(flower.stage==GrowthStage.Mature&&flower.onSurface&&Host("room-screen").cultivation.age==1,"实际安装的是成年开花紫罗兰和成熟花屏");
            var slot=a.plan.Slot("family-violet");
            a.Commit(d=>{var plant=d.Plant(flower.instanceId);BotanicalCycle.Rewind(plant.cultivation,.6);plant.stage=BotanicalCycle.Stage(plant.cultivation,1);});
            yield return Aim(a.View.Get(flower.instanceId).GetComponent<Collider>().bounds.center);yield return Press(.28f);
            Check(a.Mode==SpatialMode.Placement,"抓取的是架上这株已经回溯的盆栽");
            yield return Aim(slot.position);yield return Frames();
            Check(!a.Drag.Valid&&a.Drag.Feedback.Contains("mature"),"实际回溯的盆栽无法通过样板房架面再安装 / "+a.Drag.Feedback);
            yield return Release();yield return Right();
            yield return CheckRunSpeed();
        }
    }
}
