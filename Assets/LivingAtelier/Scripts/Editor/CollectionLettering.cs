using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Atelier.Authoring
{
    public static partial class ArchitectureRefinement
    {
        static readonly Color PrintInk=new Color32(2,4,3,255);
        static readonly Color TitleInk=new Color32(4,5,4,255);

        static float InwardYaw(Vector3 position, Vector2 centre)
        {
            // The printed side of a TMP label is its local negative Z face.
            return Mathf.Atan2(position.x-centre.x,position.z-centre.y)*Mathf.Rad2Deg;
        }

        static string WallCardId(string name)
        {
            if(name=="墙架展签")return "A01";
            if(name.StartsWith("墙饰展签 ")||name.StartsWith("电视展签 "))return name.Substring(name.Length-3);
            return null;
        }

        static void ExhibitCard(Transform root,ItemDefinition item,Vector3 centre,Quaternion pose,TMP_FontAsset font,
            MeshDraft enamel,MeshDraft frame,float width=.89f,float h=.19f)
        {
            Vector3 right=pose*Vector3.right,up=pose*Vector3.up,normal=pose*Vector3.back;
            void Face(MeshDraft mesh,float w,float height,float distance)
            {
                Vector3 o=centre+normal*distance,x=right*(w*.5f),y=up*(height*.5f);
                mesh.Quad(o-x-y,o-x+y,o+x+y,o+x-y);
            }
            Vector3 rightEdge=right*width*.5f,top=up*h*.5f,returnEdge=-normal*.013f;
            Vector3[] rim={centre-rightEdge-top,centre-rightEdge+top,centre+rightEdge+top,centre+rightEdge-top};
            frame.Quad(rim[3]+returnEdge,rim[2]+returnEdge,rim[1]+returnEdge,rim[0]+returnEdge);
            for(int i=0;i<4;i++){int j=(i+1)%4;frame.Quad(rim[j],rim[i],rim[i]+returnEdge,rim[j]+returnEdge);}
            Face(frame,width,h,0);Face(enamel,width-.012f,h-.012f,.002f);
            var mount=new GameObject("Label "+item.id).transform;mount.SetParent(root,false);
            mount.SetPositionAndRotation(centre+normal*.005f,pose);
            var txt=new GameObject("印字",typeof(RectTransform)).AddComponent<TextMeshPro>();txt.transform.SetParent(mount,false);
            txt.font=font;txt.color=PrintInk;txt.fontStyle=FontStyles.Bold;txt.fontSize=.69f;
            txt.enableAutoSizing=true;txt.fontSizeMax=.69f;txt.fontSizeMin=.34f;
            txt.alignment=TextAlignmentOptions.MidlineLeft;txt.enableWordWrapping=false;
            txt.text="<size=70%>"+item.id+"</size>　"+item.title;
            txt.rectTransform.sizeDelta=new Vector2(width-.075f,h-.012f);txt.rectTransform.anchoredPosition3D=Vector3.zero;
            txt.ForceMeshUpdate(true,true);
        }

        static TMP_FontAsset DisplayFont(string name,string repertoire)
        {
            const string dir="Assets/LivingAtelier/UI/Fonts/";
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(dir+name+" SDF.asset");
            if(!font)
            {
                font=TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>(dir+name+".ttf"),96,8,GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic,true);
                AssetDatabase.CreateAsset(font,dir+name+" SDF.asset");
                AssetDatabase.AddObjectToAsset(font.material,font);
            }
            var needed=new string(repertoire.Distinct().Where(c=>!font.HasCharacter(c)).ToArray());
            if(needed.Length>0&&!font.TryAddCharacters(needed,out string missing))
                throw new InvalidOperationException("题字缺字 "+name+" "+missing);
            var settings=new SerializedObject(font);settings.FindProperty("m_ClearDynamicDataOnBuild").boolValue=false;
            settings.ApplyModifiedPropertiesWithoutUndo();
            foreach(var tex in font.atlasTextures)if(tex&&!AssetDatabase.Contains(tex))AssetDatabase.AddObjectToAsset(tex,font);
            EditorUtility.SetDirty(font);return font;
        }

        static bool WallHeading(Renderer r)
        {
            var t=r.GetComponent<TextMeshPro>();if(!t||!t.transform.parent||!t.gameObject.activeInHierarchy)return false;
            var n=t.transform.parent.name;
            return n.StartsWith("苗圃分区标题")||n.StartsWith("收藏类别")||n=="工坊馆名"||
                n.StartsWith("Sign carrier • Inscription ")&&(t.text.Contains("空间设计研究")||t.text.Contains("L I V I N G")||t.text.Contains("窗边书房")||t.text.Contains("家庭公共区"));
        }
        static void WallHeadings(Transform root,Renderer[] originals)
        {
            var headings=originals.Where(WallHeading).Select(r=>r.GetComponent<TextMeshPro>()).ToArray();
            string Title(TextMeshPro old){
                if(old.text.Contains("L I V I N G"))return "静冠展厅";
                if(old.text.Contains("空间设计研究"))return "空间设计研究";
                return System.Text.RegularExpressions.Regex.Replace(old.text,@"^\s*\d+\s*","").Trim();
            }
            var han=DisplayFont("Gallery Serif SC"," _…"+string.Concat(headings.Select(Title)));
            var display=DisplayFont("Gallery Cormorant",new string(Enumerable.Range(32,95).Select(v=>(char)v).ToArray())+"…");
            display.fallbackFontAssetTable=new System.Collections.Generic.List<TMP_FontAsset>{han};
            EditorUtility.SetDirty(display);
            foreach(var old in headings)
            {
                var mount=new GameObject("展区题字 "+Title(old)).transform;mount.SetParent(root,false);
                mount.SetPositionAndRotation(old.transform.position,old.transform.rotation);
                var txt=new GameObject("题字",typeof(RectTransform)).AddComponent<TextMeshPro>();txt.transform.SetParent(mount,false);
                txt.font=display;txt.color=TitleInk;txt.characterSpacing=3;txt.text=Title(old);txt.alignment=old.alignment;
                txt.rectTransform.sizeDelta=old.rectTransform.rect.size;txt.rectTransform.anchoredPosition3D=Vector3.zero;
                txt.transform.localScale=old.transform.lossyScale;txt.enableWordWrapping=false;txt.fontSize=old.fontSize*1.24f;
                txt.ForceMeshUpdate(true,true);
            }
        }
    }
}
