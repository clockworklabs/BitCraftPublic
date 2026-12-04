using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.StaticData
{
    public class SecondaryKnowledge : StaticDataScriptableObject<SecondaryKnowledgeDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string knowledgeName;

        public override string DisplayName => knowledgeName;

        protected override SecondaryKnowledgeDesc ToSats()
        {
            return new SecondaryKnowledgeDesc { Id = id, Name = knowledgeName };
        }

        public override Action<List<SecondaryKnowledgeDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportSecondaryKnowledgeDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_secondary_knowledge_desc";
        }

        public override object GetPrimaryKey(SecondaryKnowledgeDesc sat)
        {
            return sat.Id;
        }

    }
}



