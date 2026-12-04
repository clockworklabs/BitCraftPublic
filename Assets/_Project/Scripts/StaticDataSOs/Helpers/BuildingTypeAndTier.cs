using System;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    [Serializable, InlineProperty]
    public struct BuildingTypeAndTier
    {
        [HorizontalGroup, SerializeField, LabelWidth(65)]
        public BuildingType building;

        [HorizontalGroup(width: 100), SerializeField, LabelWidth(50)]
        public int tier;

        public int BuildingId => Valid ? building.id : 0;
        public BuildingType Building => building;
        public int Tier => tier;
        public bool Valid => building != null;

        public BuildingRequirement ToSats()
        {
            return new BuildingRequirement
            {
                BuildingType = BuildingId,
                Tier = tier
            };
        }

        public override string ToString()
        {
            return $"{(building != null ? building.DisplayName : "None")} {tier}";
        }
    }
}