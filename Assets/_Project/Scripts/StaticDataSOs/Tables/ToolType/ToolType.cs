using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.StaticData
{
    public class ToolType : StaticDataScriptableObject<ToolTypeDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string toolTypeName;

        public Skill skill;

        public override string DisplayName => toolTypeName;

        protected override ToolTypeDesc ToSats()
        {
            return new ToolTypeDesc
            {
                Id = id,
                Name = toolTypeName ?? "",
                SkillId = skill == null ? 0 : skill.id
            };
        }

        public override Action<List<ToolTypeDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportToolTypeDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_tool_type_desc";
        }

        public override object GetPrimaryKey(ToolTypeDesc sat)
        {
            return sat.Id;
        }

    }
}



