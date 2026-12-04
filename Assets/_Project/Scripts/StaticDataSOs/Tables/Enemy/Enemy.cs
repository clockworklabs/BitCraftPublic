using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class Enemy : StaticDataScriptableObject<EnemyDesc>
    {
        [StaticDataFilterable]
        public EnemyType type;

        [StaticDataFilterable, RenameAssetField]
        public string enemyName;

        [StaticDataFilterable]
        public bool huntable;

        [TextArea]
        public string description;

        [Required]
        public Pathfinding pathfinding;

        [Required]
        public TargetingMatrix targetingMatrix;

        public List<CombatAction> combatActions;

        [StaticDataFilterable]
        public string tag;

        [StaticDataFilterable]
        public int tier;

        [StaticDataFilterable]
        public Rarity rarity;

        [ListDrawerSettings(ListElementLabelName = "GetListLabel"), StaticDataFilterable]
        public List<StackAndChance> extractedStacks;

        [StaticDataFilterable]
        public List<SkillAndExperience> experiencePerDamageDealt;

        [BoxGroup("Stats")]
        public int minSpeed;

        [BoxGroup("Stats")]
        public int maxSpeed;

        [BoxGroup("Stats")]
        public float radius = 0.5f;

        [BoxGroup("Stats"), Range(0.001f, 1f), Tooltip("accepted dot product to run away from threat, or to move towards prey. 1 = ahead, 0.5 = 45 degrees, 0.0 = right or left")]
        public float awarenessDestinationThreshold;

        [BoxGroup("Stats"), Tooltip("minimum time (in seconds) before the enemy will pick a random destination if aware of the player and still outside aggro range")]
        public float minAwarenessTickSec;

        [BoxGroup("Stats"), Tooltip("maximum time (in seconds) before the enemy will pick a random destination if aware of the player and still outside aggro range")]
        public float maxAwarenessTickSec;

        [BoxGroup("Stats")]
        public int maxHealth;

        [BoxGroup("Stats")]
        public bool ignoreDamage;

        [BoxGroup("Stats")]
        public float healthRegenQuantity;

        [BoxGroup("Stats")]
        public int armor;

        [BoxGroup("Stats")]
        public int strength;

        [BoxGroup("Stats")]
        public int accuracy;

        [BoxGroup("Stats")]
        public int evasion;

        [BoxGroup("Stats")]
        public int minDamage;

        [BoxGroup("Stats")]
        public int maxDamage;

        [BoxGroup("Stats")]
        public float cooldownMultiplier;

        [BoxGroup("DaytimeStats")]
        public int daytimeDetectRange;

        [BoxGroup("DaytimeStats")]
        public int daytimeAggroRange;

        [BoxGroup("DaytimeStats")]
        public int daytimeDeaggroRange;

        [BoxGroup("NighttimeStats")]
        public int nighttimeDetectRange;

        [BoxGroup("NighttimeStats")]
        public int nighttimeAggroRange;

        [BoxGroup("NighttimeStats")]
        public int nighttimeDeaggroRange;

        [BoxGroup("Stats")]
        public int evadeRange;

        [BoxGroup("Stats")]
        public float deaggroHealthThreshold;

        [BoxGroup("Stats")]
        public int attackLevel;

        [BoxGroup("Stats")]
        public int defenseLevel;

        public string prefabAddress;

        public string iconAddress;

        protected override bool ShowIdInInspector => false;
        public override string DisplayName => enemyName;

        protected override EnemyDesc ToSats()
        {
            return new EnemyDesc
            {
                EnemyType = (int)type,
                Name = enemyName,
                Description = description,
                MinSpeed = minSpeed,
                MaxSpeed = maxSpeed,
                Radius = radius,
                AwarenessDestinationThreshold = awarenessDestinationThreshold,
                MinAwarenessTickSec = minAwarenessTickSec,
                MaxAwarenessTickSec = maxAwarenessTickSec,
                MaxHealth = maxHealth,
                IgnoreDamage = ignoreDamage,
                HealthRegenQuantity = healthRegenQuantity,
                Armor = armor,
                Strength = strength,
                MinDamage = minDamage,
                MaxDamage = maxDamage,
                Accuracy = accuracy,
                Evasion = evasion,
                CooldownMultiplier = cooldownMultiplier,
                DaytimeDetectRange = daytimeDetectRange,
                DaytimeAggroRange = daytimeAggroRange,
                DaytimeDeaggroRange = daytimeDeaggroRange,
                NighttimeDetectRange = nighttimeDetectRange,
                NighttimeAggroRange = nighttimeAggroRange,
                NighttimeDeaggroRange = nighttimeDeaggroRange,
                DeaggroHealthThreshold = deaggroHealthThreshold,
                EvadeRange = evadeRange,
                PrefabAddress = prefabAddress,
                IconAddress = iconAddress,
                ExtractedItemStacks = extractedStacks?.Select(s => s.ToSats()).ToList() ?? new List<ProbabilisticItemStack>(),
                TargetingMatrixId = targetingMatrix.id,
                CombatActionsIds = combatActions.Select(x => x.id).ToList(),
                ExperiencePerDamageDealt = experiencePerDamageDealt?.Select(x => x.ToSats()).ToList() ?? new List<ExperienceStackF32>(),
                Tier = tier,
                Tag = tag,
                Rarity = rarity,
                Huntable = huntable,
                AttackLevel = attackLevel,
                DefenseLevel = defenseLevel,
                PathfindingId = pathfinding.id,
            };
        }

        public override Action<List<EnemyDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportEnemyDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_enemy_desc";
        }

        public override object GetPrimaryKey(EnemyDesc sat)
        {
            return sat.EnemyType;
        }

    }
}