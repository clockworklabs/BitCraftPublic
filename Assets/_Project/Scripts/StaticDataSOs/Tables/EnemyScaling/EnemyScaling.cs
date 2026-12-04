using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class EnemyScaling : StaticDataScriptableObject<EnemyScalingDesc>
    {
        [StaticDataFilterable]
        public EnemyType type;

        public int requiredPlayers;

        public int scaledArmorBonus;    // we can't use armor because of the contribution / experience loss
        public int strengthBonus;
        public int accuracyBonus;
        public int evasionBonus;
        public int minDamageBonus;
        public int maxDamageBonus;

        protected override bool ShowIdInInspector => false;
        public override string DisplayName => $"{type}_{requiredPlayers}";

        protected override EnemyScalingDesc ToSats()
        {
            return new EnemyScalingDesc
            {
                Id = id,
                EnemyTypeId = (int)type,
                RequiredPlayersCount = requiredPlayers,
                ScaledArmorBonus = scaledArmorBonus,
                StrengthBonus = strengthBonus,
                AccuracyBonus = accuracyBonus,
                EvasionBonus = evasionBonus,
                MinDamageBonus = minDamageBonus,
                MaxDamageBonus = maxDamageBonus,
            };
        }

        public override Action<List<EnemyScalingDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportEnemyScalingDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_enemy_scaling_desc";
        }

        public override object GetPrimaryKey(EnemyScalingDesc sat)
        {
            return sat.EnemyTypeId;
        }

    }
}