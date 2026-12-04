using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace BitCraft.StaticData
{
    public class EquipmentPresetKnowledge : StaticDataScriptableObject<EquipmentPresetKnowledgeDesc>
    {
        [StaticDataFilterable, Required]
        public SecondaryKnowledge knowledge;

        protected override bool ShowIdInInspector => false;
        public override string DisplayName => knowledge != null ? knowledge.DisplayName : "=== Null Knowledge ===";

        protected override EquipmentPresetKnowledgeDesc ToSats()
        {
            // Data validations

            return new EquipmentPresetKnowledgeDesc
            {
                KnowledgeId = knowledge.id,
            };
        }

        public override Action<List<EquipmentPresetKnowledgeDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportEquipmentPresetKnowledgeDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_equipment_preset_knowledge_desc";
        }

        public override object GetPrimaryKey(EquipmentPresetKnowledgeDesc sat)
        {
            return sat.KnowledgeId;
        }

    }
}