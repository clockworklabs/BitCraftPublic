using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class TargetingMatrix : StaticDataScriptableObject<TargetingMatrixDesc>
    {
        [Serializable]
        public struct Attack
        {
            public TargetingMatrix target;
            public float weight;
        }

        [StaticDataFilterable, RenameAssetField]
        public string description;

        public bool interact;

        [TableList]
        public List<Attack> categoriesAttacked;

        public override string DisplayName => description;

        protected override TargetingMatrixDesc ToSats()
        {
            return new TargetingMatrixDesc
            {
                Id = id,
                Interact = interact,
                CategoriesAttacked = categoriesAttacked?.Select(c => c.target.id).ToList() ?? new List<int>(),
                CategoriesWeights = categoriesAttacked?.Select(c => c.weight).ToList() ?? new List<float>()
            };
        }

        public override Action<List<TargetingMatrixDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportTargetingMatrixDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_targeting_matrix_desc";
        }

        public override object GetPrimaryKey(TargetingMatrixDesc sat)
        {
            return sat.Id;
        }

    }
}



