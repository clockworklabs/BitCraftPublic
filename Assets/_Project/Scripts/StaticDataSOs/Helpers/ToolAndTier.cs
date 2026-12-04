using System;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    [Serializable, InlineProperty]
    public struct ToolAndTier
    {
        [HorizontalGroup, SerializeField, LabelWidth(50)]
        public ToolType tool;

        [HorizontalGroup(width: 100), SerializeField, LabelWidth(50)]
        public int tier;

        public int ToolId => Valid ? tool.id : 0;
        public ToolType Tool => tool;
        public int Tier => tier;
        public bool Valid => tool != null;

        public ToolRequirement ToSats()
        {
            return new ToolRequirement
            {
                ToolType = ToolId,
                Level = tier,
                Power = 1
            };
        }

        public override string ToString()
        {
            return $"{(tool != null ? tool.DisplayName : "None")} {tier}";
        }
    }
}