using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.VFX;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public partial class CombatAction : StaticDataScriptableObject<CombatActionDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string actionName;

        [TextArea]
        public string description;

        public string spriteAddress;

        public bool learnedByPlayer;

        public uint range;

        public float maxRange;

        public bool autoCast;

        [StaticDataFilterable]
        public List<WeaponType> requiredWeapons;

        [Unit(Units.Second)]
        public float leadInTime;

        [Unit(Units.Second)]
        public float inactionTime;

        public bool canMoveDuringLeadIn;

        [StaticDataFilterable, Unit(Units.Second)]
        public float cooldown;

        [StaticDataFilterable, Unit(Units.Second)]
        public float globalCooldown;

        [StaticDataFilterable]
        public bool ignoreGlobalCooldown;

        [StaticDataFilterable]
        public float strengthMultiplier;

        [StaticDataFilterable]
        public float accuracyMultiplier;

        [StaticDataFilterable]
        public float staminaUse;

        public int weaponDurabilityLost;

        public List<Buff.BuffEffect> selfBuffEffects;

        public List<Buff.BuffEffect> targetBuffEffects;

        [HorizontalGroup("Skill")]
        public Skill skillRequired;

        [HorizontalGroup("Skill")]
        public int skillLevelRequired;

        public Animation attackAnimation;

        public bool hasProjectile;

        [ShowIf(nameof(hasProjectile)), HorizontalGroup("Projectile")]
        public VfxReference projectileVfx;

        [ShowIf(nameof(hasProjectile)), HorizontalGroup("Projectile", width: 100), LabelText("Speed")]
        public float projectileSpeed;

        public VfxReference impactVfx;

        [HideIf(nameof(learnedByPlayer))]   // We don't care (at the moment) about self-inflicted threat by players
        public float selfThreatAgainstBuildings;
        [HideIf(nameof(learnedByPlayer))]   // We don't care (at the moment) about self-inflicted threat by players
        public float selfThreatAgainstEnemies;
        [ShowIf(nameof(learnedByPlayer))]   // We don't care (at the moment) about threat inflicted by enemies (to players or buildings). This will change if enemies can attack enemies or npcs.
        public float baseThreat;
        [ShowIf(nameof(learnedByPlayer))]   // We don't care (at the moment) about threat inflicted by enemies (to players or buildings). This will change if enemies can attack enemies or npcs.
        public float threatPerDamage;
        public bool isSelfTargeting;
        public bool isTauntAction;
        public override string DisplayName => actionName;

        protected override CombatActionDesc ToSats()
        {
            return new CombatActionDesc
            {
                Name = actionName,
                Id = id,
                LearnedByPlayer = learnedByPlayer,
                Range = range,
                MaxRange = maxRange,
                AutoCast = autoCast,
                WeaponTypeRequirements = requiredWeapons.Select(w => w.id).ToList(),
                LeadInTime = leadInTime,
                InactionTime = inactionTime,
                CanMoveDuringLeadIn = canMoveDuringLeadIn,
                Cooldown = cooldown,
                GlobalCooldown = globalCooldown,
                IgnoreGlobalCooldown = ignoreGlobalCooldown,
                StrengthMultiplier = strengthMultiplier,
                AccuracyMultiplier = accuracyMultiplier,
                StaminaUse = staminaUse,
                WeaponDurabilityLost = weaponDurabilityLost,
                SelfBuffs = selfBuffEffects?.Select(b => new Spacetime.BuffEffect { BuffId = b.buff.id, Duration = b.duration == 0 ? null : b.duration }).ToList() ?? new List<Spacetime.BuffEffect>(),
                TargetBuffs = targetBuffEffects?.Select(b => new Spacetime.BuffEffect { BuffId = b.buff.id, Duration = b.duration == 0 ? null : b.duration }).ToList() ?? new List<Spacetime.BuffEffect>(),
                LevelRequirement = new LevelRequirement() { Level = skillLevelRequired, SkillId = skillRequired.id },
                IconAssetName = spriteAddress,
                PlayerAnimationId = attackAnimation.isPlayerAnim ? attackAnimation.GetPlayerAnimID() : -1,
                NpcAnimationName = attackAnimation.isPlayerAnim ? "" : attackAnimation.npcAnimationName,
                ProjectileVfx = hasProjectile && projectileVfx.IsValid ? projectileVfx.key : "",
                ProjectileSpeed = hasProjectile ? projectileSpeed : -1,
                HitVfx = impactVfx.IsValid ? impactVfx.key : "",
                Description = description,
                SelfThreatAgainstBuildings = selfThreatAgainstBuildings,
                SelfThreatAgainstEnemies = selfThreatAgainstEnemies,
                BaseThreat = baseThreat,
                ThreatPerDamage = threatPerDamage,
                IsSelfTargeting = isSelfTargeting,
                IsTauntAction = isTauntAction,
            };
        }

        public override Action<List<CombatActionDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportCombatActionDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_combat_action_desc";
        }

        public override object GetPrimaryKey(CombatActionDesc sat)
        {
            return sat.Id;
        }

    }
}