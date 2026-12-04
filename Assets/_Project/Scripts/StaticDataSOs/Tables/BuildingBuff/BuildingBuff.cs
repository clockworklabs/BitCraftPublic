using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class BuildingBuff : StaticDataScriptableObject<BuildingBuffDesc>
    {
        [StaticDataFilterable, Required]
        public Building building;

        public int empireCurrencyCost;

        public List<Buff.BuffEffect> buffEffects;

        public override string DisplayName => $"{(building != null ? building.DisplayName : "=== Null Item ===")} - {(buffEffects.Count == 0 ? "No Buffs" : buffEffects[0].buff.name)}";
        protected override bool ShowIdInInspector => false;

        protected override BuildingBuffDesc ToSats()
        {
            return new BuildingBuffDesc
            {
                Id = id,
                BuildingId = building.id,
                EmpireCurrencyCost = empireCurrencyCost,
                Buffs = buffEffects?.Select(b => new BuffEffect { BuffId = b.buff.id, Duration = b.usePointGroup ? (int)b.durationPointGroup.Points : (b.duration == 0 ? null : b.duration) }).ToList() ?? new List<BuffEffect>(),
            };
        }

        public override Action<List<BuildingBuffDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportBuildingBuffDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_building_buff_desc";
        }

        public override object GetPrimaryKey(BuildingBuffDesc sat)
        {
            return sat.Id;
        }

    }
}