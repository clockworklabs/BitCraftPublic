using System.Collections;
using UnityEngine;

namespace BitCraft.Audio
{
    public class MapAudioMap : ScriptableObject
    {
        public AudioReference MapOpen;
        public AudioReference MapClose;

        public AudioReference SetWaypoint;
        public AudioReference RemoveWaypoint;

        public AudioReference PlayerMove;

        public AudioReference TeleportRequest;
        public AudioReference TeleportConfirm;
    }
}