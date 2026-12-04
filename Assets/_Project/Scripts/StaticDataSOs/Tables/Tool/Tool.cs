using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine.Serialization;

namespace BitCraft.StaticData
{
    public class Tool : StaticDataScriptableObject<ToolDesc>
    {
        [StaticDataFilterable, Required]
        public Item item;

        [StaticDataFilterable, Required]
        public ToolType toolType;

        [StaticDataFilterable]
        public int tier;

        [StaticDataFilterable]
        public int power;

        public override string DisplayName => item != null ? item.DisplayName : "=== Null Item ===";

        protected override ToolDesc ToSats()
        {
            return new ToolDesc
            {
                Id = id, // Id doesn't matter, as long as it's unique.
                ItemId = item.id,
                ToolType = toolType.id,
                Level = tier,
                Power = power,
            };
        }

        public override Action<List<ToolDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportToolDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_tool_desc";
        }

        public override object GetPrimaryKey(ToolDesc sat)
        {
            return sat.Id;
        }

    }
}



