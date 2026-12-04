using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine.Serialization;

namespace BitCraft.StaticData
{
    public partial class ContributionLoot : StaticDataScriptableObject<ContributionLootDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string entryName;

        public EnemyType enemyType;

        public ItemList itemList;

        public int minimumContribution;

        public bool weighted;

        public override string DisplayName => entryName;

        protected override ContributionLootDesc ToSats()
        {
            return new ContributionLootDesc()
            {
                Id = id,
                EnemyTypeId = (int)enemyType,
                ItemListId = itemList.id,
                MinimumContribution = minimumContribution,
                Weighted = weighted,
            };
        }

        public override Action<List<ContributionLootDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportContributionLootDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_contribution_loot_desc";
        }

        public override object GetPrimaryKey(ContributionLootDesc sat)
        {
            return sat.Id;
        }

    }
}