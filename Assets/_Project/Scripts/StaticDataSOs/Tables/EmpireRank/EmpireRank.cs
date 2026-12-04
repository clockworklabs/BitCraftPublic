using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.StaticData
{
    public class EmpireRank : StaticDataScriptableObject<EmpireRankDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string title;

        [StaticDataFilterable]
        public int rank;

        public int maxCount;

        [BoxGroup("Permissions")]
        public bool supplyNode;

        [BoxGroup("Permissions")]
        public bool collectHexiteCapsule;

        [BoxGroup("Permissions")]
        public bool buildWatchtower;

        [BoxGroup("Permissions")]
        public bool inviteSettlement;

        [BoxGroup("Permissions")]
        public bool flagSiege;

        [BoxGroup("Permissions")]
        public bool approveEmpireSubmission;

        [BoxGroup("Permissions")]
        public bool promote;

        [BoxGroup("Permissions")]
        public bool flagExpansion;

        [BoxGroup("Permissions")]
        public bool craftHexiteCapsule;

        [BoxGroup("Permissions")]
        public bool harvestEmpireResources;

        [BoxGroup("Permissions")]
        public bool withdrawEmpireCurrency;

        [BoxGroup("Permissions")]
        public bool manageBlacklist;

        public override string DisplayName => title;
        protected override bool ShowIdInInspector => false;

        protected override EmpireRankDesc ToSats()
        {
            var numPermissions = Enum.GetNames(typeof(Global.EmpirePermission)).Length;
            var permissions = new bool[numPermissions];

            permissions[(int)Global.EmpirePermission.SupplyNode] = supplyNode;
            permissions[(int)Global.EmpirePermission.CollectHexiteCapsule] = collectHexiteCapsule;
            permissions[(int)Global.EmpirePermission.BuildWatchtower] = buildWatchtower;
            permissions[(int)Global.EmpirePermission.FlagWatchtowerToSiege] = flagSiege;
            permissions[(int)Global.EmpirePermission.AproveEmpireSubmissions] = approveEmpireSubmission;
            permissions[(int)Global.EmpirePermission.PromoteLesserRanks] = promote;
            permissions[(int)Global.EmpirePermission.CraftHexiteCapsule] = craftHexiteCapsule;
            permissions[(int)Global.EmpirePermission.Count] = false;
            permissions[(int)Global.EmpirePermission.HarvestEmpireResources] = harvestEmpireResources;
            permissions[(int)Global.EmpirePermission.WithdrawEmpireCurrency] = withdrawEmpireCurrency;
            permissions[(int)Global.EmpirePermission.ManageBlacklist] = manageBlacklist;


            return new EmpireRankDesc
            {
                Rank = rank,
                Title = title,
                MaxCount = maxCount > 0 ? maxCount : null,
                Permissions = permissions.ToList()
            };
        }

        public override Action<List<EmpireRankDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportEmpireRankDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_empire_rank_desc";
        }

        public override object GetPrimaryKey(EmpireRankDesc sat)
        {
            return sat.Rank;
        }

    }
}