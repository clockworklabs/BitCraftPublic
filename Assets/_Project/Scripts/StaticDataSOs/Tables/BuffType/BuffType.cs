using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class BuffType : StaticDataScriptableObject<BuffTypeDesc>
    {
        [RenameAssetField, StaticDataFilterable]
        public string typeName;

        [StaticDataFilterable]
        public BuffCategory category = BuffCategory.Generic;

        public override string DisplayName => typeName;

        protected override BuffTypeDesc ToSats()
        {
            return new BuffTypeDesc
            {
                Id = id,
                Name = typeName,
                Category = (int)category,
            };
        }

        public override Action<List<BuffTypeDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportBuffTypeDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_buff_type_desc";
        }

        public override object GetPrimaryKey(BuffTypeDesc sat)
        {
            return sat.Id;
        }

    }
}



