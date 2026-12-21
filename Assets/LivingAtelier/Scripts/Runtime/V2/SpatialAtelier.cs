using TMPro;
using UnityEngine;

namespace Atelier.V2
{
    public sealed partial class SpatialAtelier : MonoBehaviour
    {
        public SpatialPlan plan;
        public ItemDefinition[] catalogItems;
        public StudioEnvironment environment;
        public Camera eye;
        public CharacterController visitor;
        public TMP_FontAsset typeface;
        public Material validGlass,invalidGlass,targetGlass,activeGlass,panelGlass;
        public AudioClip joinery,waterSound;
        public GameObject[] doors;
        public NurseryGallery nursery;
    }
}
