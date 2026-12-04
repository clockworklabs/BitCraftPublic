using System.Collections;
using UnityEngine;

namespace BitCraft.Audio
{
    public class CraftAudioMap : ScriptableObject
    {
        public AudioReference PlaceBlueprintAccept;
        public AudioReference PlaceBlueprintReject;
        public AudioReference CraftComplete;
        public AudioReference BuildComplete;
    }
}