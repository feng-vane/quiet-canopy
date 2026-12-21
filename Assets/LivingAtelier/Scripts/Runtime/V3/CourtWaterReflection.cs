using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Atelier
{
    [DisallowMultipleComponent]
    public sealed class CourtWaterReflection : MonoBehaviour
    {
        public const float SurfaceHeight = -.178f;
        public Renderer perimeterSurface;
        public Bounds[] perimeterBays;
        Camera viewer, reflection;
        RenderTexture texture;
        Renderer surface;
        MaterialPropertyBlock properties;
        readonly Plane[] planes = new Plane[6];
        Vector3 lastPosition;
        Quaternion lastRotation;
        float lastExposure = -1, nextRefresh, lastFov, lastAspect;
        bool rendering;

        void OnEnable()
        {
            surface=GetComponent<Renderer>();
            properties=new MaterialPropertyBlock();
            RenderPipelineManager.beginCameraRendering+=BeforeRender;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering-=BeforeRender;
            if(reflection)Destroy(reflection.gameObject);
            if(texture){texture.Release();Destroy(texture);}
            reflection=null;texture=null;
        }

        void BeforeRender(ScriptableRenderContext context, Camera camera)
        {
            if(!viewer)viewer=Camera.main;
            if(rendering || !surface || camera!=viewer || camera.transform.position.y<SurfaceHeight) return;
            GeometryUtility.CalculateFrustumPlanes(camera,planes);
            bool visible=GeometryUtility.TestPlanesAABB(planes,surface.bounds);
            if(!visible && perimeterSurface && perimeterBays!=null)
                foreach(var bay in perimeterBays)if(GeometryUtility.TestPlanesAABB(planes,bay)){visible=true;break;}
            if(!visible)return;
            float exposure=RenderSettings.skybox && RenderSettings.skybox.HasProperty("_Exposure")?RenderSettings.skybox.GetFloat("_Exposure"):1;
            bool stationary=Vector3.SqrMagnitude(camera.transform.position-lastPosition)<.00036f &&
                Quaternion.Angle(lastRotation,camera.transform.rotation)<.38f && Mathf.Abs(exposure-lastExposure)<.016f &&
                Mathf.Abs(lastFov-camera.fieldOfView)<.01f && Mathf.Abs(lastAspect-camera.aspect)<.001f;
            if(texture && (stationary || Time.unscaledTime<nextRefresh && !camera.targetTexture))return;
            if(!reflection)
            {
                var go=new GameObject("庭院水面倒影"){hideFlags=HideFlags.HideAndDontSave};
                reflection=go.AddComponent<Camera>();reflection.enabled=false;
                var data=reflection.GetUniversalAdditionalCameraData();
                data.renderShadows=false;data.requiresColorOption=CameraOverrideOption.Off;data.requiresDepthOption=CameraOverrideOption.Off;
                data.renderPostProcessing=false;
            }
            int width=640,height=Mathf.Max(180,Mathf.RoundToInt(width/camera.aspect));
            if(!texture || texture.height!=height){
                if(texture){texture.Release();Destroy(texture);}
                texture=new RenderTexture(width,height,16,RenderTextureFormat.ARGBHalf){
                    name="庭院倒影",hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
                };
                texture.Create();
            }
            reflection.CopyFrom(camera);reflection.enabled=false;reflection.targetTexture=texture;
            reflection.cullingMask=camera.cullingMask & ~(1<<gameObject.layer);
            reflection.allowMSAA=false;reflection.useOcclusionCulling=false;reflection.clearFlags=CameraClearFlags.Skybox;
            var mirror=Matrix4x4.identity;mirror.m11=-1;mirror.m13=2*SurfaceHeight;
            reflection.transform.position=mirror.MultiplyPoint3x4(camera.transform.position);
            reflection.transform.rotation=Quaternion.LookRotation(mirror.MultiplyVector(camera.transform.forward),-mirror.MultiplyVector(camera.transform.up));
            var view=camera.worldToCameraMatrix*mirror;reflection.worldToCameraMatrix=view;
            var pos=view.MultiplyPoint3x4(Vector3.up*(SurfaceHeight+.015f));
            var n=view.MultiplyVector(Vector3.up).normalized;
            reflection.projectionMatrix=camera.CalculateObliqueMatrix(new Vector4(n.x,n.y,n.z,-Vector3.Dot(pos,n)));
            bool previous=GL.invertCulling;
            try{
                rendering=true;GL.invertCulling=!previous;
                UniversalRenderPipeline.RenderSingleCamera(context,reflection);
            }finally{GL.invertCulling=previous;rendering=false;}
            surface.GetPropertyBlock(properties);
            properties.SetTexture("_CourtMirror",texture);
            properties.SetMatrix("_MirrorVP",GL.GetGPUProjectionMatrix(reflection.projectionMatrix,true)*view);
            properties.SetFloat("_MirrorReady",1);surface.SetPropertyBlock(properties);
            if(perimeterSurface)perimeterSurface.SetPropertyBlock(properties);
            lastFov=camera.fieldOfView;lastAspect=camera.aspect;
            lastPosition=camera.transform.position;lastRotation=camera.transform.rotation;lastExposure=exposure;
            nextRefresh=Time.unscaledTime+.065f;
        }
    }
}
