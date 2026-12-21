using UnityEngine;

namespace Atelier
{
    public enum CatalogueWing { Furniture, Botanical, Hybrid }
    [CreateAssetMenu(menuName = "Living Atelier/Catalog item")]
    public sealed class ItemDefinition : ScriptableObject
    {
        public string id, title, description, materials, dimensions;
        public string placementRule, sourceRecord;
        public CatalogueWing wing;
        public GameObject prefab;
        public GameObject[] stages;
        public Texture2D thumbnail;
        public BotanyProfile botany;
        public V2.FusionForm fusion;
        public Vector2 footprint;
        public float height;
        public bool wallMounted;
        public bool floorCover;
        public Vector2 mountHeights;
        public Vector3[] sockets;
        public Vector2 preferredLight;
        public bool IsPlant => id.StartsWith("P");
        public bool HasCultivation => IsPlant || fusion!=V2.FusionForm.None;
    }
}
