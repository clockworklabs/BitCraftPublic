using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft.StaticData
{
    public partial class AbilityCustom : StaticDataScriptableObject<AbilityCustomDesc>
    {
        public string abilityName;

        [TextArea]
        public string description;

        [Tooltip("Every stack is required to cast. Each stack's consumption chance independently determines whether it is removed.")]
        public List<InputStack> inputStacks;

        [ListDrawerSettings(ListElementLabelName = "GetListLabel")]
        [Tooltip("Each stack independently rolls its chance when the ability succeeds.")]
        public List<StackAndChance> outputStacks;

        [ListDrawerSettings(ListElementLabelName = "GetListLabel")]
        [Tooltip("Each placeable independently rolls its chance when the ability succeeds.")]
        public List<SpawnedPlaceableEntry> spawnedPlaceables;

        public int staminaCost;
        public int healthCost;
        public float castTime;
        public float range;
        public bool friendly;
        public float radius;
        public List<Buff.BuffEffect> buffs;
        public bool buffToggle;
        public int damage;
        public float threat;

        [StaticDataFilterable, Unit(Units.Second)]
        public float cooldown;
        [StaticDataFilterable, Unit(Units.Second)]
        public float globalCooldown;

        public AbilityCustom linkedAbility;
        public string animation;

#if UNITY_EDITOR
        [ValueDropdown(nameof(GetAbilitySpriteAddresses))]
#endif
        public string spriteAddress;

#if UNITY_EDITOR
        private const string AbilitySpriteFolder = "Assets/_Project/StaticAssets/_AddressedAssets/Sprites/Randy UI/Standalone/Actions";

        private static IEnumerable<ValueDropdownItem> GetAbilitySpriteAddresses()
        {
            yield return new ValueDropdownItem("(None)", string.Empty);

            var sprites = AssetDatabase.FindAssets("t:Sprite", new[] { AbilitySpriteFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<Sprite>)
                .Where(sprite => sprite != null)
                .OrderBy(sprite => sprite.name, StringComparer.OrdinalIgnoreCase);

            foreach (var sprite in sprites)
            {
                yield return new ValueDropdownItem(sprite.name, $"UI/{sprite.name}");
            }
        }
#endif
        [Tooltip("The ability requires any one active buff from this list. Leave empty for no buff requirement.")]
        public List<Buff> requiredBuffs;
        [Tooltip("Consume the first active required buff, in list order, when the ability succeeds.")]
        public bool consumeRequiredBuff;

        [Tooltip("Instantly performs a hit against the player's current crafting or gathering action.")]
        public bool performProfessionHit;
        [MinValue(0)]
        [Tooltip("Flat damage added after the normal profession hit's critical-hit calculation.")]
        public int professionHitBonusDamage;
        [ShowIf(nameof(performProfessionHit)), StaticDataFilterable]
        [Tooltip("The recipe skill this profession hit supports. Any allows every crafting and gathering skill.")]
        public SkillType professionHitSkill = SkillType.Any;

        public override string DisplayName => abilityName;

        protected override AbilityCustomDesc ToSats()
        {
            return new AbilityCustomDesc
            {
                Id = id,
                AbilityName = abilityName,
                Description = description ?? "",
                InputItemStacks = inputStacks?.Select(stack => stack.ToSats()).ToList() ?? new List<InputItemStack>(),
                OutputItemStacks = outputStacks?.Select(stack => stack.ToSats()).ToList() ?? new List<ProbabilisticItemStack>(),
                SpawnedPlaceables = spawnedPlaceables?.Select(entry => entry.ToSats()).ToList() ?? new List<ExtractionSpawnedPlaceable>(),
                StaminaCost = staminaCost,
                HealthCost = healthCost,
                CastTime = castTime,
                Range = range,
                Friendly = friendly,
                Radius = radius,
                Buffs = buffs?.Select(b => new Spacetime.BuffEffect { BuffId = b.buff.id, Duration = b.duration == 0 ? null : b.duration }).ToList() ?? new List<Spacetime.BuffEffect>(),
                BuffToggle = buffToggle,
                Damage = damage,
                ThreatValue = threat,
                Cooldown = cooldown,
                GlobalCooldown = globalCooldown,
                LinkedAbilityBuffDescId = linkedAbility?.id ?? 0,
                Animation = animation,
                IconPath = spriteAddress,
                RequiredBuffIds = requiredBuffs?.Where(buff => buff != null).Select(buff => buff.id).ToList(),
                ConsumeRequiredBuff = consumeRequiredBuff,
                PerformProfessionHit = performProfessionHit,
                ProfessionHitBonusDamage = professionHitBonusDamage,
                ProfessionHitSkillId = (int)professionHitSkill
            };
        }

        public override Action<List<AbilityCustomDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportAbilityCustomDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_ability_custom_desc";
        }

        public override object GetPrimaryKey(AbilityCustomDesc sat)
        {
            return sat.Id;
        }

        [Serializable, InlineProperty]
        public struct SpawnedPlaceableEntry
        {
            [Required]
            public Placeable placeable;

            [LabelText("Spawn chance"), PropertyRange(0f, 1f)]
            [Tooltip("The independent chance for this placeable to spawn each time the ability succeeds.")]
            public float chance;

            [LabelText("Spawn radius"), MinMaxSlider(0, 10)]
            public Vector2Int spawnRadius;

            public ExtractionSpawnedPlaceable ToSats()
            {
                return new ExtractionSpawnedPlaceable
                {
                    PlaceableId = placeable != null ? placeable.id : 0,
                    Chance = chance,
                    RadiusMin = spawnRadius.x,
                    RadiusMax = spawnRadius.y,
                };
            }

            public string GetListLabel()
            {
                return placeable != null ? placeable.DisplayName : "=== Null Placeable ===";
            }
        }

    }
}