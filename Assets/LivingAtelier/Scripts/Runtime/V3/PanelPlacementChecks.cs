using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        bool PanelPointClear(Vector3 point,out string blocker)
        {
            Vector3 delta=point-a.eye.transform.position;blocker=null;
            foreach(var hit in Physics.RaycastAll(a.eye.transform.position,delta.normalized,Mathf.Max(0,delta.magnitude-.006f),
                1<<0|1<<8|1<<9|1<<SpatialPlan.FloorLayer,QueryTriggerInteraction.Ignore))
            {
                var t=hit.collider.transform;
                if(hit.collider==a.visitor||t.IsChildOf(a.visitor.transform)||t.IsChildOf(a.eye.transform)||t.IsChildOf(a.Panel.Anchor))continue;
                blocker=hit.collider.name;return false;
            }
            return true;
        }

        void CheckPanelClearance(string context)
        {
            Check(a.Panel.IsOpen,"面板定位验收已打开 / "+context);
            var footer=a.Panel.Anchor.GetComponentsInChildren<TMP_Text>().Where(t=>t.rectTransform.anchoredPosition.y<=-640).ToArray();
            Check(footer.Length>0,"存在真实页脚文字 / "+context);
            foreach(var text in footer)
            {
                var corners=new Vector3[4];text.rectTransform.GetWorldCorners(corners);
                for(int x=0;x<=8;x++)for(int y=0;y<=2;y++)
                {
                    var left=Vector3.Lerp(corners[0],corners[1],y*.5f);var right=Vector3.Lerp(corners[3],corners[2],y*.5f);
                    bool clear=PanelPointClear(Vector3.Lerp(left,right,x/8f),out var blocker);
                    Check(clear,"页脚无遮挡 / "+context+" / "+x+","+y+" / "+blocker);
                }
            }
            foreach(var control in a.Panel.Anchor.GetComponentsInChildren<HoloHit>())
            {
                bool clear=PanelPointClear(control.Point,out var blocker);
                Check(clear,"真实操作点无遮挡 / "+context+" / "+control.key+" / "+blocker);
            }
        }

        Color32[] ReadPanelFrame(RenderTexture target,Texture2D image)
        {
            Canvas.ForceUpdateCanvases();
            a.eye.Render();
            RenderTexture.active=target;
            image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
            image.Apply();
            return image.GetPixels32();
        }

        // Bring geometry through an already-open page. With the gallery depth buffer
        // leaking into the panel, the near and far images differ across the page.
        void CheckForegroundPixels(string page)
        {
            const int layer=30;
            var eye=a.eye;
            var previousTarget=eye.targetTexture;
            var previousActive=RenderTexture.active;
            int previousMask=eye.cullingMask;
            int height=360,width=Mathf.RoundToInt(height*eye.aspect);
            var target=RenderTexture.GetTemporary(width,height,24);
            var image=new Texture2D(width,height,TextureFormat.RGB24,false);
            var blocker=GameObject.CreatePrimitive(PrimitiveType.Quad);
            blocker.layer=layer;
            blocker.GetComponent<Collider>().enabled=false;
            var fixture=blocker.GetComponent<Renderer>();
            fixture.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var opaque=new Material(a.Catalog["F01"].prefab.GetComponentInChildren<MeshRenderer>().sharedMaterial);
            opaque.SetColor("_BaseColor",new Color(.65f,0,.65f));
            var transparent=new Material(Shader.Find("Sprites/Default")){color=new Color(1,0,1,.98f),renderQueue=3990};
            void MoveBlocker(float distance)
            {
                blocker.transform.SetPositionAndRotation(eye.transform.position+eye.transform.forward*distance,eye.transform.rotation);
                blocker.transform.localScale=Vector3.one*(distance*8);
            }
            try
            {
                eye.cullingMask=1<<layer;eye.targetTexture=target;
                foreach(var material in new[]{opaque,transparent})
                {
                    fixture.sharedMaterial=material;
                    MoveBlocker(eye.nearClipPlane+.008f);
                    a.Panel.CaptureVisibility(false);
                    var bare=ReadPanelFrame(target,image);
                    a.Panel.CaptureVisibility(true);
                    var near=ReadPanelFrame(target,image);
                    MoveBlocker(3.2f);
                    var far=ReadPanelFrame(target,image);
                    int total=0,stable=0,visible=0,ink=0;
                    var corners=new Vector3[4];
                    a.Panel.Anchor.GetComponentInChildren<Canvas>().GetComponent<RectTransform>().GetWorldCorners(corners);
                    var lower=eye.WorldToViewportPoint(corners[0]);var upper=eye.WorldToViewportPoint(corners[2]);
                    int left=Mathf.Clamp(Mathf.CeilToInt(lower.x*width)+3,0,width);
                    int right=Mathf.Clamp(Mathf.FloorToInt(upper.x*width)-3,0,width);
                    int bottom=Mathf.Clamp(Mathf.CeilToInt(lower.y*height)+3,0,height);
                    int top=Mathf.Clamp(Mathf.FloorToInt(upper.y*height)-3,0,height);
                    for(int y=bottom;y<top;y++)
                    for(int x=left;x<right;x++)
                    {
                        int k=y*width+x;var n=near[k];var f=far[k];var b=bare[k];
                        if(Mathf.Max(Mathf.Abs(n.r-f.r),Mathf.Abs(n.g-f.g),Mathf.Abs(n.b-f.b))<20)stable++;
                        if(Mathf.Abs(n.g-b.g)>28)visible++;
                        if(n.g<115&&Mathf.Abs(n.r-n.g)<52)ink++;
                        total++;
                    }
                    string state=page+" / "+(material==opaque?"实体":"透明件");
                    Check(stable>total*.95f&&visible>total*.70f&&ink>total*.006f,
                        $"近物移动到屏前后，页面内容在相同位置可见 / {state} / 稳定 {stable}/{total} 可见 {visible} 深色细节 {ink}");
                }
            }
            finally
            {
                a.Panel.CaptureVisibility(true);eye.cullingMask=previousMask;eye.targetTexture=previousTarget;
                RenderTexture.active=previousActive;RenderTexture.ReleaseTemporary(target);
                blocker.SetActive(false);Destroy(blocker);Destroy(opaque);Destroy(transparent);Destroy(image);
            }
        }

        IEnumerator PanelForegroundRoute()
        {
            foreach(string id in new[]{"P02","F01"})
            {
                var exhibit=Sample(id);AtExhibit(exhibit);yield return Frames(5);
                yield return TapKey(UnityEngine.InputSystem.Key.E);
                Check(a.Panel.Page==PanelPage.Inspect&&a.InspectItem==id,"近展品打开档案 "+id);
                yield return Shot(id=="P02"?"01_植物档案":"02_家具档案");
                CheckForegroundPixels(id);
                var barrier=new GameObject("验收用近物碰撞体");
                barrier.transform.SetParent(a.eye.transform,false);
                barrier.transform.localPosition=Vector3.forward*.085f;
                barrier.AddComponent<BoxCollider>().size=new Vector3(.4f,.4f,.01f);
                try
                {
                    var button=id=="P02"?"photoNext":"right";
                    var oldView=a.Panel.AdultViewIndex;var oldButton=a.Panel.Get(button);
                    yield return Click(button);
                    Check(id=="P02"?a.Panel.AdultViewIndex!=oldView:a.Panel.Get(button)!=oldButton,
                        "近物碰撞体前仍可用中央准心翻页或旋转 "+id);
                }
                finally{barrier.SetActive(false);Destroy(barrier);}
                yield return ClosePages();
            }
            yield return Collect("F01");
            yield return Middle();yield return AwaitReadablePanel("带藏品的设计库");
            CheckForegroundPixels("藏品库");yield return Shot("03_藏品库");
            yield return Aim(a.Panel.Get("take:F01").Point);yield return Press(.3f);
            Check(a.Mode==SpatialMode.Placement&&a.Drag.Item=="F01","前景藏品可以拖入展厅");
            yield return Right();yield return Release();yield return ClosePages();
            var sight=GameObject.Find("中心准心").GetComponent<Canvas>();
            var dot=sight.transform.Find("焦点").GetComponent<UnityEngine.UI.Image>();
            var edge=sight.transform.Find("衬底").GetComponent<UnityEngine.UI.Image>();
            float diameter=edge.rectTransform.rect.width*sight.scaleFactor;
            Check(sight.renderMode==RenderMode.ScreenSpaceOverlay&&diameter>=7&&diameter<=14&&
                dot.rectTransform.rect.width<edge.rectTransform.rect.width&&!edge.raycastTarget&&!dot.raycastTarget&&
                dot.color.grayscale>.92f&&edge.color.grayscale<.15f,"居中双色准心，外径 "+diameter.ToString("F1")+" 像素，点击可穿过");
        }

        IEnumerator PanelPlacementRoute()
        {
            Check(a.TestRun,"面板空间验证仅使用隔离验收模式");
            var original=a.visitor.transform.position;var originalLook=a.eye.transform.position+a.eye.transform.forward;
            yield return ClosePages();AtExhibit(Sample("P02"));yield return Frames(5);
            yield return Middle();yield return Click("cat1");yield return AwaitReadablePanel("P02 close plinth");
            CheckPanelClearance("P02 近展台");yield return Shot("08a_近展台_完整页脚");
            var tile=a.Panel.Get("take:P02");Check(tile!=null,"近展台仍可取出成熟植物模型");
            yield return Aim(tile.Point);yield return Press(.28f);
            Check(a.Mode==SpatialMode.Placement&&a.Drag.Item=="P02","缩近后的三维模型仍能实际拖出");
            yield return Right();yield return Release();yield return ClosePages();
            Check(!a.Drag.HasGhost,"取消拖出后无残留模型");

            bool wallFound=false;RaycastHit wall=default;
            for(int i=0;i<16&&!wallFound;i++)
            {
                var direction=Quaternion.Euler(0,i*22.5f,0)*Vector3.forward;
                foreach(var hit in Physics.RaycastAll(a.eye.transform.position,direction,25,1<<0|1<<9,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance))
                {
                    var b=hit.collider.bounds;
                    if(hit.collider==a.visitor||hit.collider.GetComponentInParent<Exhibit>()||b.size.y<2.4f||
                        Mathf.Min(b.size.x,b.size.z)>.6f||Mathf.Max(b.size.x,b.size.z)<3||Mathf.Abs(hit.normal.y)>.05f)continue;
                    wall=hit;wallFound=true;break;
                }
            }
            Check(wallFound,"找到当前场景真实墙面进行近墙验证");
            Stage(wall.point+wall.normal*.43f,wall.point);yield return Frames(5);
            yield return Middle();yield return AwaitReadablePanel("near wall");
            CheckPanelClearance("贴墙打开设计库");yield return Shot("08b_贴墙_完整操作区");
            yield return Click("cat1");Check(a.Panel.Category==CatalogueWing.Botanical,"贴墙时分类按钮仍可点击");
            yield return ClosePages();Stage(original,originalLook);yield return Frames(5);
        }
    }
}
