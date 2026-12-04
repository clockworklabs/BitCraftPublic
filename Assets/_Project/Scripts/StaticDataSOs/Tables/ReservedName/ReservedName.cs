using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using HexGridUtil;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.StaticData
{
    public class ReservedName : StaticDataScriptableObject<ReservedNameDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string name;

        public override string DisplayName => name;

        protected override ReservedNameDesc ToSats()
        {
            return new ReservedNameDesc
            {
                Name = name.ToLower(),
            };
        }

        public override Action<List<ReservedNameDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportReservedNameDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_reserved_name_desc";
        }

        public override object GetPrimaryKey(ReservedNameDesc sat)
        {
            return sat.Name;
        }
    }
}