using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class ClimbRequirement : MultiStaticDataScriptableObject<ClimbRequirementDesc>
    {
        [Serializable]
        public struct ClimbCost
        {
            public short elevationRangeStart;
            public short elevationRangeEnd;
            public int staminaCost;
            public float minClimbingProficiency;
        }

        [TableList]
        public List<ClimbCost> costs;

        public override string DisplayName => "Climb Requirements";
        protected override bool ShowIdInInspector => false;
        public override bool IdIsAutoInc => true;

        public override IEnumerable<ClimbRequirementDesc> AllToSats()
        {
            return costs.Select(c => new ClimbRequirementDesc
            {
                // Do not explicitly set id, let [AutoInc] do its thing.
                MinElevation = Math.Min(c.elevationRangeStart, c.elevationRangeEnd),
                MaxElevation = Math.Max(c.elevationRangeStart, c.elevationRangeEnd),
                StaminaCost = c.staminaCost,
                MinClimbProficiency = c.minClimbingProficiency
            });
        }

        public override Action<List<ClimbRequirementDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportClimbRequirementDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_climb_requirement_desc";
        }

        public override object GetPrimaryKey(ClimbRequirementDesc sat)
        {
            return sat.Id;
        }

    }
}


