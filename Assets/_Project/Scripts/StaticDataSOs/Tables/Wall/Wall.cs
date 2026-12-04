using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine.AddressableAssets;

namespace BitCraft.StaticData
{
    public class Wall : StaticDataScriptableObject<WallDesc>
    {
        [StaticDataFilterable, Required]
        public Building building;
        [Required]
        public AssetReference largePostAsset;
        [Required]
        public AssetReference smallPostAsset;
        [Required]
        public List<AssetReference> wallAssets;

        public override string DisplayName => building != null ? building.DisplayName : "=== Null Building ===";

        protected override WallDesc ToSats()
        {
            return new WallDesc
            {
                BuildingId = building != null ? building.id : 0,
                LargePostAssetName = largePostAsset != null ? largePostAsset.RuntimeKey.ToString() : string.Empty,
                SmallPostAssetName = smallPostAsset != null ? smallPostAsset.RuntimeKey.ToString() : string.Empty,
                WallAssetNames = wallAssets?.Select(a => a?.RuntimeKey.ToString()).ToList() ?? new List<string>()
            };
        }

        public override Action<List<WallDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportWallDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_wall_desc";
        }

        public override object GetPrimaryKey(WallDesc sat)
        {
            return sat.BuildingId;
        }

    }
}



