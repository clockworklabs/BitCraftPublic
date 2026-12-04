using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft;
using UnityEngine;

public class ClimbController
{
    public enum ClimbType
    {
        None,

        Hoist1 = 10,
        Hoist2 = 20,
        ClimbUp = 30,

        Down1 = 110,
        Down2 = 120,
        ClimbDown = 130,
        Down1Swim = 140,
    }

    public struct ClimbActionDescription
    {
        //Keep this struct small for fast lookup
        public ClimbType Type;
        public int MinElevationDiff;
        public int MaxElevationDiff;

        public ClimbActionDescription(ClimbType type, (int, int) elevationRange)
        {
            Type = type;
            MinElevationDiff = Mathf.Min(elevationRange.Item1, elevationRange.Item2);
            MaxElevationDiff = Mathf.Max(elevationRange.Item1, elevationRange.Item2);
        }
    }

    public struct ClimbAnimationDescription
    {
        //Some animations (like Hoist1) have a set duration regardless of elevation. Others (like ClimbUp), however, require a more complex formula.
        //Those animations have set 'start' and 'end' animations that do some of the movement, but the rest of it is done in a loop.
        //These three variables should handle all cases. See GetClimbTime for how they actually get applied in a formula.
        public float ClimbTimeFlat;
        public int ClimbTileElevationOffset;
        public float ClimbTimePerElevationUnit;

        public float DistanceFromCliffStart;
        public float DistanceFromCliffEnd;

        public float GetClimbTime(int elevationDiff)
        {
            return ClimbTimeFlat + ClimbTimePerElevationUnit * (Mathf.Abs(elevationDiff) - Mathf.Abs(ClimbTileElevationOffset));
        }
    }

    //These values are duplicated in player_climb.rs
    private static ClimbActionDescription[] ClimbActionDescriptions = new ClimbActionDescription[]
    {
        new ClimbActionDescription(ClimbType.Hoist1,    (5, 7)),
        new ClimbActionDescription(ClimbType.Hoist2,    (8, 10)),
        new ClimbActionDescription(ClimbType.ClimbUp,   (11, int.MaxValue)),

        new ClimbActionDescription(ClimbType.Down1,     (-5, -7)),
        new ClimbActionDescription(ClimbType.Down2,     (-8, -10)),
        new ClimbActionDescription(ClimbType.ClimbDown, (-11, int.MinValue)),
    };

    //These values are duplicated in player_climb.rs
    private static Dictionary<ClimbType, ClimbAnimationDescription> ClimbAnimationDescriptions = new Dictionary<ClimbType, ClimbAnimationDescription>()
    {
        { ClimbType.Hoist1,    new ClimbAnimationDescription() { ClimbTimeFlat = 18f / 24f, DistanceFromCliffStart = 3.7f, DistanceFromCliffEnd = 7.5f - 3.7f } },
        { ClimbType.Hoist2,    new ClimbAnimationDescription() { ClimbTimeFlat = 18f / 24f, DistanceFromCliffStart = 3.7f, DistanceFromCliffEnd = 6.5f - 3.7f } },
        { ClimbType.ClimbUp,   new ClimbAnimationDescription()
            {
                ClimbTimeFlat = 24f / 24f, //Start + end animation durations
                ClimbTileElevationOffset = 7, //Start + end animation vertical move
                ClimbTimePerElevationUnit = 26f / 24f / 4.5f, //Loop animation moves player 4.5 units over 26 frames
                DistanceFromCliffStart = 1.72f,
                DistanceFromCliffEnd = 2.45f
            }
        },

        { ClimbType.Down1,     new ClimbAnimationDescription() { ClimbTimeFlat = 18f / 24f, DistanceFromCliffStart = 1.45f, DistanceFromCliffEnd = 6.54f - 1.45f } },
        { ClimbType.Down2,     new ClimbAnimationDescription() { ClimbTimeFlat = 18f / 24f, DistanceFromCliffStart = 1.45f, DistanceFromCliffEnd = 8f - 1.45f } },
        { ClimbType.Down1Swim, new ClimbAnimationDescription() { ClimbTimeFlat = MoveAnimator.DOWN1_SWIM_DURATION, DistanceFromCliffStart = 0.6f, DistanceFromCliffEnd = 8.8f } },
        { ClimbType.ClimbDown, new ClimbAnimationDescription()
            {
                ClimbTimeFlat = 26f / 24f, //Start + end animation durations
                ClimbTileElevationOffset = 7, //Start + end animation vertical move
                ClimbTimePerElevationUnit = 26f / 24f / 4.5f, //Loop animation moves player 4.5 units over 26 frames
                DistanceFromCliffStart = 2.4f,
                DistanceFromCliffEnd = 3.93f
            }
        },
    };

    public static ClimbActionDescription? GetClimbDescriptorForElevationDiff(int elevationDiff)
    {
        var iter = ClimbActionDescriptions.Where(a => elevationDiff >= a.MinElevationDiff && elevationDiff <= a.MaxElevationDiff);
#if UNITY_EDITOR
        var count = iter.Count(); //Yes, this will end up iterating twice, but it's editor-only sanity check on an array of 6 elements, so it shouldn't matter much
        if (count > 2)
        {
            Debug.LogError($"Following climbs have overlapping elevation ranges: {iter.Aggregate("", (a, b) => a + ", " + b.Type)}");
        }
#endif

        return iter.FirstOrDefault();
    }

    public static bool ShouldClimb(int elevationDiff)
    {
        return elevationDiff >= WorldPathFinder.ClimbUpElevationDiff ||
               elevationDiff <= WorldPathFinder.ClimbDownElevationDiff;
    }

    public static int GetStaminaCost(int elevationDiff)
    {
        return SpacetimeService.conn.Db.ClimbRequirementDesc.Iter()
            .Where(a => elevationDiff >= a.MinElevation && elevationDiff <= a.MaxElevation)
            .Select(a => a.StaminaCost)
            .DefaultIfEmpty(-1)
            .First();
    }

    public static float GetMinClimbProficiency(int elevationDiff)
    {
        return SpacetimeService.conn.Db.ClimbRequirementDesc.Iter()
            .Where(a => elevationDiff >= a.MinElevation && elevationDiff <= a.MaxElevation)
            .Select(a => a.MinClimbProficiency)
            .DefaultIfEmpty(-1f)
            .First();
    }

    public static void GetClimbingFloatTiles(LargeHexTile climbStartTile, LargeHexTile climbEndTile, int elevationDiff,
        out FloatHexTile climbStart, out FloatHexTile climbEnd, out ClimbType climbType)
    {
        var curPos2 = climbStartTile.ToCenterPosition2();
        var targetPos2 = climbEndTile.ToCenterPosition2();
        var climbMidpoint2 = (targetPos2 + curPos2) / 2;

        var actionSettings = GetClimbDescriptorForElevationDiff(elevationDiff).Value;
        var actionType = actionSettings.Type;
        if ((actionType == ClimbType.Down1 || actionType == ClimbType.Down2) && TerrainChunks.ShouldSwimOnTile(climbEndTile))
        {
            actionType = ClimbType.Down1Swim;
        }
        var animationSettings = ClimbAnimationDescriptions[actionType];

        float distanceFromCliffStart = animationSettings.DistanceFromCliffStart;
        float distanceFromCliffEnd = animationSettings.DistanceFromCliffEnd;
        //Temp hack until animation gets updated
        if (actionType == ClimbType.ClimbUp && TerrainChunks.GetWaterDepthInt(climbStartTile) >= Player.MIN_SWIM_DEPTH)
        {
            distanceFromCliffStart += 0.2f;
        }

        var targetDir = (targetPos2 - curPos2).normalized;
        var offsetStart = -targetDir * distanceFromCliffStart;
        var offsetEnd = targetDir * distanceFromCliffEnd;

        climbStart = FloatHexTile.FromPosition(climbMidpoint2 + offsetStart, climbStartTile.Dimension);
        climbEnd = FloatHexTile.FromPosition(climbMidpoint2 + offsetEnd, climbStartTile.Dimension);
        climbType = actionType;
    }
}