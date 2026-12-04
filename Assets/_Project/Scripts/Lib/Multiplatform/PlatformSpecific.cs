using UnityEngine;

namespace BitCraft.Multiplatform
{
    public class PlatformSpecific : MonoBehaviour
    {
        [PlatformTarget]
        [SerializeField]
        private int targets;
        public int Targets => targets;
    }
}