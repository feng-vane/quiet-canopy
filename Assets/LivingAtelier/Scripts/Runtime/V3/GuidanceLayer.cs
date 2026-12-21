using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Atelier.V2
{
    // Owns local material copies for legible world-space instructions above holograms.
    // Queue ordering changes; depth/stencil tests and font atlas bindings do not.
    [ExecuteAlways]
    public sealed class GuidanceLayer : MonoBehaviour, System.IDisposable
    {
        public const int BackgroundQueue=3100,TextQueue=3101;
        readonly Dictionary<(Material source,int queue),Material> materials=new Dictionary<(Material,int),Material>();

        public static GuidanceLayer For(GameObject owner)
        {
            var layer=owner.GetComponent<GuidanceLayer>();
            return layer?layer:owner.AddComponent<GuidanceLayer>();
        }

        Material Copy(Material source,int queue)
        {
            if(!source)return null;
            if(source.renderQueue==queue&&materials.ContainsValue(source))return source;
            var key=(source,queue);
            if(materials.TryGetValue(key,out var material)&&material)return material;
            material=new Material(source){name=source.name+" · guidance "+queue,hideFlags=HideFlags.HideAndDontSave,renderQueue=queue};
            materials[key]=material;return material;
        }

        public void Background(Graphic graphic)
        {
            if(graphic)graphic.material=Copy(graphic.material,BackgroundQueue);
        }

        public void Text(TMP_Text text)
        {
            if(text)text.fontSharedMaterial=Copy(text.fontSharedMaterial,TextQueue);
        }

        // A UI that may never be activated should place this owner on its active controller,
        // or explicitly Dispose it. Unity does not send OnDestroy to never-active objects.
        // ExecuteAlways also makes material ownership deterministic in EditMode fixtures.
        public void Dispose()
        {
            foreach(var material in materials.Values)
                if(material){if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);}
            materials.Clear();
        }
        void OnDestroy(){Dispose();}
    }
}
