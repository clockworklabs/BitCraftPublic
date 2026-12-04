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
    public partial class Building : StaticDataScriptableObject<BuildingDesc>, InteriorToolAsset
    {
        [RenameAssetField, StaticDataFilterable]
        public string buildingName;

        [TextArea]
        public string description;

        public List<Function> functions;

        [FormerlySerializedAs("interactionLevel")]
        public BuildingInteractionLevel buildPermission;

        [FormerlySerializedAs("interactionLevel")]
        public BuildingInteractionLevel interactPermission;

        public string modelAssetName;

        public string iconAssetName;

        public bool hasAction;

        public bool enterable;

        public bool wilderness;

        public bool isRuins;

        public bool showInCompendium;

        public int maxHealth;

        public bool ignoreDamage;

        public int defenseLevel = 1;

        public int decay;

        public int maintenance;

        public int restedBuffDuration;

        public int lightRadius;

        [InlineButton(nameof(EditBuildingFootprint), SdfIconType.Pencil, "Edit Footprint")]
        public Footprint footprint;

        public bool notDeconstructible;

        public bool destroyOnUnclaim;

        [StaticDataFilterable]
        public int Tier => functions?.Select(f => f.tier).DefaultIfEmpty(-1).Max() ?? -1;

        [StaticDataFilterable]
        public List<BuildingType> BuildingType => functions?.Select(f => f.buildingType).ToList();

        [StaticDataFilterable]
        public List<BuildingCategory> BuildingCategories =>
            functions?.Select(f => f.buildingType.category).ToList();

        public override string DisplayName => buildingName;

        int InteriorToolAsset.Id => this.id;
        string InteriorToolAsset.iconAssetName => this.iconAssetName;

        string InteriorToolAsset.prefabAssetName => this.modelAssetName;

        private void EditBuildingFootprint()
        {
#if UNITY_EDITOR
            Debug.Log($"EditBuildingFootprint for {this.DisplayName} : {this.id}");

            FootprintOptionDropdown.SetEditorRecentHistory(EntityTypeDropdownValues.Building, this.id);

            if (UnityEngine.Application.isPlaying)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(
                    "Assets/_Project/Tools/HexGridUtil/Scenes/FootprintCalculator.unity");
            }
            else
            {
                StaticDataHelper.RequestRunScene("Assets/_Project/Tools/HexGridUtil/Scenes/FootprintCalculator.unity");
            }
#endif
        }

        protected override BuildingDesc ToSats()
        {
            if (!BuildingWallFunctionValidator.Validate(this, out string err))
            {
                Debug.LogError($"[{id} - {buildingName}] {err}");
            }

            foreach (var f in functions)
            {
                if ((f.refiningSlots > 0 || f.refiningCargoSlots > 0) && f.concurrentCraftsPerPlayer == 0)
                {
                    Log.Error($"{this.name}: has 0 concurrent crafts per player but has some refining slots in use.");
                }
            }

            return new BuildingDesc
            {
                Id = id,
                Functions = functions.Select(f => f.ToSats()).ToList(),
                Name = buildingName,
                Description = description,
                RestedBuffDuration = restedBuffDuration,
                LightRadius = lightRadius,
                ModelAssetName = modelAssetName,
                IconAssetName = iconAssetName,
                Unenterable = !enterable,
                Wilderness = wilderness,
                Footprint = footprint.ToSats(),
                MaxHealth = maxHealth,
                IgnoreDamage = ignoreDamage,
                DefenseLevel = defenseLevel,
                Decay = decay,
                Maintenance = maintenance,
                BuildPermission = buildPermission,
                InteractPermission = interactPermission,
                HasAction = hasAction,
                ShowInCompendium = showInCompendium,
                IsRuins = isRuins,
                NotDeconstructible = notDeconstructible,
                DestroyOnUnclaim = destroyOnUnclaim,
            };
        }

        public override Action<List<BuildingDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportBuildingDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_building_desc";
        }

        public override object GetPrimaryKey(BuildingDesc sat)
        {
            return sat.Id;
        }

    }
}