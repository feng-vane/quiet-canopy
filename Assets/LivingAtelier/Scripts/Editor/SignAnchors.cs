using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Atelier.Authoring
{
    public static partial class AtelierAuthoring
    {
        static void AnchorSign(TextMeshPro label,Vector3 position)
        {
            // TMP's RectTransform serializes anchored XY, which can be reset when
            // saved directly under a non-RectTransform. The carrier owns world pose.
            var support=new GameObject("Sign carrier • "+label.name);
            support.transform.SetParent(building,false);support.transform.position=position;
            label.transform.SetParent(support.transform,false);
            label.rectTransform.anchoredPosition3D=Vector3.zero;label.transform.localRotation=Quaternion.identity;
        }
        public static void AlignSignsAndBuild()
        {
            Polish();
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            building=GameObject.Find("Pavilion • architecture and finishes").transform;
            if(!GameObject.Find("Studio signage • revision 3"))
            {
                string backup=".local/scene-backups/Main_pre_sign_anchors.unity";
                if(!File.Exists(backup))File.Copy(Main,backup);
                var labels=building.GetComponentsInChildren<TextMeshPro>();
                var plates=building.GetComponentsInChildren<Transform>().Where(t=>t.name=="Engraved specimen plate").ToList();
                foreach(var label in labels)
                {
                    var name=label.name;
                    if(name.StartsWith("Inscription F0")||name.StartsWith("Inscription P0"))
                    {
                        var id=name.Substring("Inscription ".Length,3);
                        var plinth=GameObject.Find("Gallery plinth "+id).transform;var point=plinth.position;
                        point.y=id.StartsWith("P")?.58f:.075f;point.z-=plinth.localScale.z*.5f+.021f;
                        var plate=plates.OrderBy(t=>Mathf.Abs(t.position.z-point.z)).First();plates.Remove(plate);
                        plate.position=point;plate.name="Engraved plate "+id;
                        AnchorSign(label,point-Vector3.forward*.012f);
                    }
                    else
                    {
                        Vector3 p=name.Contains("L I V I N G")?new Vector3(4.54f,2.55f,6.79f):
                            name.Contains("S P A T I A L")?new Vector3(4.54f,2.20f,6.79f):
                            name.Contains("G A L L E R Y")?new Vector3(-4.47f,2.53f,6.79f):new Vector3(4.55f,1.63f,6.79f);
                        AnchorSign(label,p);
                    }
                }
                new GameObject("Studio signage • revision 3");EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            // Reopen before verifying so the check also covers serialization.
            EditorSceneManager.OpenScene(Main);
            var wordmark=GameObject.FindObjectsOfType<TextMeshPro>().Single(t=>t.name.Contains("L I V I N G"));
            if(wordmark.fontSize>2.60f)
            {
                string previous=".local/scene-backups/Main_pre_wordmark_optics.unity";
                if(!File.Exists(previous))File.Copy(Main,previous);
                wordmark.fontSize=2.53f;
                var active=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(active);EditorSceneManager.SaveScene(active);
            }
            foreach(var plate in GameObject.FindObjectsOfType<TextMeshPro>().Where(t=>t.name.StartsWith("Inscription F0")||t.name.StartsWith("Inscription P0")))
                if(plate.transform.position.x> -3.0f)throw new System.Exception("Specimen label outside Gallery: "+plate.name);
            CaptureStudy();Build();
        }
    }
}
