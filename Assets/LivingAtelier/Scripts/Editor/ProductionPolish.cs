using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Atelier.Authoring
{
    public static partial class AtelierAuthoring
    {
        // One scoped migration from the first production study. The marker and
        // backup make this safe to re-run after a designer has adjusted the scene.
        [MenuItem("Atelier/Apply reviewed composition")]
        public static void Polish()
        {
            var scene=EditorSceneManager.OpenScene(Main);Surfaces();
            if(!GameObject.Find("Studio composition • revision 2"))
            {
                string backup=".local/scene-backups/Main_pre_review.unity";Directory.CreateDirectory(Path.GetDirectoryName(backup));
                if(!File.Exists(backup))File.Copy(Main,backup);
                building=GameObject.Find("Pavilion • architecture and finishes").transform;
                var items=building.GetComponentsInChildren<Transform>(true);
                var grout=Surface("Grout","A99F8F");
                foreach(var t in items)
                {
                    if(t.name.StartsWith("CourtOlive") && t.position.z>7)t.position+=Vector3.forward*4;
                    if(t.name=="Stone joint")t.GetComponent<Renderer>().sharedMaterial=grout;
                }
                var sample=building.GetComponentsInChildren<Exhibit>().Single(x=>x.itemId=="F01");
                sample.transform.rotation=Quaternion.Euler(0,154,0);
                var gallery=items.First(t=>t.name=="Inscription 01     G A L L E R Y");
                gallery.position=new Vector3(-4.47f,2.53f,6.79f);gallery.GetComponent<TMPro.TextMeshPro>().fontSize=1.88f;
                var labels=items.Where(t=>t.name.StartsWith("Inscription F0")||t.name.StartsWith("Inscription P0")).ToArray();
                foreach(var t in labels)
                {
                    var pos=t.position;var tmp=t.GetComponent<TMPro.TextMeshPro>();
                    pos.y=t.name.StartsWith("Inscription P")?.58f:.075f;pos.z-=.012f;t.position=pos;
                    float w=t.name.StartsWith("Inscription P")?.69f:.88f;
                    Box("Engraved specimen plate",pos+Vector3.forward*.010f,new Vector3(w,.112f,.013f),"Metal",false);
                    tmp.fontSize=.53f;tmp.color=new Color(.92f,.91f,.80f);
                }
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Box("Textile edging",5.65f+sign*2.37f,.026f,2.30f,.020f,.003f,3.96f,"Linen",false);
                    for(int i=0;i<3;i++)
                        Box("Woven edge stripe",5.65f,.026f,2.30f+sign*(1.85f-i*.041f),4.74f,.003f,.012f,"Linen",false);
                }
                new GameObject("Studio composition • revision 2");
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            RefineShadows();AssetDatabase.SaveAssets();CaptureStudy();
        }
        public static void PolishAndBuild(){Polish();Build();}
    }
}
