using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class PlayerHousing : StaticDataScriptableObject<PlayerHousingDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string playerHousingName;

        [Required, StaticDataFilterable]
        public SecondaryKnowledge secondaryKnowledge;

        [Required, StaticDataFilterable]
        public Building buildingTemplate;

        [Required, StaticDataFilterable]
        public int rank;

        public override string DisplayName => playerHousingName;

        protected override PlayerHousingDesc ToSats()
        {
            return new PlayerHousingDesc
            {
                SecondaryKnowledgeId = secondaryKnowledge.id,
                Name = playerHousingName,
                TemplateBuildingId = buildingTemplate.id,
                Rank = rank
            };
        }

        public override Action<List<PlayerHousingDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportPlayerHousingDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_player_housing_desc";
        }

        public override object GetPrimaryKey(PlayerHousingDesc sat)
        {
            return sat.SecondaryKnowledgeId;
        }

    }
}