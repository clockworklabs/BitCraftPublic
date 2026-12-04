using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class ClaimTileCost : MultiStaticDataScriptableObject<Spacetime.ClaimTileCost>
    {
        [Serializable]
        public struct TileAndCost
        {
            public int numberOfTiles;
            public float costPerTile;
        }

        [TableList]
        public List<TileAndCost> costs;

        public override string DisplayName => "Claim Tile Costs";
        protected override bool ShowIdInInspector => false;

        public override IEnumerable<Spacetime.ClaimTileCost> AllToSats()
        {
            return costs.Select(c =>
                new Spacetime.ClaimTileCost() { CostPerTile = c.costPerTile, TileCount = c.numberOfTiles });
        }

        public override Action<List<Spacetime.ClaimTileCost>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportClaimTileCost;
        }

        public override string GetStageReducer()
        {
            return "stage_claim_tile_cost";
        }

        public override object GetPrimaryKey(Spacetime.ClaimTileCost sat)
        {
            return sat.TileCount;
        }

    }
}


