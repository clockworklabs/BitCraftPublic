using System.Collections;
using UnityEngine;

namespace BitCraft.Audio
{
    public class EquipActionAudioMap : ScriptableObject
    {
        public AudioReference EquipSound;
        public AudioReference UnequipSound;
        public AudioReference AddToToolbeltSound;
        public AudioReference RemoveFromToolbeltSound;
    }
}