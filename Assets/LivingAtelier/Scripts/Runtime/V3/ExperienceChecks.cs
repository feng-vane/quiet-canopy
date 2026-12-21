using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        IEnumerator AwaitReadablePanel(string shot)
        {
            if(!a.Panel.IsOpen){CheckEnglishText(shot);yield break;}
            var page=a.Panel.Page;float deadline=Time.realtimeSinceStartup+2f;
            // A page first reveals its glass, then its text. A frame count is not a
            // readiness signal: fast batch players can capture almost empty glass.
            while(a.Panel.Page==page&&(a.Panel.ContentOpacity<.995f||a.Panel.GlassOpacity<.995f)&&
                Time.realtimeSinceStartup<deadline)yield return null;
            Check(a.Panel.Page==page&&a.Panel.Anchor.gameObject.activeInHierarchy&&
                a.Panel.ContentOpacity>=.995f&&a.Panel.GlassOpacity>=.995f,
                $"截图等待面板完整显现 / {shot} / {page} / 文字 {a.Panel.ContentOpacity:F3} / 玻璃 {a.Panel.GlassOpacity:F3}");
            CheckEnglishText(shot);
            if(page!=PanelPage.Guide&&page!=PanelPage.Progress&&page!=PanelPage.Library)yield break;
            foreach(var label in a.Panel.Anchor.GetComponentsInChildren<TMP_Text>())
            {
                label.ForceMeshUpdate();
                Check(!label.isTextOverflowing,"可见手册与设计库文字完整 / "+page+" / "+label.text);
            }
        }

        IEnumerator MaterialStudyRoute()
        {
            float originalFov=a.eye.fieldOfView;
            try
            {
                foreach(string lighting in new[]{"Morning","Dusk"})
                {
                    a.Commit(d=>d.environmentPresetId=lighting);yield return new WaitForSecondsRealtime(1.8f);
                    a.eye.fieldOfView=44;
                    foreach(string id in new[]{"F01","F07","F02","X03"})
                    {
                        AtExhibit(Sample(id));yield return Frames(12);
                        yield return GalleryPlate("材质近景/"+lighting+"_"+id);
                    }
                    yield return AtStation(a.nursery.can);yield return GalleryPlate("材质近景/"+lighting+"_搪瓷与拉丝金属");
                    AtExhibit(Sample("P02"));yield return Frames(12);yield return GalleryPlate("材质近景/"+lighting+"_陶盆与叶片");
                }
            }
            finally{a.eye.fieldOfView=originalFov;}
        }

        void CheckGuideLayout(Transform guide)
        {
            var key=guide.Find("操作键位") as RectTransform;
            Check(key&&guide.GetComponentsInChildren<UnityEngine.UI.Image>(true).Length==1,"空间指引只含单行动作提示");
            var corners=new Vector3[4];key.GetWorldCorners(corners);
            if(key.gameObject.activeInHierarchy)
                Check(corners.All(p=>{var v=a.eye.WorldToViewportPoint(p);return v.z>0&&v.x>=0&&v.x<=1&&v.y>=0&&v.y<=1;}),
                    "操作键位位于安全区");
            foreach(var label in guide.GetComponentsInChildren<TMP_Text>())
            {
                label.ForceMeshUpdate();
                Check(!label.isTextOverflowing,"引导文字未溢出 / "+label.name+" / "+label.text);
            }
        }

        IEnumerator ExperienceRoute()
        {
            var guide=a.transform.Find(SpatialCues.RootName);
            Check(guide&&guide.gameObject.activeSelf&&a.GuidanceEnabled,"新玩家自动获得非阻塞随行指引");
            var start=a.visitor.transform.position;
            var gallery=a.plan.gallery;
            Check(Mathf.Abs(start.x-gallery.center.x)<.2f&&start.z-gallery.yMin<1.45f&&start.z>gallery.yMin&&
                Vector3.Angle(a.eye.transform.forward,Vector3.forward)<1f,"出生点在南端中央，背靠南侧窗墙，正对北侧连廊");
            var fly=guide.Find("引路金蝶");
            var powder=guide.Find("空中金粉").GetComponent<MeshRenderer>();
            Check(!powder.enabled&&!fly.gameObject.activeSelf,"未按 G 时不开启金蝶和金粉");
            Check(powder.sharedMaterial.shader.isSupported&&powder.sharedMaterial.shader.name=="Atelier/Airborne Gold Dust","独立播放器使用金粉着色器");
            CheckGuideLayout(guide);
            yield return new WaitForSecondsRealtime(6.1f);
            Check(!fly.gameObject.activeSelf && !powder.enabled && guide.GetComponentsInChildren<InputGlyph>().Any(i=>i.SymbolName=="G") &&
                guide.GetComponentsInChildren<TMP_Text>().Any(t=>t.text=="Call butterfly") && guide.GetComponentInChildren<CanvasGroup>().alpha>.99f,
                "静候六秒仍只提示 G 召唤金蝶");
            yield return Shot("01_首次进入_召唤提示");
            yield return TapKey(Key.G);yield return new WaitForSecondsRealtime(.18f);
            var view=a.eye.WorldToViewportPoint(fly.position);
            Check(fly.gameObject.activeInHierarchy&&view.z>0&&view.x>.04f&&view.x<.96f&&view.y>0&&view.y<1,"按 G 后金蝶从身前飞出，开场视野能看见 / "+view+" / "+fly.gameObject.activeSelf);
            var initial=fly.position;float revealed=powder.sharedMaterial.GetFloat("_Front");
            yield return Shot("01a_唤蝶起飞");
            yield return new WaitForSecondsRealtime(1.55f);
            Check(Vector3.Distance(initial,fly.position)>.65f&&powder.sharedMaterial.GetFloat("_Front")>revealed+.45f,"蝴蝶持续前飞，沿途逐步点亮金粉");
            yield return Shot("01h_金蝶向连廊飞行");
            float landing=Time.unscaledTime+20;
            while(powder.sharedMaterial.GetFloat("_Flying")>.5f&&Time.unscaledTime<landing)yield return null;
            var beforeOrbit=fly.position;yield return new WaitForSecondsRealtime(.65f);
            Check(fly.gameObject.activeSelf&&powder.enabled&&powder.sharedMaterial.GetFloat("_Flying")==0&&
                Vector3.Distance(beforeOrbit,fly.position)>.065f,"抵达后在目标上方持续盘旋并保留金粉");
            yield return Shot("01i_抵达后盘旋");
            yield return Escape();yield return Click("summonButterfly");
            Check(!a.Panel.IsOpen&&fly.gameObject.activeInHierarchy&&powder.sharedMaterial.GetFloat("_Flying")==0,"手册返回展厅后保留原有盘旋位置");
            yield return TapKey(Key.G);
            yield return TapKey(Key.H);Check(!a.GuidanceEnabled&&!guide.gameObject.activeSelf,"H 隐藏指引，玩家仍可自由参观");
            yield return TapKey(Key.H);yield return Frames(4);Check(a.GuidanceEnabled&&guide.gameObject.activeSelf,"H 恢复当前步骤");
            var pausedAt=fly.position;
            yield return Escape();Check(!guide.gameObject.activeSelf,"主菜单打开时让出画面");
            yield return Escape();yield return Frames(2);
            Check(fly.gameObject.activeInHierarchy&&Vector3.Distance(fly.position,pausedAt)<1.6f,"菜单关闭后金蝶从原处续飞");
            yield return Escape();
            yield return Click("guidance");Check(!a.GuidanceEnabled,"主菜单关闭指引");
            yield return Click("guidance");Check(a.GuidanceEnabled,"主菜单恢复指引");
            yield return Click("guide");yield return Shot("01b_四步养护手册");
            Check(!a.State.garden.guidance.studied,"浏览帮助页不会伪造已读植物档案");
            yield return Escape();yield return Click("progress");yield return Shot("01c_参观与摆放手册");
            yield return ClosePages();
            yield return Middle();yield return Shot("01d_家具分类空态");
            yield return TapKey(Key.E);yield return Shot("01e_植物分类空态");
            yield return TapKey(Key.E);yield return Shot("01f_融合家具分类空态");yield return ClosePages();
            AtExhibit(Sample("F01"));yield return Frames(8);
            var prompt=guide.Find("操作键位/动作").GetComponent<TMP_Text>();
            Check(guide.Find("操作键位").GetComponentsInChildren<InputGlyph>().Any(i=>i.SymbolName=="HoldLeft"),"家具呈现点亮左键的长按鼠标图标");
            Check(prompt&&prompt.text.Contains("collect"),"尚未完成移动教学时也可直接对准展品收藏");
            yield return Shot("01g_展品操作键位");
            yield return Collect("F01");yield return new WaitForSecondsRealtime(.3f);
            Check(a.State.garden.guidance.collected,"真实收藏自动跳过已掌握的新手步骤");
            CheckGuideLayout(guide);yield return Shot("02_收藏完成_下一步");
            var seat=a.plan.Slot("family-reading");
            var ghost=GameObject.Find("目标 / "+seat.id);
            var center=SpatialVisual.BoundsOf(ghost).center;
            AtTarget(center,2);yield return Frames(5);yield return Aim(center);yield return new WaitForSecondsRealtime(.5f);
            Check(a.Targets.HintTarget==seat.id,"注视虚影只显示当前同款的名称与下一步");
            var label=GameObject.Find("注视虚影 · 同款提示");
            foreach(var text in label.GetComponentsInChildren<TMP_Text>())
            {text.ForceMeshUpdate();Check(!text.isTextOverflowing,"目标名称和动作完整显示 / "+text.text);}
            yield return Shot("02b_注视虚影_同款提示");
            a.ShowCaptureInterface(false);yield return Frames(4);Check(a.Targets.HintTarget==null,"无界面截图不保留目标标签");
            a.ShowCaptureInterface(true);yield return new WaitForSecondsRealtime(.5f);
            yield return AimBlank();yield return Frames(4);Check(a.Targets.HintTarget==null,"移开视线立即隐藏目标标签");
            yield return Match(a.plan.Slot("family-reading"));yield return new WaitForSecondsRealtime(.3f);
            Check(a.State.garden.guidance.placed&&a.plan.Count(a.State,2)==1,"第一把椅子安装后指引记录真实进度");
            Check(a.Targets.HintTarget!=seat.id,"安装完成后同款虚影标签消失");
            CheckGuideLayout(guide);yield return Shot("03_安装完成_养护提示");
            yield return SystemMenu();yield return Click("save");yield return Click("load");yield return ClosePages();
            Check(a.State.garden.guidance.placed&&a.State.garden.guidance.collected,"读档保留已掌握步骤");
            a.ShowCaptureInterface(false);yield return Frames(4);
            Check(!guide.gameObject.activeSelf,"作品截图可彻底隐藏引导");
            a.ShowCaptureInterface(true);yield return Frames(4);
            Check(guide.gameObject.activeSelf,"截图后恢复引导");
            yield return AtStation(a.nursery.can);yield return Frames(4);
            Check(powder.gameObject.activeInHierarchy&&!guide.Find("操作键位").gameObject.activeInHierarchy,"查看工具时保留金粉，键位让出工具说明");
            yield return Shot("04_工具说明_无重叠");
            yield return StudySpecies("P02");yield return ClickStation(a.nursery.can);
            Check(powder.gameObject.activeInHierarchy&&!guide.Find("操作键位").gameObject.activeInHierarchy,"手持工具仍有金粉带路");
            AtExhibit(Sample("P02"));yield return Frames(5);yield return Press(1.6f);
            var progress=a.eye.transform.Find("短时空间提示/浇水进度");
            Check(progress&&progress.gameObject.activeSelf&&a.nursery.Progress>.3f&&a.nursery.Progress<.6f,"按住浇水时显示与真实四秒进度一致的进度条");
            yield return Shot("04b_持续浇水_进度条");yield return Release();
            Check(!progress.gameObject.activeSelf,"中断浇水后进度条立即收起");
            yield return WaterSpecies("P02");yield return Right();yield return new WaitForSecondsRealtime(.3f);
            CheckGuideLayout(guide);yield return Shot("05_浇透后_沙漏提示");
            yield return HoldClock();yield return AimSpecimen("P02");yield return SpinCurrent("P02",1);
            yield return new WaitForSecondsRealtime(.4f);
            Check(a.nursery.HintKey==InputSymbol.Right&&a.nursery.Hint.Contains("collect"),"成熟时即时提示明确放回工具与收藏的下一步");
            yield return Shot("06_成熟后_收纳提示");
            yield return Right();yield return Collect("P02");yield return new WaitForSecondsRealtime(.3f);
            Check(a.State.garden.guidance.matureCollected,"完整培养收藏闭环自动推进引导");
            CheckGuideLayout(guide);
            yield return Middle();yield return Click("cat1");yield return Shot("06b_成熟收藏_设计库状态");
            CheckPanelClearance("P02 收纳后原站位");yield return ClosePages();
            a.Say("This plant needs a level surface. Put its shelf or cabinet in place first, then aim at a clear patch. Release the left mouse button once the entire base of the pot rests on the surface.",10);
            yield return Frames(4);
            var caption=a.eye.transform.Find("短时空间提示");
            var corners=new Vector3[4];((RectTransform)caption).GetWorldCorners(corners);
            Check(corners.All(p=>{var v=a.eye.WorldToViewportPoint(p);return v.x>=0&&v.x<=1&&v.y>=0&&v.y<=1;}),"长操作提示换行后仍位于屏幕内");
            yield return Shot("07_长提示_安全换行");
            yield return PanelPlacementRoute();
        }
    }
}
