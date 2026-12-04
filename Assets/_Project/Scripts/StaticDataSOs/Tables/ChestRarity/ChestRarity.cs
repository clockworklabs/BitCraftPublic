using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public partial class ChestRarity : StaticDataScriptableObject<ChestRarityDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string chestName;

        [ListDrawerSettings(ListElementLabelName = "@BitCraft.StaticData.ChestRarity.Possibility.GetListLabel($property)")]
        public List<Possibility> possibilities;

        public override string DisplayName => chestName;

        protected override ChestRarityDesc ToSats()
        {
            return new ChestRarityDesc
            {
                Id = id,
                Name = chestName,
                LootRarities = possibilities.Select(p => p.ToSats()).ToList()
            };
        }

        public override Action<List<ChestRarityDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportChestRarityDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_chest_rarity_desc";
        }

        public override object GetPrimaryKey(ChestRarityDesc sat)
        {
            return sat.Id;
        }

    }
}



