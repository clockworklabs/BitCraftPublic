using UnityEngine;

namespace BitCraft
{
    [CreateAssetMenu(fileName = "DiscordConfig", menuName = "Discord Config", order = 100)]
    public class DiscordConfig : ScriptableObject
    {
        public ulong applicationId;
    }
}