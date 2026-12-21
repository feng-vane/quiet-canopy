using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Atelier.Authoring
{
    public static partial class AtelierAuthoring
    {
        const string ChineseFontSource = Root+"UI/Fonts/NotoSansCJKsc-Regular.otf";
        const string ChineseFontPath = Root+"UI/Fonts/AtelierSC SDF.asset";

        static readonly string[] previousTitles={
            "Arc Lounge","Lens Table","Twin Grove Bench","Louver Screen","Halo Floor Lamp","Earthen Vessel",
            "Reed Fan","Canopy Leaf","Trailing Vine"
        };

        static void SetCatalogText(ItemDefinition item,int index)
        {
            item.title=titles[index];
            item.description=descriptions[index];
            item.materials=media[index];
            item.dimensions=item.IsPlant ? "适配直径 0.45 米的种植位" :
                $"宽 {item.footprint.x:0.00} × 深 {item.footprint.y:0.00} × 高 {item.height:0.00} 米";
        }

        static string ChineseSign(string text)
        {
            if(text.StartsWith("S P A T I A L"))return "空间设计研究　/　第 01 期";
            if(text.StartsWith("01     G A L L E R Y"))return "01　展区";
            if(text.StartsWith("02     A T E L I E R"))return "02　设计区";
            if(text.Length>=3 && (text[0]=='F'||text[0]=='P') && int.TryParse(text.Substring(1,2),out int number))
            {
                int index=(text[0]=='P'?6:0)+number-1;
                if(index>=0 && index<titles.Length)return text.Substring(0,3)+"　/　"+titles[index];
            }
            return text;
        }

        static TMP_FontAsset PrepareChineseFont()
        {
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChineseFontPath);
            if(!font)
            {
                var source=AssetDatabase.LoadAssetAtPath<Font>(ChineseFontSource);
                if(!source)throw new FileNotFoundException("缺少随项目附带的中文字体。",ChineseFontSource);
                font=TMP_FontAsset.CreateFontAsset(source,64,6,GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,true);
                if(!font)throw new InvalidOperationException("无法生成中文字体图集。");
                font.name="AtelierSC SDF";
                AssetDatabase.CreateAsset(font,ChineseFontPath);
                font.material.name="AtelierSC SDF Material";
                AssetDatabase.AddObjectToAsset(font.material,font);
            }
            // Prewarm every non-ASCII character in project UI copy, leaving the full
            // local font available for an unfamiliar character in a user directory.
            var chars=new SortedSet<char>(Enumerable.Range(32,95).Select(x=>(char)x));
            foreach(var path in Directory.GetFiles(Root+"Scripts","*.cs",SearchOption.AllDirectories))
                foreach(char c in File.ReadAllText(path))if(c>=160)chars.Add(c);
            string repertoire=new string(chars.ToArray());
            font.TryAddCharacters(repertoire,out string missing);
            if(!string.IsNullOrEmpty(missing))throw new InvalidOperationException("中文字体缺少字符："+missing);
            for(int i=0;i<font.atlasTextures.Length;i++)
            {
                var atlas=font.atlasTextures[i];
                if(!atlas)continue;
                atlas.name="AtelierSC Atlas "+i;
                if(!AssetDatabase.Contains(atlas))AssetDatabase.AddObjectToAsset(atlas,font);
                EditorUtility.SetDirty(atlas);
            }
            var data=new SerializedObject(font);
            data.FindProperty("m_ClearDynamicDataOnBuild").boolValue=false;data.ApplyModifiedPropertiesWithoutUndo();
            var settings=TMP_Settings.instance;
            var old=TMP_Settings.defaultFontAsset;
            if(old && old!=font && !TMP_Settings.fallbackFontAssets.Contains(old))TMP_Settings.fallbackFontAssets.Add(old);
            var settingsData=new SerializedObject(settings);
            settingsData.FindProperty("m_defaultFontAsset").objectReferenceValue=font;settingsData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(font);AssetDatabase.SaveAssets();
            Debug.Log($"ATELIER_ZH_FONT glyphs={font.characterTable.Count}, checked={chars.Count}, atlases={font.atlasTextureCount}");
            return font;
        }

        static void TranslateSigns(string path,TMP_FontAsset font)
        {
            var scene=EditorSceneManager.OpenScene(path);bool changed=false;
            foreach(var rootObject in scene.GetRootGameObjects())
            foreach(var label in rootObject.GetComponentsInChildren<TextMeshPro>(true))
            {
                if(!label.name.StartsWith("Inscription "))continue;
                string original=label.name.Substring("Inscription ".Length);
                string translated=ChineseSign(original);
                if(translated==original || (label.text==translated && label.font==font))continue;
                if(label.text!=original && label.text!=translated)continue;
                label.font=font;label.text=translated;EditorUtility.SetDirty(label);changed=true;
            }
            if(changed){EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}
        }

        [MenuItem("Atelier/构建中文 Windows 版")]
        public static void BuildChinese()
        {
            var font=PrepareChineseFont();
            for(int i=0;i<titles.Length;i++)
            {
                string id=(i<6?"F":"P")+(i<6?i+1:i-5).ToString("00");
                var item=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Root+"Data/"+id+".asset");
                if(!item)throw new InvalidDataException("找不到展品 "+id);
                if(!string.IsNullOrEmpty(item.title) && item.title!=previousTitles[i])continue;
                SetCatalogText(item,i);
                EditorUtility.SetDirty(item);
            }
            AssetDatabase.SaveAssets();
            if(File.Exists(Slice))TranslateSigns(Slice,font);
            TranslateSigns(Main,font);
            PlayerSettings.bundleVersion="1.1";
            AuditSavedScene();
            Build();
        }
    }
}
