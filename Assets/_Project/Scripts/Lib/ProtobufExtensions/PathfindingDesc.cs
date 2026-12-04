using System;
using static WorldPathFinder;

namespace BitCraft.Spacetime
{
    public partial class PathfindingDesc
    {
        public static void SubscribeToDatabase()
        {
            SpacetimeService.conn.Db.PathfindingDesc.OnInsert += PathfindingDesc_OnInsert;
            SpacetimeService.conn.Db.PathfindingDesc.OnUpdate += PathfindingDesc_OnUpdate;
        }

        private static void PathfindingDesc_OnUpdate(EventContext update, PathfindingDesc oldValue, PathfindingDesc newValue)
        {
            newValue.UpdateCachedValues();
        }

        private static void PathfindingDesc_OnInsert(EventContext dbEvent, PathfindingDesc insertedValue)
        {
            insertedValue.UpdateCachedValues();
        }

        private void UpdateCachedValues()
        {
            MaxClimbUpElevation = ClimbUpOptions[ClimbUpOptions.Count - 1].MaxElevationDifference;
            MaxClimbDownElevation = ClimbDownOptions[ClimbDownOptions.Count - 1].MaxElevationDifference;
            MaxWalkElevation = ClimbUpOptions[0].MaxElevationDifference;
            MinWalkElevation = ClimbDownOptions[0].MaxElevationDifference;
            IsNautical = CanSwim & !CanWalkOnLand;
        }

        public bool IsNautical { get; private set; }

        public int MaxClimbUpElevation { get; private set; }

        public int MaxClimbDownElevation { get; private set; }

        public int MaxWalkElevation { get; private set; }
        public int MinWalkElevation { get; private set; }

        public void Validate()
        {
            if ((ClimbUpOptions?.Count) == 0 || (ClimbDownOptions?.Count) == 0)
            {
                throw new Exception("PathfindingDesc: Both traversal options arrays need to be assigned and not empty");
            }
            for (int i = 0; i < ClimbUpOptions.Count; i++)
            {
                if (ClimbUpOptions[i].MaxElevationDifference <= 0)
                {
                    throw new Exception("PathfindingDesc: ClimbUpOptions array can only contain positive elevations");
                }
            }
            for (int i = 0; i < ClimbDownOptions.Count; i++)
            {
                if (ClimbDownOptions[i].MaxElevationDifference >= 0)
                {
                    throw new Exception("PathfindingDesc: ClimbDownOptions array can only contain negative elevations");
                }
            }
            for (int i = 1; i < ClimbUpOptions.Count; i++)
            {
                if (ClimbUpOptions[i].MaxElevationDifference <= ClimbUpOptions[i - 1].MaxElevationDifference)
                {
                    throw new Exception("PathfindingDesc: ClimbUpOptions array must contain elevations in ascending order. All elevations must be unique");
                }
            }
            for (int i = 1; i < ClimbDownOptions.Count; i++)
            {
                if (ClimbDownOptions[i].MaxElevationDifference >= ClimbDownOptions[i - 1].MaxElevationDifference)
                {
                    throw new Exception("PathfindingDesc: ClimbDownOptions array must contain elevations in descending order. All elevations must be unique");
                }
            }
        }

        private PathfindingTraversalOption? GetTraversalOptionForElevationDiff(int elevationDiff)
        {
            if (elevationDiff > 0)
            {
                for (int i = 0; i < ClimbUpOptions.Count; i++)
                {
                    var c = ClimbUpOptions[i];
                    if (c.MaxElevationDifference >= elevationDiff)
                    {
                        return c;
                    }
                }
            }
            else
            {
                for (int i = 0; i < ClimbDownOptions.Count; i++)
                {
                    var c = ClimbDownOptions[i];
                    if (c.MaxElevationDifference <= elevationDiff)
                    {
                        return c;
                    }
                }
            }
            return null;
        }

        public MoveType GetMoveType(int elevationDiff)
        {
            var moveType = GetTraversalOptionForElevationDiff(elevationDiff)?.MoveType ??
                throw new Exception($"Failed to get move type for elevation diff {elevationDiff}. Path is likely invalid");

            return (MoveType)moveType;
        }

        public bool IsPet() => Id == 2127231545;
    }
}