using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.StaticData
{
    public class Placeable : StaticDataScriptableObject<PlaceableDesc>
    {
        [StaticDataFilterable]
        public string name;

        [StaticDataFilterable]
        public string tag;

        [StaticDataFilterable]
        public int tier;

        [TextArea]
        public string description;

        [StaticDataFilterable]
        public Rarity rarity;

        public string modelAssetName;

        public string iconAssetName;

        public int maxHealth;

        [StaticDataFilterable]
        public bool visibleToOthers;

        [BoxGroup("Spawning"), LabelText("Spawns On Land")]
        public bool spawnsOnLand = true;

        [BoxGroup("Spawning"), MinMaxSlider(0, 1000), LabelText("Land Elevation Range")]
        public Vector2Int landElevationRange = new(0, 1000);

        [BoxGroup("Spawning"), LabelText("Spawns In Water")]
        public bool spawnsInWater;

        [BoxGroup("Spawning"), MinMaxSlider(0, 1000), LabelText("Water Depth Range")]
        public Vector2Int waterDepthRange = new(0, 1000);

        public List<EnemyAI> enemyParamsIds;

        public override string DisplayName => name;

        protected override PlaceableDesc ToSats()
        {
            return new PlaceableDesc
            {
                Id = id,
                Name = name,
                Tag = tag,
                Tier = tier,
                Description = description,
                Rarity = rarity,
                ModelAssetName = modelAssetName,
                IconAssetName = iconAssetName,
                MaxHealth = maxHealth,
                VisibleToOthers = visibleToOthers,
                SpawnsOnLand = spawnsOnLand,
                LandElevationMin = landElevationRange.x,
                LandElevationMax = landElevationRange.y,
                SpawnsInWater = spawnsInWater,
                WaterDepthMin = waterDepthRange.x,
                WaterDepthMax = waterDepthRange.y,
                EnemyParamsId = enemyParamsIds?.Select(enemyParams => enemyParams.id).ToList(),
            };
        }

        public override Action<List<PlaceableDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportPlaceableDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_placeable_desc";
        }

        public override object GetPrimaryKey(PlaceableDesc sat)
        {
            return sat.Id;
        }
    }
}