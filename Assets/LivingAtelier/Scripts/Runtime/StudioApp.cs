using UnityEngine;
namespace Atelier
{
    public sealed partial class StudioApp : MonoBehaviour
    {
        public ItemDefinition[] items;
        public StudioEnvironment environment;
        public Camera mainCamera;
        public CharacterController walker;
        public AudioClip tap, water; public Material previewSurface;
    }
}
