using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class TravelerTradeOrder : StaticDataScriptableObject<TravelerTradeOrderDesc>
    {
        public int startingStock;

        public bool alwaysOffered;

        [StaticDataFilterable]
        public BitCraft.Spacetime.NpcType traveler;

        [ListDrawerSettings(ListElementLabelName = "ToString"), Required]
        public List<Stack> offer;

        [ListDrawerSettings(ListElementLabelName = "ToString"), Required]
        public List<Stack> cost;

        [ListDrawerSettings(ListElementLabelName = "ToString"), Required]
        public List<SkillAndLevel> levelRequirements;
        public bool hideIfRequirementsAreNotMet;

        [ListDrawerSettings(ListElementLabelName = "ToString"), Required]
        public List<Achievement> achievementRequirements;

        [StaticDataFilterable]
        public List<SecondaryKnowledge> blockingKnowledges;
        public bool hideWithBlockingKnowledges;

        [StaticDataFilterable]
        public List<SecondaryKnowledge> requiredKnowledges;
        public bool hideWithoutRequiredKnowledge;

        public override string DisplayName => GetDisplayName();

        protected override TravelerTradeOrderDesc ToSats()
        {
            return new TravelerTradeOrderDesc
            {
                Id = id,
                StartingStock = startingStock < 0 ? int.MaxValue : startingStock,
                AlwaysOffered = alwaysOffered,
                Traveler = traveler,
                OfferItems = offer.Select(s => s.ToSats()).ToList(),
                OfferCargoId = new List<int>(), // will now ignore OfferCargoId and just keep the full offer list
                RequiredItems = cost.Select(s => s.ToSats()).ToList(),
                RequiredCargoId = new List<int>(), // will now ignore RequiredCargoId and just keep the full cost list
                LevelRequirements = levelRequirements != null ?
                    levelRequirements.Select(s => s.ToSats()).ToList() : new List<LevelRequirement>(),
                AchievementRequirements = achievementRequirements != null ? achievementRequirements.Select(a => a.id).ToList() : new List<int>(),
                HideIfRequirementsAreNotMet = hideIfRequirementsAreNotMet,
                BlockingKnowledges = blockingKnowledges != null ? blockingKnowledges.Select(s => s.id).ToList() : new List<int>(),
                HideWithBlockingKnowledges = hideWithBlockingKnowledges,
                RequiredKnowledges = requiredKnowledges != null ? requiredKnowledges.Select(s => s.id).ToList() : new List<int>(),
                HideWithoutRequiredKnowledge = hideWithoutRequiredKnowledge,
            };
        }

        public override Action<List<TravelerTradeOrderDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportTravelerTradeOrderDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_traveler_trade_order_desc";
        }

        private string GetDisplayName()
        {
            return $"[{traveler}] " +
                   $"({(offer is { Count: > 0 } ? offer[0] : "NO OFFER")})" +
                   " -> " +
                   $"({(cost is { Count: > 0 } ? cost[0] : "NO OFFER")})";
        }

        public override object GetPrimaryKey(TravelerTradeOrderDesc sat)
        {
            return sat.Id;
        }

    }
}