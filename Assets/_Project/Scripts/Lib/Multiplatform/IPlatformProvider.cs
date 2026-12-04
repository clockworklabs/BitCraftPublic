using UnityEngine;

namespace BitCraft.Multiplatform
{
    public interface IPlatformProvider<out T> where T : MonoBehaviour
    {
        T[] Targets { get; }
    }
}