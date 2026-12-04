using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class PlaceableGroup : StaticDataScriptableObject<PlaceableGroupDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string name;

        public ushort placementLimit;

        [ListDrawerSettings(ListElementLabelName = "DisplayName")]
        public List<Placeable> placeables;

        public override string DisplayName => name;

        protected override PlaceableGroupDesc ToSats()
        {
            return new PlaceableGroupDesc
            {
                Id = id,
                Name = name,
                PlacementLimit = placementLimit,
                PlaceableIds = placeables?.Select(placeable => placeable.id).ToList() ?? new List<int>(),
            };
        }

        public override Action<List<PlaceableGroupDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportPlaceableGroupDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_placeable_group_desc";
        }

        public override object GetPrimaryKey(PlaceableGroupDesc sat)
        {
            return sat.Id;
        }
    }
}