using BitCraft.Spacetime;

public static partial class WorldPathFinder
{
    // This should always be in sync with PathfindingDesc.Types.TraversalSettings
    public enum MoveType
    {
        None, //Should only be used for first node in path
        FinishMove, //Should only be used when sending moves to server where origin == destination
        Walk,
        StepUp,
        Hoist1,
        Down1,
        WalkSwimTransition,
        SwimHoist,
        Down1Swim,
    }

    /*
    public class PathfindingTraversalSettings
    {
        [Serializable]
        public struct TraversalOption
        {
            public int MaxElevation;
            public MoveType MoveType;

            public TraversalOption(int maxElevation, MoveType moveType)
            {
                MaxElevation = maxElevation;
                MoveType = moveType;
            }
        }

        public readonly bool CanWalkOnLand;
        public readonly bool CanWalkInShallowWater;
        public readonly bool CanSwim;
        public bool IsNautical => CanSwim & !CanWalkOnLand;
        public readonly int MaxWalkElevation;
        public readonly int MinWalkElevation;
        public readonly int MaxClimbUpElevation;
        public readonly int MaxClimbDownElevation;
        public int MinWaterDepth; //TODO readonly
        public int MaxWaterDepth;
        public readonly TraversalOption[] CliffTraversalOptionsUp;
        public readonly TraversalOption[] CliffTraversalOptionsDown;
        public readonly bool RequiresTransitions;

        public PathfindingTraversalSettings(TraversalOption[] cliffTraversalOptionsUp, TraversalOption[] cliffTraversalOptionsDown,
            bool canWalkOnLand, bool canWalkInShallowWater, bool canSwim)
        {
            CanWalkOnLand = canWalkOnLand;
            CanWalkInShallowWater = canWalkInShallowWater;
            CanSwim = canSwim;

            if ((cliffTraversalOptionsUp?.Length) == 0 || (cliffTraversalOptionsDown?.Length) == 0)
            {
                throw new Exception("Both traversal options arrays need to be assigned and not empty");
            }
            for (int i = 0; i < cliffTraversalOptionsUp.Length; i++)
            {
                if (cliffTraversalOptionsUp[i].MaxElevation <= 0)
                {
                    throw new Exception("cliffTraversalOptionsUp array can only contain positive elevations");
                }
            }
            for (int i = 0; i < cliffTraversalOptionsDown.Length; i++)
            {
                if (cliffTraversalOptionsDown[i].MaxElevation >= 0)
                {
                    throw new Exception("cliffTraversalOptionsDown array can only contain negative elevations");
                }
            }
            for (int i = 1; i < cliffTraversalOptionsUp.Length; i++)
            {
                if (cliffTraversalOptionsUp[i].MaxElevation <= cliffTraversalOptionsUp[i - 1].MaxElevation)
                {
                    throw new Exception("cliffTraversalOptionsUp array must contain elevations in ascending order. All elevations must be unique");
                }
            }
            for (int i = 1; i < cliffTraversalOptionsDown.Length; i++)
            {
                if (cliffTraversalOptionsDown[i].MaxElevation >= cliffTraversalOptionsDown[i - 1].MaxElevation)
                {
                    throw new Exception("cliffTraversalOptionsDown array must contain elevations in descending order. All elevations must be unique");
                }
            }

            CliffTraversalOptionsUp = cliffTraversalOptionsUp;
            CliffTraversalOptionsDown = cliffTraversalOptionsDown;

            MaxClimbUpElevation = cliffTraversalOptionsUp[cliffTraversalOptionsUp.Length - 1].MaxElevation;
            MaxClimbDownElevation = cliffTraversalOptionsDown[cliffTraversalOptionsDown.Length - 1].MaxElevation;

            MaxWalkElevation = cliffTraversalOptionsUp[0].MaxElevation;
            MinWalkElevation = cliffTraversalOptionsDown[0].MaxElevation;
        }

        private TraversalOption? GetTraversalOptionForElevationDiff(int elevationDiff)
        {
            if (elevationDiff > 0)
            {
                for (int i = 0; i < CliffTraversalOptionsUp.Length; i++)
                {
                    var c = CliffTraversalOptionsUp[i];
                    if (c.MaxElevation >= elevationDiff)
                    {
                        return c;
                    }
                }
            }
            else
            {
                for (int i = 0; i < CliffTraversalOptionsDown.Length; i++)
                {
                    var c = CliffTraversalOptionsDown[i];
                    if (c.MaxElevation <= elevationDiff)
                    {
                        return c;
                    }
                }
            }
            return null;
        }

        public MoveType GetMoveType(int elevationDiff)
        {
            return GetTraversalOptionForElevationDiff(elevationDiff)?.MoveType ??
                throw new Exception($"Failed to get move type for elevation diff {elevationDiff}. Path is likely invalid");
        }
    }
    */

    public static PathfindingDesc DeployableSettings => SpacetimeRegionService.Conn.Db.PathfindingDesc.Id.Find(DeployableEntity.Local?.Description.PathfindingId ?? 0);
    public static PathfindingDesc PlayerSettings => SpacetimeRegionService.Conn.Db.PathfindingDesc.Id.Find(ParametersDesc.Values.PlayerPathfindingId);

    private static PathfindingDesc LocalPlayerSettings()
    {
        var settings = DeployableSettings;
        if (settings != null)
        {
            return settings;
        }
        return PlayerSettings;
    }

}

