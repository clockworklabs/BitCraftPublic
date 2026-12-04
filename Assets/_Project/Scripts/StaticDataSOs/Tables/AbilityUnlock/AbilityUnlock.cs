using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public partial class AbilityUnlock : StaticDataScriptableObject<AbilityUnlockDesc>
    {
        [Required, StaticDataFilterable]
        public AbilityTypeEnum ability;
        [ShowIf("ability", AbilityTypeEnum.Custom)]
        public AbilityCustom customAbility;
        [ShowIf("ability", AbilityTypeEnum.Eat)]
        [ShowIf("ability", AbilityTypeEnum.PlaceablePlace)]
        [ShowIf("ability", AbilityTypeEnum.AddToToolbelt)]
        [ShowIf("ability", AbilityTypeEnum.Equip)]
        public Item item;
        [ShowIf("ability", AbilityTypeEnum.CombatAction)]
        public CombatAction action;
        [ShowIf("ability", AbilityTypeEnum.Prospecting)]
        public Prospecting prospecting;
        [ShowIf("ability", AbilityTypeEnum.DeployableDeploy)]
        [ShowIf("ability", AbilityTypeEnum.DeployableToggle)]
        [ShowIf("ability", AbilityTypeEnum.Emote)]
        public Collectible collectible;
        [ShowIf("ability", AbilityTypeEnum.EquipPreset)]
        public int presetIndex;

        [StaticDataFilterable]
        public List<SkillAndLevel> levelsRequired;

        public ClaimTech requiredClaimTech;

        public List<SecondaryKnowledge> blockingKnowledges;

        public List<SecondaryKnowledge> requiredKnowledges;

        [StaticDataFilterable]
        public bool showInProgression;

        public override string DisplayName
        {
            get
            {
                var argument = ability switch
                {
                    AbilityTypeEnum.CombatAction => $"_{action?.actionName ?? "global"}",
                    AbilityTypeEnum.Custom => $"_{customAbility?.abilityName ?? "global"}",
                    AbilityTypeEnum.Eat => $"_{item?.itemName ?? "global"}",
                    AbilityTypeEnum.PlaceablePlace => $"_{item?.itemName ?? "global"}",
                    AbilityTypeEnum.Prospecting => $"_{prospecting?.DisplayName ?? "unknown"}",
                    AbilityTypeEnum.Emote => $"_{collectible?.DisplayName ?? "unknown"}",
                    AbilityTypeEnum.EquipPreset => $"_{presetIndex}",
                    _ => ""
                };
                return $"{ability}{argument}";
            }
        }

        protected override AbilityUnlockDesc ToSats()
        {
            AbilityType? abilityData = ability switch
            {
                AbilityTypeEnum.Unsupported => null,
                AbilityTypeEnum.AddToToolbelt => item == null ? null : new AbilityType.AddToToolbelt(item.id),
                AbilityTypeEnum.AutoAttack => new AbilityType.AutoAttack(new SpacetimeDB.Unit()),
                AbilityTypeEnum.CombatAction => action == null ? null : new AbilityType.CombatAction(action.id),
                AbilityTypeEnum.Custom => customAbility == null ? null : new AbilityType.Custom(customAbility.id),
                AbilityTypeEnum.DeployableDeploy => collectible == null ? null : new AbilityType.DeployableDeploy(collectible.id),
                AbilityTypeEnum.Equip => item == null ? null : new AbilityType.Equip(item.id),
                AbilityTypeEnum.Eat => item == null ? null : new AbilityType.Eat(item.id),
                AbilityTypeEnum.PlaceablePlace => item == null ? null : new AbilityType.PlaceablePlace(item.id),
                AbilityTypeEnum.Prospecting => prospecting == null ? null : new AbilityType.Prospecting(prospecting.id),
                AbilityTypeEnum.DeployableToggle => collectible == null ? null : new AbilityType.DeployableToggle(collectible.id),
                AbilityTypeEnum.EquipPreset => new AbilityType.EquipPreset(presetIndex),
                AbilityTypeEnum.Emote => collectible == null ? null : new AbilityType.Emote(collectible.id),
                _ => throw new NotImplementedException()
            };

            return new AbilityUnlockDesc
            {
                Id = id,
                AbilityData = abilityData,
                AbilityTypeEnumId = (int)ability,
                LevelRequirements =
                    levelsRequired?.Select(s => s.ToSats()).ToList() ?? new List<LevelRequirement>(),
                RequiredClaimTechId = requiredClaimTech != null ? requiredClaimTech.id : 0,
                BlockingKnowledges = blockingKnowledges != null ? blockingKnowledges.Select(s => s.id).ToList() : new List<int>(),
                RequiredKnowledges = requiredKnowledges != null ? requiredKnowledges.Select(s => s.id).ToList() : new List<int>(),
                ShowInProgression = showInProgression,
            };
        }

        public override Action<List<AbilityUnlockDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportAbilityUnlockDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_ability_unlock_desc";
        }

        public override object GetPrimaryKey(AbilityUnlockDesc sat)
        {
            return sat.Id;
        }

    }
}