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
    public partial class Pathfinding : StaticDataScriptableObject<PathfindingDesc>
    {
        public string pathfindingName;
        public bool canWalkOnLand;
        public bool canSwim;
        public bool requiresTransitions;
        public int minWaterDepth;
        public int maxWaterDepth;
        public int maxSwimHeightDelta;
        public bool avoidLight;

        public List<PathfindingTraversalOption> climbUpOptions;
        public List<PathfindingTraversalOption> climbDownOptions;
        public int Id => this.id;

        public override string DisplayName => pathfindingName;

        protected override PathfindingDesc ToSats()
        {
            var desc = new PathfindingDesc
            {
                Id = id,
                CanWalkOnLand = canWalkOnLand,
                CanSwim = canSwim,
                RequiresTransitions = requiresTransitions,
                ClimbUpOptions = PathfindingTraversalOptionToSats(climbUpOptions),
                ClimbDownOptions = PathfindingTraversalOptionToSats(climbDownOptions),
                MaxWaterDepth = maxWaterDepth < 0 ? int.MaxValue : maxWaterDepth,
                MinWaterDepth = minWaterDepth < 0 ? int.MinValue : minWaterDepth,
                MaxSwimHeightDelta = maxSwimHeightDelta < 0 ? int.MaxValue : maxSwimHeightDelta,
                AvoidLight = avoidLight,
            };

            desc.Validate();

            return desc;
        }

        public override Action<List<PathfindingDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportPathfindingDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_pathfinding_desc";
        }

        public override object GetPrimaryKey(PathfindingDesc sat)
        {
            return sat.Id;
        }

    }
}



