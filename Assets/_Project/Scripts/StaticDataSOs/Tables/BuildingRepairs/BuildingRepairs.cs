using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class BuildingRepairs : StaticDataScriptableObject<BuildingRepairsDesc>
    {
        [StaticDataFilterable, Required]
        public Cargo cargo;

        public int repairValue;

        public override string DisplayName => cargo != null ? cargo.DisplayName : "=== Null Cargo ===";
        protected override bool ShowIdInInspector => false;

        protected override BuildingRepairsDesc ToSats()
        {
            return new BuildingRepairsDesc
            {
                CargoId = cargo.id,
                RepairValue = repairValue
            };
        }

        public override Action<List<BuildingRepairsDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportBuildingRepairsDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_building_repairs_desc";
        }

        public override object GetPrimaryKey(BuildingRepairsDesc sat)
        {
            return sat.CargoId;
        }

    }
}



