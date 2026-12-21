using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Atelier
{
    public sealed class InspectionRig
    {
        const int Layer=30;
        GameObject scene,model;
        Camera camera;
        public RenderTexture Image{get;private set;}
        public ItemDefinition Definition{get;private set;}
        public string Variant{get;private set;}="Natural";
        float yaw=24,pitch=12,zoom=1;
        Vector3 focus;float radius;
        public void Open(ItemDefinition d)
        {
            Close();Definition=d;Variant="Natural";yaw=d.id=="F01"?202:24;pitch=12;zoom=1;
            scene=new GameObject("Isolated object study");scene.transform.position=new Vector3(1200,480,1200);
            model=DesignView.Spawn(d.IsPlant?d.stages[2]:d.prefab,scene.transform);
            foreach(var t in model.GetComponentsInChildren<Transform>())t.gameObject.layer=Layer;
            var renders=model.GetComponentsInChildren<Renderer>();var bounds=renders[0].bounds;
            foreach(var r in renders)bounds.Encapsulate(r.bounds);focus=bounds.center;radius=Mathf.Max(.24f,bounds.extents.magnitude);
            var rig=new GameObject("Object study lens");rig.transform.SetParent(scene.transform,true);camera=rig.AddComponent<Camera>();
            Image=new RenderTexture(640,512,24);Image.Create();camera.targetTexture=Image;camera.cullingMask=1<<Layer;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.77f,.78f,.70f);camera.fieldOfView=33;camera.nearClipPlane=.02f;camera.farClipPlane=20;
            camera.GetUniversalAdditionalCameraData().renderShadows=false;
            var key=new GameObject("Study softbox").AddComponent<Light>();key.transform.SetParent(scene.transform,false);
            key.transform.localPosition=new Vector3(-1.1f,2,-1.2f);key.type=LightType.Point;key.range=6;key.intensity=3f;key.cullingMask=1<<Layer;
            Position();
        }
        public void SetVariant(string value){Variant=value;if(model)DesignView.Tint(model,value);}
        public void Update(bool overImage)
        {
            if(!overImage || Mouse.current==null)return;
            if(Mouse.current.leftButton.isPressed){var d=Mouse.current.delta.ReadValue();yaw+=d.x*.44f;pitch=Mathf.Clamp(pitch+d.y*.31f,-50,72);}
            zoom=Mathf.Clamp(zoom-Mouse.current.scroll.y.ReadValue()*.0013f,.62f,1.6f);Position();
        }
        void Position()
        {camera.transform.position=focus+Quaternion.Euler(pitch,yaw,0)*Vector3.back*(radius*3.05f*zoom);camera.transform.LookAt(focus);}
        public void Close()
        {
            if(camera)camera.targetTexture=null;
            if(Image){Image.Release();Object.Destroy(Image);Image=null;}
            DesignView.Retire(scene);scene=null;Definition=null;
        }
    }
}
