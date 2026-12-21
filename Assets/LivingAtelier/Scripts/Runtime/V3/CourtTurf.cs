using UnityEngine;
using UnityEngine.Rendering;

namespace Atelier
{
    // One instance is a small patch of individually curved blades; batches follow lawn parcels.
    [ExecuteAlways]
    public sealed class CourtTurf : MonoBehaviour
    {
        public Mesh blades;
        public Material material;
        public Vector4[] plantings;
        struct Batch { public Bounds bounds; public Matrix4x4[] matrices; }
        Batch[] batches;
        readonly Plane[] frustum=new Plane[6];
        const int Capacity=384;

        void OnEnable() { BuildBatches(); RenderPipelineManager.beginCameraRendering+=Draw; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering-=Draw; batches=null; }
        void BuildBatches()
        {
            if(plantings==null) return;
            batches=new Batch[(plantings.Length+Capacity-1)/Capacity];
            for(int start=0;start<plantings.Length;start+=Capacity)
            {
                var first=plantings[start];
                var batch=new Batch{bounds=new Bounds(new Vector3(first.x,first.y,first.z),Vector3.zero),
                    matrices=new Matrix4x4[Mathf.Min(Capacity,plantings.Length-start)]};
                for(int i=0;i<batch.matrices.Length;i++)
                {
                    var p=plantings[start+i]; var pos=new Vector3(p.x,p.y,p.z);
                    batch.bounds.Encapsulate(pos);
                    batch.matrices[i]=Matrix4x4.TRS(pos,Quaternion.Euler(0,p.w,0),Vector3.one);
                }
                batch.bounds.Expand(.46f);
                batches[start/Capacity]=batch;
            }
        }
        void Draw(ScriptableRenderContext context,Camera camera)
        {
            if(!blades||!material||!SystemInfo.supportsInstancing||camera.cameraType==CameraType.Preview||
                (camera.cullingMask & (1 << gameObject.layer))==0) return;
            if(batches==null) BuildBatches();
            if(batches==null) return;
            GeometryUtility.CalculateFrustumPlanes(camera,frustum);
            var eye=camera.transform.position;
            foreach(var batch in batches)
            {
                if(batch.bounds.SqrDistance(eye)>34f*34f || !GeometryUtility.TestPlanesAABB(frustum,batch.bounds)) continue;
                Graphics.DrawMeshInstanced(blades,0,material,batch.matrices,batch.matrices.Length,null,
                    ShadowCastingMode.Off,true,gameObject.layer,camera,LightProbeUsage.Off);
            }
        }
    }
}
