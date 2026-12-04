using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.StaticData
{
    public class BuildingType : StaticDataScriptableObject<BuildingTypeDesc>
    {
        [RenameAssetField, StaticDataFilterable]
        public string typeName;

        [StaticDataFilterable]
        public BuildingCategory category;

        public List<string> actions;

        public override string DisplayName => typeName;

        protected override BuildingTypeDesc ToSats()
        {
            return new BuildingTypeDesc
            {
                Id = id,
                Name = typeName,
                Category = category,
                Actions = actions ?? new List<string>()
            };
        }

        public override Action<List<BuildingTypeDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportBuildingTypeDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_building_type_desc";
        }

        public override object GetPrimaryKey(BuildingTypeDesc sat)
        {
            return sat.Id;
        }

    }
}



