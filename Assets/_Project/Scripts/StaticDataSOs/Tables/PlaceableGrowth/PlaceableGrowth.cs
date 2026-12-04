using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public partial class PlaceableGrowth : StaticDataScriptableObject<PlaceableGrowthDesc>
    {
        [StaticDataFilterable, Required]
        public Placeable placeable;

        [HorizontalGroup, Unit(Units.Second)]
        public float timeMin, timeMax;

        [ListDrawerSettings(ListElementLabelName = "@BitCraft.StaticData.PlaceableGrowth.Possibility.GetListLabel($property)")]
        public List<Possibility> outcomes;

        public bool showTimeLeft;

        public override string DisplayName => placeable != null ? placeable.DisplayName : "=== Null Placeable ===";

        protected override PlaceableGrowthDesc ToSats()
        {
            return new PlaceableGrowthDesc
            {
                Id = id,
                PlaceableId = placeable.id,
                Time = new List<float> { timeMin, timeMax },
                OutcomesV2 = outcomes?.Select(outcome => outcome.ToSats()).ToList() ?? new List<PlaceableGrowthOutcomeV2>(),
                ShowTimeLeft = showTimeLeft,
            };
        }

        public override Action<List<PlaceableGrowthDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportPlaceableGrowthDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_placeable_growth_desc";
        }

        public override object GetPrimaryKey(PlaceableGrowthDesc sat)
        {
            return sat.Id;
        }
    }
}