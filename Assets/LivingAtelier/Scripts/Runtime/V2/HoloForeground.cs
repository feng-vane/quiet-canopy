using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Atelier.V2
{
    // Composite the whole instrument after the gallery. Its miniature objects still
    // depth-test against each other, while glass, flowers and walls stay behind it.
    internal sealed class HoloForeground
    {
        const int VisualLayer = 13;
        const int Layers = (1 << VisualLayer) | (1 << SpatialPlan.PanelLayer);
        readonly Camera eye;
        readonly UniversalAdditionalCameraData baseData;
        readonly int originalLayers;
        public Camera View { get; }

        public HoloForeground(Camera eye)
        {
            this.eye = eye;
            baseData = eye.GetUniversalAdditionalCameraData();
            originalLayers = eye.cullingMask & Layers;
            eye.cullingMask &= ~Layers;

            View = new GameObject("全息面板前景").AddComponent<Camera>();
            View.enabled = false;
            View.transform.SetParent(eye.transform, false);
            View.cullingMask = Layers;
            View.useOcclusionCulling = false;
            var overlay = View.GetUniversalAdditionalCameraData();
            overlay.renderType = CameraRenderType.Overlay;
            // A new URP overlay clears depth by default and preserves the base color.
            overlay.renderShadows = false;
            overlay.renderPostProcessing = false;
            baseData.cameraStack.Add(View);
            RenderPipelineManager.beginCameraRendering += BeforeRender;
        }

        void BeforeRender(ScriptableRenderContext context, Camera camera)
        {
            if (camera == View)
            {
                // A stack can also be rendered into a photo target. Emit the
                // world-space Canvas geometry for this camera before URP culls it.
                ScriptableRenderContext.EmitGeometryForCamera(View);
                return;
            }
            if (camera != eye || !View.enabled) return;
            View.rect = eye.rect;
            View.aspect = eye.aspect;
            View.orthographic = eye.orthographic;
            View.orthographicSize = eye.orthographicSize;
            View.fieldOfView = eye.fieldOfView;
            View.nearClipPlane = Mathf.Min(.01f, eye.nearClipPlane);
            View.farClipPlane = eye.farClipPlane;
        }

        public static void Assign(Transform root)
        {
            foreach (var part in root.GetComponentsInChildren<Transform>(true))
                if (part.gameObject.layer != SpatialPlan.PanelLayer)
                    part.gameObject.layer = VisualLayer;
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeRender;
            if (baseData) baseData.cameraStack?.Remove(View);
            if (eye) eye.cullingMask |= originalLayers;
            if (View) DesignView.Retire(View.gameObject);
        }
    }
}
