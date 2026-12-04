using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class BuildingClaim : StaticDataScriptableObject<BuildingClaimDesc>
    {
        [StaticDataFilterable, Required]
        public Building building;

        public ClaimType type;

        [StaticDataFilterable]
        public int radius;

        [StaticDataFilterable]
        public int tier;

        public override string DisplayName => building != null ? building.DisplayName : "=== Null Building ===";
        protected override bool ShowIdInInspector => false;

        protected override BuildingClaimDesc ToSats()
        {
            return new BuildingClaimDesc
            {
                BuildingId = building.id,
                ClaimType = type,
                Radius = radius,
                Tier = tier
            };
        }

        public override Action<List<BuildingClaimDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportBuildingClaimDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_building_claim_desc";
        }

         public override object GetPrimaryKey(BuildingClaimDesc sat)
        {
            return sat.BuildingId;
        }

    }
}



