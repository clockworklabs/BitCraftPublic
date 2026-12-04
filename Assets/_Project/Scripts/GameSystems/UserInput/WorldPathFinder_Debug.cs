using System.Collections.Generic;
using System.Linq;
using BitCraft;
using BitCraft.Spacetime;
using UnityEngine;

public static partial class WorldPathFinder
{
    private static PathfindingInput LastInput;
    struct PathfindingInput
    {
        public FloatHexTile StartTile;
        public FloatHexTile TargetTile;
        public PathfindingDesc Settings;
        public bool CheckLightCache;
        public float MaxCliffHeight;
        public int MaxNodes;
        public float DistanceFromTarget;
        public HashSet<SmallHexTile> AllTargetTiles;
    }

    private static PathfindingOutput LastOutput;
    struct PathfindingOutput
    {
        //public PathfindingResult Result;
        public PathFinder<FloatHexTile>.PathFinderState FloatTileState;
        public Dictionary<FloatHexTile, PathFinder<FloatHexTile>.Node> AStarNodes;
        public List<FloatHexTile> PathOnGrid;
        public FloatHexTile ThetaStarTarget;
        public List<FloatHexTile> PathThetaStar;
        public List<PathfindingResult.PathNode> ClimbPath;
        public List<PathfindingResult.PathNode> SmoothPath;
        public List<PathfindingResult.PathNode> PavementPath;
        public List<PathfindingResult.PathNode> SlicedPath;
    }

    private static bool _PdbgEnabled = true;
    public static bool PdbgEnabled
    {
        get => _PdbgEnabled;
        set
        {
            _PdbgEnabled = value;
            if (value)
            {
                PdbgDraw();
            }
        }
    }

    public static bool DrawStartToTarget = true;
    public static bool DrawPathfindingBoundary;
    public static bool DrawState = true;

    public static bool DrawOnGridPath = true;
    public static bool DrawOffGridPath;
    public static bool DrawClimbPath;
    public static bool DrawSmoothPath;
    public static bool DrawPavementPath;
    public static bool DrawSlicedPath = true;



    public static void PdbgDraw()
    {
        if (!_PdbgEnabled) { return; }

        if (DrawStartToTarget)
        {
            Dbg.DrawLine(LastInput.StartTile.ToCenterPositionVector2(), LastInput.TargetTile.ToCenterPositionVector2(), Color.gray);
        }

        if (DrawPathfindingBoundary)
        {
            DbgDrawTileRange();
        }

        if (DrawState)
        {
            var state = LastOutput.FloatTileState;
            foreach (var node in state.ClosedDict)
            {
                Dbg.DrawLine(node.Key.ToCenterPositionVector2(), node.Value.ParentCoord.ToCenterPositionVector2(), Color.blue);
            }
            foreach (var node in state.OpenDict.Where(n => !state.ClosedDict.ContainsKey(n.Key)))
            {
                Dbg.DrawLine(node.Key.ToCenterPositionVector2(), node.Value.ParentCoord.ToCenterPositionVector2(), Color.yellow);
            }
        }

        if (DrawOnGridPath && LastOutput.PathOnGrid != null)
        {
            Dbg.DrawPath(LastOutput.PathOnGrid);
        }

        if (DrawOffGridPath && LastOutput.PathThetaStar != null)
        {
            Dbg.DrawPath(LastOutput.PathThetaStar, Color.red);
        }

        if (DrawClimbPath && LastOutput.ClimbPath != null)
        {
            Dbg.DrawPath(LastOutput.ClimbPath);
        }

        if (DrawSmoothPath && LastOutput.SmoothPath != null)
        {
            Dbg.DrawPath(LastOutput.SmoothPath);
        }

        if (DrawPavementPath && LastOutput.PavementPath != null)
        {
            Dbg.DrawPath(LastOutput.PavementPath);
        }

        if (DrawSlicedPath && LastOutput.SlicedPath != null)
        {
            Dbg.DrawPath(LastOutput.SlicedPath, Color.blue);
        }
    }

    private static void DbgDrawTileRange()
    {
        var back = StartPosition - (TargetVector.normalized * TargetDistance * MAX_DISTANCE_MULTIPLIER_REVERSE);
        var forward = TargetPosition + (TargetVector.normalized * TargetDistance * MAX_DISTANCE_MULTIPLIER_FORWARD);
        var side = new Vector2(TargetVector.y, -TargetVector.x).normalized * TargetDistance * MAX_DISTANCE_MULTIPLIER_SIDE;
        Dbg.DrawLine(back, StartPosition + side, Color.gray);
        Dbg.DrawLine(back, StartPosition - side, Color.gray);
        Dbg.DrawLine(forward, TargetPosition + side, Color.gray);
        Dbg.DrawLine(forward, TargetPosition - side, Color.gray);
        Dbg.DrawLine(TargetPosition + side, StartPosition + side, Color.gray);
        Dbg.DrawLine(TargetPosition - side, StartPosition - side, Color.gray);
    }
}