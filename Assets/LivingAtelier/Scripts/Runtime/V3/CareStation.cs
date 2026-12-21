using UnityEngine;
namespace Atelier.V2
{
    public enum Instrument { Can, Hourglass, Dock }
    public sealed class CareStation : MonoBehaviour
    {
        // Save IDs are stable. The worktable is -1 and the former nursery dock was 0.
        public const int FurnitureDockId=1;
        public Instrument kind;
        public int index=-1;
    }
}
