using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Atelier.Authoring
{
    public static partial class AtelierAuthoring
    {
        [MenuItem("Atelier/Audit saved main scene")]
        public static void AuditSavedScene()
        {
            if(EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Leave Play Mode before auditing the saved scene.");
            var scene=SceneManager.GetActiveScene();
            if(scene.isDirty)throw new InvalidOperationException("Save your scene edits before auditing.");
            if(scene.path!=Main)scene=EditorSceneManager.OpenScene(Main);
            var transforms=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
            var catalogAssets=AssetDatabase.FindAssets("t:ItemDefinition",new[]{Root+"Data"})
                .Select(g=>AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            int missing=transforms.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            var renderers=transforms.SelectMany(t=>t.GetComponents<Renderer>()).ToArray();
            int missingMaterials=renderers.SelectMany(r=>r.sharedMaterials).Count(m=>!m||!m.shader);
            int missingMeshes=transforms.SelectMany(t=>t.GetComponents<MeshFilter>()).Count(m=>!m.sharedMesh);
            int brokenItems=catalogAssets.Count(d=>!d.prefab||!d.thumbnail||d.IsPlant && (d.stages.Length!=3 || d.stages.Any(s=>!s)));
            var plates=transforms.Where(t=>t.name.StartsWith("Engraved plate ")).ToArray();
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
            string report=$"scene={scene.path}\nproject={Application.productName}\neditor={Application.unityVersion}\n" +
                $"entry_scenes={string.Join(",",scenes)}\ncatalog={catalogAssets.Length}\nunique_ids={catalogAssets.Select(d=>d.id).Distinct().Count()}\n"+
                $"hierarchy_transforms={transforms.Length}\nrenderers={renderers.Length}\nscene_dependencies={AssetDatabase.GetDependencies(Main,true).Length}\n"+
                $"missing_scripts={missing}\nmissing_renderer_materials={missingMaterials}\nmissing_meshes={missingMeshes}\nincomplete_catalog_records={brokenItems}\n"+
                $"exhibit_plates={plates.Length}\nplates_outside_gallery={plates.Count(t=>t.position.x>=-3)}\n"+
                $"linear={QualitySettings.activeColorSpace}\npipeline={GraphicsSettings.defaultRenderPipeline?.name}\nquality={string.Join(",",QualitySettings.names.Select((n,i)=>n+"="+QualitySettings.GetRenderPipelineAssetAt(i)?.name))}";
            File.WriteAllText("docs/evidence/scene-audit.txt",report);
            if(missing+missingMaterials+missingMeshes+brokenItems!=0 || plates.Length!=9 || plates.Any(t=>t.position.x>=-3) ||
               catalogAssets.Length!=9 || !scenes.SequenceEqual(new[]{Main}))throw new InvalidDataException(report);
            Debug.Log("ATELIER_RELEASE_AUDIT "+report);
        }
    }
}
