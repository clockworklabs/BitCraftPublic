using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace BitCraft.StaticData
{
    public class Equipment : StaticDataScriptableObject<EquipmentDesc>
    {
        [StaticDataFilterable, Required]
        public Item item;

        [StaticDataFilterable]
        public List<BitCraft.Spacetime.EquipmentSlotType> slots;

        [StaticDataFilterable]
        public BitCraft.Spacetime.EquipmentVisualType visualType;

        [StaticDataFilterable]
        public SkillAndLevel levelRequirement;

        public List<AssetReferenceT<EquipmentMeshAndMaterials>> visibleMeshes;

        public List<Buff.BuffStat> stats;

        [StaticDataFilterable]
        public List<Achievement> requiredAchievements;

        [StaticDataFilterable]
        public List<SecondaryKnowledge> requiredKnowledges;

        [StaticDataFilterable]
        public Buff buff;

        [MinValue(0f), MaxValue(1f)]
        public float chancePerHit;

        [StaticDataFilterable]
        public BitCraft.Spacetime.SkillType skill = BitCraft.Spacetime.SkillType.Any;

        [StaticDataFilterable]
        public int Tier => item != null ? item.tier : -1;

        [StaticDataFilterable]
        public Rarity Rarity => item != null ? item.rarity : Rarity.Default;

        [StaticDataFilterable]
        public bool showInProgression;

        protected override bool ShowIdInInspector => false;
        public override string DisplayName => item != null ? item.DisplayName : "=== Null Item ===";

        protected override EquipmentDesc ToSats()
        {
            if (stats != null && stats.Any(b => b.statType == CharacterStatType.SprintMultiplier || b.statType == CharacterStatType.SprintStaminaDrain))
            {
                UnityEngine.Debug.LogError($"Equipment {item?.DisplayName} ({id}) has SprintMultiplier or SprintStaminaDrain stat");
            }

            // Data validations
            UnityEngine.Assertions.Assert.IsNotNull(item, this.name);
            visibleMeshes?.ForEach(x => UnityEngine.Assertions.Assert.IsNotNull(x.RuntimeKey));

            return new EquipmentDesc
            {
                ItemId = item.id,
                Slots = slots ?? new List<EquipmentSlotType>(),
                VisualType = visualType,
                LevelRequirement = levelRequirement.ToSats(),
                ClothingVisual =
                    visualType == EquipmentVisualType.Clothing
                        ? new ClothingVisual
                        {
                            MesheNames = visibleMeshes?.Select(a => a.RuntimeKey.ToString()).ToList() ??
                                         new List<string>()
                        }
                        : null,
                HandEquipmentVisual =
                    visualType is EquipmentVisualType.MainHand
                        or EquipmentVisualType.OffHand && visibleMeshes != null
                        ? new HandEquipmentVisual
                        {
                            MainHand = visualType == EquipmentVisualType.MainHand,
                            PrefabNames = visibleMeshes.Select(a => a.RuntimeKey.ToString()).ToList()
                        }
                        : null,
                Stats = stats?.Select(s => s.ToSats()).ToList() ?? new List<CsvStatEntry>(),
                RequiredAchievements = requiredAchievements?.Select(x => x.id).ToList() ?? new List<int>(),
                RequiredKnowledges = requiredKnowledges?.Select(x => x.id).ToList() ?? new List<int>(),
                ShowInProgression = showInProgression,
                EquipmentBuffId = buff?.id ?? 0,
                EquipmentBuffChancePerHit = chancePerHit,
                EquipmentBuffSkillId = (int)skill,
            };
        }

        public override Action<List<EquipmentDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportEquipmentDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_equipment_desc";
        }

        public override object GetPrimaryKey(EquipmentDesc sat)
        {
            return sat.ItemId;
        }

    }
}