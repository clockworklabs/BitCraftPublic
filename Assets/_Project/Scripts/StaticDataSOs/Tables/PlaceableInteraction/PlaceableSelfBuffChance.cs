using System;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    [Serializable]
    public struct PlaceableSelfBuffChance
    {
        [Required]
        public Buff buff;

        [MinValue(0f), MaxValue(1f)]
        public float chance;

        [MinValue(0)]
        public int duration;

        public BitCraft.Spacetime.PlaceableSelfBuffChance ToSats()
        {
            return new BitCraft.Spacetime.PlaceableSelfBuffChance
            {
                BuffId = buff.id,
                Chance = chance,
                Duration = duration == 0 ? null : duration,
            };
        }
    }
}