using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Atelier.Authoring
{
    public static partial class AtelierAuthoring
    {
        static Material GhostSurface()
        {
            string path=Root+"Art/Materials/Placement glass.mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m)return m;
            m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.name="Placement glass";
            m.SetColor("_BaseColor",new Color(.27f,.67f,.48f,.55f));m.SetFloat("_Surface",1);
            m.SetFloat("_SrcBlend",5);m.SetFloat("_DstBlend",10);m.SetFloat("_ZWrite",0);m.renderQueue=3000;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.SetOverrideTag("RenderType","Transparent");AssetDatabase.CreateAsset(m,path);return m;
        }
        public static void BuildFirstPlayable()
        {
            var scene=EditorSceneManager.OpenScene(Slice);
            var host=Object.FindObjectOfType<StudioApp>();
            if(!host.previewSurface)
            {
                Directory.CreateDirectory(".local/scene-backups");File.Copy(Slice,".local/scene-backups/Study_before_preview_binding.unity",false);
                host.previewSurface=GhostSurface();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            Build();
        }
    }
}
