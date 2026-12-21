using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Atelier.Authoring
{
    public static partial class AtelierAuthoring
    {
        // The early study revealed a baked FBX conversion on single-mesh plant
        // roots. Keep its authored child transform under a metre-aligned prefab root.
        static void NormalizeEarlyPlants()
        {
            foreach(string key in new[]{"P01_0","P01_1","P01_2"})
            {
                string path=Root+"Prefabs/"+key+".prefab";var p=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if(!p || Quaternion.Angle(p.transform.localRotation,Quaternion.identity)<.01f)continue;
                string backup="SourceArt/StudyBackups/"+key+".prefab.txt";
                Directory.CreateDirectory(Path.GetDirectoryName(backup));if(!File.Exists(backup))File.Copy(path,backup);
                var root=new GameObject(key);var visual=Model(key);visual.transform.SetParent(root.transform,false);visual.name="Foliage mesh";
                PrefabUtility.SaveAsPrefabAsset(root,path);UnityEngine.Object.DestroyImmediate(root);
            }
        }
        static void RefineShadows()
        {
            foreach(var quality in new[]{"Gallery","Compact"})
            {
                var rp=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Root+"Settings/"+quality+".asset");
                var s=new SerializedObject(rp);
                s.FindProperty("m_SoftShadowsSupported").boolValue=true;
                s.FindProperty("m_MainLightShadowmapResolution").intValue=quality=="Gallery"?4096:2048;
                s.FindProperty("m_ShadowCascadeCount").intValue=quality=="Gallery"?2:1;
                s.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(rp);
            }
        }
        static void ContactSheets()
        {
            foreach(var d in catalog)
            {
                string path=Root+"UI/"+d.id+".png";
                if(!File.Exists(path))
                {
                    var rig=new InspectionRig();
                    try{
                        rig.Open(d);var cam=Camera.allCameras.Single(c=>c.targetTexture==rig.Image);
                        cam.Render();var old=RenderTexture.active;RenderTexture.active=rig.Image;
                        var tex=new Texture2D(rig.Image.width,rig.Image.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0);tex.Apply();
                        File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);RenderTexture.active=old;
                    }finally{
                        // InspectionRig releases runtime objects; editor thumbnails are only rendered in this temporary scope.
                        var o=GameObject.Find("Isolated object study");if(o)UnityEngine.Object.DestroyImmediate(o);
                        if(rig.Image){rig.Image.Release();UnityEngine.Object.DestroyImmediate(rig.Image);}
                    }
                    AssetDatabase.ImportAsset(path);
                }
                if(!d.thumbnail){d.thumbnail=AssetDatabase.LoadAssetAtPath<Texture2D>(path);EditorUtility.SetDirty(d);}
            }
        }
        public static void FinalizeAndBuild(){FinalizeStudy();Build();}
        [MenuItem("Atelier/Finalize missing production assets")]
        public static void FinalizeStudy()
        {
            Surfaces();NormalizeEarlyPlants();Assemble();RefineShadows();ContactSheets();AssetDatabase.SaveAssets();
            var scene=SceneManager.GetActiveScene();var all=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
            int missing=all.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            int broken=all.SelectMany(t=>t.GetComponents<Renderer>()).SelectMany(r=>r.sharedMaterials).Count(m=>m==null || m.shader==null);
            foreach(var d in catalog)
            {
                if(!d.prefab||!d.thumbnail||d.IsPlant && (d.stages.Length!=3 || d.stages.Any(s=>!s)))throw new Exception("Incomplete catalog "+d.id);
            }
            var message=$"scene={scene.path}\ncatalog={catalog.Count}\nhierarchy_transforms={all.Length}\nmissing_scripts={missing}\nmissing_renderer_materials={broken}\nlinear={QualitySettings.activeColorSpace}\npipeline={GraphicsSettings.defaultRenderPipeline.name}\nquality={string.Join(",",QualitySettings.names.Select((v,i)=>v+"="+QualitySettings.GetRenderPipelineAssetAt(i)?.name))}";
            File.WriteAllText("docs/evidence/scene-audit.txt",message);
            if(missing!=0 || broken!=0 || catalog.Count!=9)throw new Exception(message);
            CaptureStudy();
            Debug.Log("ATELIER_AUDIT "+message);
        }
    }
}
