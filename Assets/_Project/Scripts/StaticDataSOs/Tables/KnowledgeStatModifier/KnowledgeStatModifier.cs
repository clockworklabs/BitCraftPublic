using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class KnowledgeStatModifier : StaticDataScriptableObject<KnowledgeStatModifierDesc>
    {
        public SecondaryKnowledge knowledge;

        public List<Buff.BuffStat> stats;

        public override string DisplayName => $"{knowledge.DisplayName}";

        protected override KnowledgeStatModifierDesc ToSats()
        {
            if (stats != null && stats.Any(b => b.statType == CharacterStatType.SprintMultiplier || b.statType == CharacterStatType.SprintStaminaDrain))
            {
                UnityEngine.Debug.LogError($"KnowledgeStatModifier {knowledge?.DisplayName} ({id}) has SprintMultiplier or SprintStaminaDrain stat");
            }

            return new KnowledgeStatModifierDesc
            {
                SecondaryKnowledgeId = knowledge.id,
                Stats = stats?.Select(s => s.ToSats()).ToList() ?? new List<CsvStatEntry>(),
            };
        }

        public override Action<List<KnowledgeStatModifierDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportKnowledgeStatModifierDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_knowledge_stat_modifier_desc";
        }

        public override object GetPrimaryKey(KnowledgeStatModifierDesc sat)
        {
            return sat.SecondaryKnowledgeId;
        }

    }
}