using UnityEditor;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft;

public static class HexCenterEditor
{
    [MenuItem("CONTEXT/Transform/Center to Nearest Hexagon")]
    public static void SaveMeshInPlace(MenuCommand menuCommand)
    {
        var t = menuCommand.context as Transform;
        t.position = HexCoordinates.FromPosition(t.position, 0, true).ToCenterPosition(true);
    }
}