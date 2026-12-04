using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

#if UNITY_EDITOR
using UnityEngine;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.StaticData
{
    public partial class Pathfinding
    {
        [Serializable]
        public struct PathfindingTraversalOption
        {
            public int maxElevationDifference;
            public TraversalSettings moveType;
        }

        private List<Spacetime.PathfindingTraversalOption> PathfindingTraversalOptionToSats(List<PathfindingTraversalOption> data)
        {
            return data.Select(p => new Spacetime.PathfindingTraversalOption()
            {
                MaxElevationDifference = p.maxElevationDifference,
                MoveType = p.moveType
            }).ToList();
        }
    }
}