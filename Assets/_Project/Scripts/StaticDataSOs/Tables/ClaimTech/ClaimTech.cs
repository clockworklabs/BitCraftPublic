using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.StaticData
{
    public class ClaimTech : StaticDataScriptableObject<ClaimTechDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string techName;

        public string description;

        [StaticDataFilterable]
        public int tier;

        [StaticDataFilterable]
        public ClaimTechType techType;

        public int suppliesCost;

        [Unit(Units.Second)]
        public int researchTime;

        public List<ClaimTech> requirements;

        [ListDrawerSettings(ListElementLabelName = "ToString")]
        public List<Stack> input;

        public int members;

        public int area;

        public int supplies;

        public uint xpToMintHexCoin;

        public List<ClaimTech> unlocksTechs;

        [LabelText("Cannot be Researched")]
        public bool cannotBeResearched;

        [LabelText("Blocking Claim Techs")]
        public List<ClaimTech> blockingClaimTechs;

        [LabelText("Not shown in UI")]
        public bool notShownInUI;

        [LabelText("DestroyMultiplier"), MinValue(1f)]
        [Tooltip("Damage multiplier when clearing resources on this claim. The highest value among unlocked claim techs applies.")]
        public float destroyMultiplier = 1f;

        public override string DisplayName => techName;

        protected override ClaimTechDesc ToSats()
        {
            return new ClaimTechDesc
            {
                Id = id,
                Name = techName,
                Description = description,
                Tier = tier,
                TechType = techType,
                SuppliesCost = suppliesCost,
                ResearchTime = researchTime,
                Requirements = requirements?.Select(tech => tech.id).ToList() ?? new List<int>(),
                Input = input?.Select(s => s.ToSats()).ToList() ?? new List<ItemStack>(),
                Members = members,
                Area = area,
                Supplies = supplies,
                XpToMintHexCoin = xpToMintHexCoin,
                UnlocksTechs = unlocksTechs?.Select(t => t.id)?.ToList() ?? new List<int>(0),
                CannotBeResearched = cannotBeResearched,
                BlockingClaimTechs = blockingClaimTechs?.Select(t => t.id).ToList(),
                NotShownInUi = notShownInUI,
                DestroyMultiplier = destroyMultiplier,
            };
        }

        public override Action<List<ClaimTechDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportClaimTechDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_claim_tech_desc";
        }


        public override object GetPrimaryKey(ClaimTechDesc sat)
        {
            return sat.Id;
        }

    }
}
