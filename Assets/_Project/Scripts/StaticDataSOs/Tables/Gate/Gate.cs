using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine.AddressableAssets;

namespace BitCraft.StaticData
{
    public class Gate : StaticDataScriptableObject<GateDesc>
    {
        [StaticDataFilterable, Required]
        public Building building;
        [Required]
        public AssetReference smallPostAsset;

        public override string DisplayName => building != null ? building.DisplayName : "=== Null Building ===";

        protected override GateDesc ToSats()
        {
            return new GateDesc
            {
                BuildingId = building != null ? building.id : 0,
                SmallPostAssetName = smallPostAsset != null ? smallPostAsset.RuntimeKey.ToString() : string.Empty,
            };
        }

        public override Action<List<GateDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportGateDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_gate_desc";
        }

        public override object GetPrimaryKey(GateDesc sat)
        {
            return sat.BuildingId;
        }

    }
}



