using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Atelier
{
    public sealed class StudioHud
    {
        readonly StudioApp app;
        public Canvas Canvas{get;}
        readonly RectTransform root;
        RectTransform pages,panel,studyImage;
        TextMeshProUGUI footer,toast;
        float toastUntil,y;
        static readonly Color ink=new Color(.13f,.18f,.16f),pine=new Color(.18f,.30f,.24f),cream=new Color(.966f,.951f,.91f),muted=new Color(.32f,.38f,.34f);
        static readonly Color paper=new Color(.97f,.96f,.925f,.98f),line=new Color(.72f,.74f,.67f),dark=new Color(.10f,.145f,.125f,.94f);
        public StudioHud(StudioApp owner)
        {
            app=owner;var o=new GameObject("Atelier • interface",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            Canvas=o.GetComponent<Canvas>();Canvas.renderMode=RenderMode.ScreenSpaceOverlay;Canvas.sortingOrder=20;root=(RectTransform)o.transform;
            var scale=o.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1600,900);scale.matchWidthOrHeight=.53f;
            var events=new GameObject("Input routing",typeof(EventSystem),typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            var bottom=Rect(root,"Action caption",0,0,1,0,22,18,-22,70);
            Background(bottom,dark,false);footer=Text(bottom,"",19,cream,TextAlignmentOptions.MidlineLeft,14);
            var notification=Rect(root,"Notification",.14f,0,.86f,0,0,78,0,127);
            toast=Text(notification,"",18,cream,TextAlignmentOptions.Center,10);
            Background(notification,pine,false);notification.gameObject.SetActive(false);
        }
        static RectTransform Rect(Transform parent,string name,float ax,float ay,float bx,float by,float l,float b,float r,float t)
        {
            var o=new GameObject(name,typeof(RectTransform));var rt=(RectTransform)o.transform;rt.SetParent(parent,false);
            rt.anchorMin=new Vector2(ax,ay);rt.anchorMax=new Vector2(bx,by);rt.offsetMin=new Vector2(l,b);rt.offsetMax=new Vector2(r,t);return rt;
        }
        static RectTransform Box(Transform par,string name,float x,float y,float w,float h)
            =>Rect(par,name,0,1,0,1,x,-y-h,x+w,-y);
        static Image Background(RectTransform rt,Color c,bool block)
        {var image=rt.gameObject.AddComponent<Image>();image.color=c;image.raycastTarget=block;return image;}
        static TextMeshProUGUI Text(RectTransform parent,string s,float size,Color c,TextAlignmentOptions align=TextAlignmentOptions.MidlineLeft,int pad=0)
        {
            var rt=Rect(parent,"Type",0,0,1,1,pad,0,-pad,0);
            var t=rt.gameObject.AddComponent<TextMeshProUGUI>();t.font=TMP_Settings.defaultFontAsset;t.text=s;t.fontSize=size;t.color=c;
            t.alignment=align;t.enableWordWrapping=true;t.raycastTarget=false;return t;
        }
        static void Button(RectTransform rect,string label,Action action,bool filled=false)
        {
            var img=Background(rect,filled?pine:new Color(.884f,.889f,.833f),true);var b=rect.gameObject.AddComponent<Button>();
            b.targetGraphic=img;b.navigation=new Navigation{mode=Navigation.Mode.None};
            var colors=b.colors;colors.highlightedColor=new Color(.93f,.97f,.91f);colors.pressedColor=new Color(.76f,.84f,.75f);b.colors=colors;
            var caption=Text(rect,label,19,filled?Color.white:ink,TextAlignmentOptions.Center,5);
            caption.enableWordWrapping=false;caption.enableAutoSizing=true;caption.fontSizeMin=16;caption.fontSizeMax=19;
            b.onClick.AddListener(()=>action());
        }
        void Brand()
        {
            var mast=Box(pages,"Masthead",22,20,338,78);Background(mast,dark,false);
            Text(Box(mast,"Title",15,9,306,32),"L I V I N G   A T E L I E R",23,cream);
            Text(Box(mast,"Series",16,47,304,19),"共生空间设计馆　/　空间研究 01",13,new Color(.76f,.81f,.70f));
            var rule=Box(mast,"Index line",16,41,305,1);Background(rule,new Color(.45f,.52f,.43f),false);
        }
        public void Rebuild()
        {
            if(pages)DesignView.Retire(pages.gameObject);
            pages=Rect(root,"Current mode",0,0,1,1,0,0,0,0);pages.SetAsFirstSibling();studyImage=null;Brand();
            if(app.Mode==Mode.Explore)
            {
                var target=Rect(pages,"Focus point",.5f,.5f,.5f,.5f,-2,-2,2,2);Background(target,cream,false);
                var tag=Rect(pages,"操作指南",1,1,1,1,-288,-68,-22,-20);Background(tag,dark,false);
                Text(tag,"按 H 查看操作步骤",18,cream,TextAlignmentOptions.Center);
                return;
            }
            var nav=Rect(pages,"Studio navigation",1,1,1,1,-780,-64,-22,-20);
            
            Mode[] modes={Mode.Explore,Mode.Library,Mode.Arrange,Mode.Environment,Mode.Review,Mode.Pause};
            for(int i=0;i<modes.Length;i++)
            {var mode=modes[i];string label=StudioLanguage.ModeName(mode);Button(Box(nav,label,i*126,0,122,43),label,()=>app.Switch(mode),app.Mode==mode);}
            panel=Box(pages,"Studio sheet",22,112,354,630);Background(panel,paper,true);y=16;
            Row("操作手册　/　"+StudioLanguage.ModeName(app.Mode),15,25,muted);
            switch(app.Mode)
            {
                case Mode.Inspect: Inspect();break;
                case Mode.Library: Library();break;
                case Mode.Arrange: Arrange();break;
                case Mode.Environment: Atmosphere();break;
                case Mode.Review: Review();break;
                case Mode.Pause: Menu();break;
            }
            panel.sizeDelta=new Vector2(354,Mathf.Max(135,y+11));
        }
        void Row(string s,int size,float h,Color c)
        {Text(Box(panel,"Line",17,y,319,h),s,size,c);y+=h;}
        void Heading(string s){Row(s,34,48,ink);Background(Box(panel,"Hairline",17,y+3,319,1),line,false);y+=13;}
        void Btn(string s,Action fn,bool hero=false){Button(Box(panel,s,17,y,320,38),s,fn,hero);y+=44;}
        void Pair(string a,Action x,string b,Action z,bool first=false)
        {Button(Box(panel,a,17,y,157,36),a,x,first);Button(Box(panel,b,180,y,157,36),b,z,!first);y+=42;}
        void Inspect()
        {
            if(!app.Study.Definition){Heading("查看展品");return;}
            var d=app.Study.Definition;Heading(d.title);
            studyImage=Box(panel,"Turntable",17,y,320,199);var img=studyImage.gameObject.AddComponent<RawImage>();img.texture=app.Study.Image;y+=205;
            Row("拖动旋转物品，滚轮拉近或拉远",16,28,muted);Row(d.description,19,65,ink);
            Row(d.dimensions+"    ·    "+d.materials,16,42,muted);Row("来源　/　AI 辅助建模原型",14,24,muted);
            if(!d.IsPlant)Btn("预览饰面　/　"+StudioLanguage.Finish(app.Study.Variant),()=>{app.Study.SetVariant(Next(app.Study.Variant));Rebuild();});
            Btn(app.State.selectedCatalogIds.Contains(d.id)?"已加入设计库":"加入设计库",app.Collect,true);
            Pair("设计库 B",()=>app.Switch(Mode.Library),"返回漫游 Esc",()=>app.Switch(Mode.Explore));
        }
        static string Next(string variant)=>variant=="Natural"?"Smoked":variant=="Smoked"?"Chalk":"Natural";
        public bool OverStudy()=>studyImage && Mouse.current!=null && RectTransformUtility.RectangleContainsScreenPoint(studyImage,Mouse.current.position.ReadValue());
        void Library()
        {
            Heading("我的设计库");
            Pair("家具",()=>{app.Filter="Furniture";Rebuild();},"植物",()=>{app.Filter="Plants";Rebuild();},app.Filter=="Furniture");
            var selected=app.State.selectedCatalogIds.Where(id=>app.Catalog[id].IsPlant==(app.Filter=="Plants")).ToList();
            if(selected.Count==0)
            {
                Row("先到展区对准展品，按 E 查看，再点「加入设计库」。",20,100,ink);
                Btn("前往展区",()=>app.Travel("Gallery"),true);return;
            }
            if(!selected.Contains(app.ActiveItem))app.ActiveItem=selected[0];
            foreach(var id in selected)
            {
                var d=app.Catalog[id];var card=Box(panel,d.title,17,y,320,48);
                var img=Background(card,id==app.ActiveItem?pine:new Color(.86f,.87f,.81f),true);
                var b=card.gameObject.AddComponent<Button>();b.targetGraphic=img;b.onClick.AddListener(()=>{app.ActiveItem=id;Rebuild();});
                if(d.thumbnail){var thumb=Box(card,"Model image",2,2,58,44).gameObject.AddComponent<RawImage>();thumb.texture=d.thumbnail;thumb.raycastTarget=false;}
                Text(Box(card,"Item",70,0,246,48),d.id+"    "+d.title,19,id==app.ActiveItem?cream:ink);y+=52;
            }
            y+=8;Btn("摆放　/　"+app.Catalog[app.ActiveItem].title,()=>app.Place(app.ActiveItem),true);
            Btn("从设计库移除",()=>{string id=app.ActiveItem;app.Edit(s=>s.selectedCatalogIds.Remove(id));app.Notice("已从设计库移除，已摆放的物品仍在原处。");});
        }
        void Arrange()
        {
            Heading("布置");Row($"家具 {app.State.placedFurniture.Count} / 14 件　　植物 {app.State.placedPlants.Count} / 8 株",17,31,muted);
            if(app.Placement.Pending!=null)
            {
                Row("正在摆放　/　"+app.Catalog[app.Placement.Pending].title,23,45,ink);
                Row(app.Catalog[app.Placement.Pending].IsPlant?"把指针移到有圆环标记的空种植位，单击种下。":"把指针移到设计区地面，按 Q 或 E 每次旋转 15°，单击确认。",19,78,ink);
                Btn("取消摆放 Esc",()=>{app.Placement.Cancel();Rebuild();});return;
            }
            var p=app.State.Piece(app.Placement.Selected);var v=app.State.Plant(app.Placement.Selected);
            if(p==null && v==null)Row("单击设计区的物品可以编辑。要添加新物品，先打开设计库。",19,84,ink);
            else
            {
                var d=app.Catalog[p?.itemId??v.plantId];Row(d.title,25,39,ink);
                if(p!=null)
                {
                    Btn("饰面　/　"+StudioLanguage.Finish(p.materialVariantId),()=>app.Material(Next(p.materialVariantId)));
                    if(p.itemId=="F05")Btn(p.lampEnabled?"灯光　/　已开启":"灯光　/　已关闭",()=>app.Edit(s=>s.Piece(p.instanceId).lampEnabled=!p.lampEnabled));
                    if(p.itemId=="F04"){Row("百叶开合程度",17,27,muted);Slider(p.screenOpenness,app.SetOpenness,()=>app.FinishOpenness(true));}
                }
                if(v!=null)Row(app.PlantInfo(v),18,65,ink);
                Pair("移动",app.Placement.MoveSelected,"删除",app.Placement.Remove,true);
            }
            Btn("打开设计库 B",()=>app.Switch(Mode.Library),true);Btn("撤销上一步",app.Undo);
        }
        void Slider(float initial,Action<float> change,Action end=null)
        {
            var bar=Box(panel,"Slider",19,y,316,27);Background(bar,new Color(.80f,.82f,.76f),true);
            var handle=Rect(bar,"Thumb",0,0,0,1,-7,0,7,0);Background(handle,pine,true);
            var slider=bar.gameObject.AddComponent<Slider>();slider.handleRect=handle;slider.targetGraphic=handle.GetComponent<Image>();
            slider.value=initial;slider.onValueChanged.AddListener(v=>change(v));slider.navigation=new Navigation{mode=Navigation.Mode.None};
            if(end!=null){var hook=bar.gameObject.AddComponent<SliderCommit>();hook.end=end;}
            y+=37;
        }
        void Atmosphere()
        {
            Heading("环境");Row("观赏时间",15,24,muted);
            Pair("清晨",()=>app.Edit(s=>s.environmentPresetId="Morning"),"黄昏",()=>app.Edit(s=>s.environmentPresetId="Dusk"),app.State.environmentPresetId=="Morning");
            Row("墙面饰面",15,25,muted);
            Pair("暖白灰泥",()=>app.Edit(s=>s.wallFinishId="Warm Plaster"),"浅色石材",()=>app.Edit(s=>s.wallFinishId="Soft Stone"),app.State.wallFinishId=="Warm Plaster");
            Row("植物成长",15,24,muted);Row("先在漫游中给植物浇水。每次预览，采光合适且已浇水的植物会长大一个阶段。",18,63,ink);
            Btn("预览成长",app.Growth,true);
            Row("清晨和黄昏只改变观赏氛围。植物采光由所在区域和百叶隔断的开合决定。",16,62,muted);
            Row("音量",17,25,muted);Slider(app.environment.volume,v=>app.environment.volume=v);
            Btn("撤销上一步",app.Undo);
        }
        void Review()
        {
            Heading("方案展示");Row("当前机位　/　"+app.Views[app.ReviewIndex],17,32,muted);
            Pair("上一机位",()=>app.ChooseView(app.ReviewIndex-1),"下一机位",()=>app.ChooseView(app.ReviewIndex+1));
            Row(app.Before?"对比前　/　初始布置":"对比后　/　我的方案",22,44,ink);
            Btn(app.Before?"查看我的方案":"对比初始布置",app.Compare);
            Btn("导出纯场景截图",()=>app.Capture(false),true);Btn("导出带界面的截图",()=>app.Capture(true));
            Row("截图保存到本机的 Captures 文件夹，导出成功后会显示完整路径。",17,63,muted);
        }
        void Menu()
        {
            Heading(app.Help?"操作指南":"主菜单");
            if(app.Help)
            {
                Row("1　查看展品",20,30,ink);Row("按 G 到椅子前，按 E 查看。拖动旋转，滚轮缩放。",17,46,muted);
                Row("2　收进设计库",20,30,ink);Row("点「加入设计库」，按 B 打开设计库。",17,34,muted);
                Row("3　摆放家具",20,30,ink);Row("选中椅子，点「摆放」。指向设计区地面，按 Q 或 E 旋转，单击放下。Ctrl+Z 撤销。",17,58,muted);
                Row("4　给植物浇水",20,30,ink);Row("按 Tab 回到漫游，按 Esc 选「前往庭院」。对准植物按住 F 约 1.5 秒。",17,48,muted);
                Row("5　预览成长与展示",20,30,ink);Row("按 N 点「预览成长」。采光合适且已浇水的植物会长大一级。按 V 可对比和截图。",17,58,muted);
                Row("6　保存与恢复",20,30,ink);Row("回到漫游后按 Esc，点「保存方案」。下次启动，在同一菜单点「读取方案」。",17,48,muted);
                Row("操作补充：Delete 删除所选物品，F12 截图。",16,38,muted);
                Btn("返回主菜单",()=>{app.Help=false;Rebuild();});return;
            }
            Btn("继续漫游",()=>app.Switch(Mode.Explore),true);
            Pair("前往展区",()=>app.Travel("Gallery"),"前往庭院",()=>app.Travel("Courtyard"));
            Pair("保存方案",()=>app.SaveLoad(false),"读取方案",()=>app.SaveLoad(true),true);
            Btn("操作指南 H",()=>{app.Help=true;Rebuild();});
            Btn("画质　/　"+(QualitySettings.GetQualityLevel()<2?"流畅":"高画质"),()=>{
                QualitySettings.SetQualityLevel(QualitySettings.GetQualityLevel()<2?QualitySettings.names.Length-1:0,true);QualitySettings.vSyncCount=0;Rebuild();});
            Btn(app.ConfirmReset?"确认恢复初始布置":"恢复初始布置",app.ResetLayout);
            Btn(app.ConfirmQuit?"确认退出程序":"退出程序",app.Quit);
        }
        public void Toast(string msg)
        {toast.text=msg;toastUntil=Time.unscaledTime+4.8f;toast.transform.parent.gameObject.SetActive(true);}
        public void Tick()
        {
            if(toast.transform.parent.gameObject.activeSelf && Time.unscaledTime>toastUntil)toast.transform.parent.gameObject.SetActive(false);
            string text;
            if(app.Mode==Mode.Explore)
            {
                var hit=app.Player.Target;
                if(hit)
                {
                    var p=app.State.Plant(hit.instanceId);
                    text=p==null?"按 E 查看　/　"+app.Catalog[hit.itemId].title:
                        app.Catalog[hit.itemId].title+"    /    "+app.PlantInfo(p)+(app.Player.WaterFraction>0?$"　/　浇水中 {app.Player.WaterFraction:P0}":"　/　按住 F 浇水");
                }
                else text="WASD 移动　·　鼠标环视　·　G 前往展区　·　E 查看展品　·　Esc 打开主菜单";
            }
            else if(app.Mode==Mode.Arrange)text=app.Placement.Pending!=null?(app.Placement.Valid?"可放置　/　":"不可放置　/　")+app.Placement.Feedback:"单击选中　·　拖动移动　·　B 设计库　·　Ctrl+Z 撤销　·　Tab 返回漫游";
            else text=app.Mode==Mode.Review?"展示模式　/　用同一机位对比两套方案　·　F12 保存当前画面　·　Esc 返回漫游":"LIVING ATELIER    /    "+StudioLanguage.ModeName(app.Mode)+"　·　Esc 返回漫游";
            if(footer.text!=text)footer.text=text;
        }
    }
    public sealed class SliderCommit : MonoBehaviour,IPointerUpHandler
    {public Action end;public void OnPointerUp(PointerEventData e)=>end?.Invoke();}
}
