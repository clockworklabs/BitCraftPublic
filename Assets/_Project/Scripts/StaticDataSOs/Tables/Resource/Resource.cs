using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using HexGridUtil;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.StaticData
{
    public partial class Resource : StaticDataScriptableObject<ResourceDesc>, InteriorToolAsset
    {
        [StaticDataFilterable, RenameAssetField]
        public string resourceName;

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

        public bool flattenable;

        public int maxHealth;

        public bool ignoreDamage;

        public int despawnTime;

        public int spawnPriority;

        public bool compendiumEntry;

        [StaticDataFilterable, BoxGroup("On Destroy"), LabelText("Item Yield")]
        public List<Stack> onDestroyYieldItems;

        [StaticDataFilterable, BoxGroup("On Destroy"), LabelText("Resource Yield")]
        public Resource onDestroyYieldResource;

        [BoxGroup("On Destroy"), ShowIf("@this.onDestroyYieldResource != null"), LabelText("Resource Yield Chance"), PropertyRange(0f, 1f)]
        public float onDestroyYieldResourceChance = 1f;

        [BoxGroup("On Destroy"), ShowIf("@this.onDestroyYieldResource != null"), LabelText("Resource Yield Radius"), MinMaxSlider(0, 100)]
        public Vector2Int onDestroyYieldResourceRadius;

        [BoxGroup("On Destroy"), LabelText("Building Outcomes"),
         ListDrawerSettings(ListElementLabelName = "@BitCraft.StaticData.Resource.DestroyBuildingOutcome.GetListLabel($property)")]
        public List<DestroyBuildingOutcome> onDestroyBuildingOutcomes;

        [InlineButton(nameof(EditResourceFootprint), SdfIconType.Pencil, "Edit Footprint")]
        public Footprint footprint;

        public List<EnemyAI> enemyParamsIds;
        public float scheduledRespawnTime;
        public bool notRespawning;

        public bool showTimeLeft;
        public int lightRadius;

        [BoxGroup("Spawning"), LabelText("Spawns On Land")]
        public bool spawnsOnLand = true;

        [BoxGroup("Spawning"), MinMaxSlider(0, 1000), LabelText("Land Elevation Range")]
        public Vector2Int landElevationRange = new(0, 1000);

        [BoxGroup("Spawning"), LabelText("Spawns In Water")]
        public bool spawnsInWater;

        [BoxGroup("Spawning"), MinMaxSlider(0, 1000), LabelText("Water Depth Range")]
        public Vector2Int waterDepthRange = new(0, 1000);

        [BoxGroup("Spawning"), LabelText("Max Elevation Delta")]
        public int maxElevationDelta;

        public override string DisplayName => resourceName;

        int InteriorToolAsset.Id => this.id;
        string InteriorToolAsset.iconAssetName => this.iconAssetName;

        string InteriorToolAsset.prefabAssetName => this.modelAssetName;

        protected override ResourceDesc ToSats()
        {
            return new ResourceDesc
            {
                Id = id,
                Name = resourceName,
                Description = description,
                Flattenable = flattenable,
                MaxHealth = maxHealth,
                IgnoreDamage = ignoreDamage,
                DespawnTime = despawnTime,
                ModelAssetName = modelAssetName,
                IconAssetName = iconAssetName,
                OnDestroyYield = onDestroyYieldItems?.SelectMany(stack =>
                {
                    if (stack.type == ItemType.Item)
                    {
                        return new[] { stack };
                    }

                    // Server previously had many stacks of 1 of the same cargo. Keeping it like this for now until we have time to test.
                    return Enumerable.Range(0, stack.quantity).Select(n => new Stack
                    {
                        quantity = 1,
                        type = ItemType.Cargo,
                        item = null,
                        cargo = stack.cargo
                    });
                }).Select(s => s.ToSats()).ToList(),
                OnDestroyYieldResourceId = onDestroyYieldResource != null ? onDestroyYieldResource.id : 0,
                OnDestroyYieldResourceChance = onDestroyYieldResourceChance,
                OnDestroyYieldResourceMinRadius = onDestroyYieldResourceRadius.x,
                OnDestroyYieldResourceMaxRadius = onDestroyYieldResourceRadius.y,
                OnDestroyBuildingOutcomes = onDestroyBuildingOutcomes != null && onDestroyBuildingOutcomes.Count > 0
                    ? onDestroyBuildingOutcomes.Select(outcome => outcome.ToSats()).ToList()
                    : null,
                SpawnPriority = spawnPriority,
                Footprint = footprint.ToSats(),
                Tier = tier,
                Tag = tag,
                Rarity = rarity,
                CompendiumEntry = compendiumEntry,
                EnemyParamsId = enemyParamsIds.Select(e => e.id).ToList(),
                ScheduledRespawnTime = scheduledRespawnTime,
                NotRespawning = notRespawning,
                ShowTimeLeft = showTimeLeft,
                LightRadius = lightRadius,
                SpawnsOnLand = spawnsOnLand,
                LandElevationMin = landElevationRange.x,
                LandElevationMax = landElevationRange.y,
                SpawnsInWater = spawnsInWater,
                WaterDepthMin = waterDepthRange.x,
                WaterDepthMax = waterDepthRange.y,
                MaxElevationDelta = maxElevationDelta,
            };
        }

        public override Action<List<ResourceDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportResourceDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_resource_desc";
        }

        public override object GetPrimaryKey(ResourceDesc sat)
        {
            return sat.Id;
        }

        private void EditResourceFootprint()
        {
#if UNITY_EDITOR
            Debug.Log($"EditResourceFootprint for {this.DisplayName} : {this.id}");

            FootprintOptionDropdown.SetEditorRecentHistory(EntityTypeDropdownValues.Resource, this.id);

            if (UnityEngine.Application.isPlaying)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("Assets/_Project/Tools/HexGridUtil/Scenes/FootprintCalculator.unity");
            }
            else
            {
                StaticDataHelper.RequestRunScene("Assets/_Project/Tools/HexGridUtil/Scenes/FootprintCalculator.unity");
            }
#endif
        }

    }
}