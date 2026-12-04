using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class EnemyAI : StaticDataScriptableObject<EnemyAiParamsDesc>
    {
        [StaticDataFilterable]
        public EnemyType enemyType;

        [StaticDataFilterable]
        public Spacetime.Biome biome;

        public int averageHerdSize;

        public float varHerdSize;

        public float herdsPerChunk;

        public int roamingDistance;

        public float spawnEagerness;

        [LabelText("TimeOfDay"), HorizontalGroup("TimeOfDay")]
        public float timeOfDayStart;
        [HorizontalGroup("TimeOfDay"), HideLabel]
        public float timeOfDayEnd;

        public float spawnFrequencyMinutes;

        public override string DisplayName => $"{enemyType}_{biome}";

        protected override EnemyAiParamsDesc ToSats()
        {
            return new EnemyAiParamsDesc
            {
                Id = id,
                EnemyType = enemyType,
                Biome = biome,
                AvgHerdSize = averageHerdSize,
                VarHerdSize = varHerdSize,
                HerdsPerChunk = herdsPerChunk,
                RoamingDistance = roamingDistance,
                SpawnEagerness = spawnEagerness,
                TimeOfDayStart = timeOfDayStart,
                TimeOfDayEnd = timeOfDayEnd,
                SpawnFrequencyMinutes = spawnFrequencyMinutes,
            };
        }

        public override Action<List<EnemyAiParamsDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportEnemyAiParamsDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_enemy_ai_params_desc";
        }

        public override object GetPrimaryKey(EnemyAiParamsDesc sat)
        {
            return sat.Id;
        }

    }
}



