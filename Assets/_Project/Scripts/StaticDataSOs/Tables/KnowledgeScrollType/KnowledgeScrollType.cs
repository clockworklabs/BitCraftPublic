using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class KnowledgeScrollType : StaticDataScriptableObject<KnowledgeScrollTypeDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string typeName;

        public override string DisplayName => typeName;

        protected override KnowledgeScrollTypeDesc ToSats()
        {
            return new KnowledgeScrollTypeDesc
            {
                Id = id,
                Name = typeName
            };
        }

        public override Action<List<KnowledgeScrollTypeDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportKnowledgeScrollTypeDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_knowledge_scroll_type_desc";
        }

        public override object GetPrimaryKey(KnowledgeScrollTypeDesc sat)
        {
            return sat.Id;
        }

    }
}



