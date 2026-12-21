using UnityEngine;
namespace Atelier
{
    // Marker on an exhibit or a committed instance. Architecture has no marker.
    public sealed class Exhibit : MonoBehaviour
    {
        public string itemId, instanceId;
        public bool isSample;
    }
}
