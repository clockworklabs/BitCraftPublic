using BitCraft.Spacetime;
using UnityEditor;
using UnityEngine;
using System;
using System.Linq;

namespace BitCraft.Cheats
{
    public class WarpTab : CheatTab
    {
        private Vector2Int CoordinatesLarge { get; set; }
        private Vector2Int CoordinatesSmall { get; set; }
        private Vector2 CoordinatesFloat { get; set; }

        public override void OnPlayMode(bool playMode) { }

        protected override void RenderHeader() { }

        protected override void RenderCheatArea(ulong playerId, bool isInteractable)
        {
            GUILayout.Label("LargeHexTile (default)");
            CoordinatesLarge = EditorGUILayout.Vector2IntField(GUIContent.none, CoordinatesLarge);

            GUI.enabled = isInteractable;
            if (GUILayout.Button("Cheat"))
            {
                SpacetimeService.conn.Reducers.CheatWarp(new CheatWarpRequest() { OwnerEntityId = playerId, Location = new OffsetCoordinatesLargeMessage() { X = CoordinatesLarge.x, Z = CoordinatesLarge.y, Dimension = 1 } });
            }
            GUI.enabled = true;

            GUILayout.Space(8);

            GUILayout.Label("SmallHexTile");
            CoordinatesSmall = EditorGUILayout.Vector2IntField(GUIContent.none, CoordinatesSmall);

            GUI.enabled = isInteractable;
            if (GUILayout.Button("Cheat"))
            {
                var coordinatesSmall = SmallHexTile.FromOffsetCoordinates(CoordinatesSmall.x, CoordinatesSmall.y, 1);
                var oc = ((FloatHexTile)coordinatesSmall).ToFloatOffsetCoordinates();
                SpacetimeService.conn.Reducers.CheatTeleportFloat(new CheatTeleportFloatRequest() { PlayerEntityId = playerId, Destination = oc });
            }
            GUI.enabled = true;

            GUILayout.Space(8);

            GUILayout.Label("FloatHexTile");
            CoordinatesFloat = EditorGUILayout.Vector2Field(GUIContent.none, CoordinatesFloat);
            string raw = EditorGUILayout.DelayedTextField("Raw", "");
            if (raw != "")
            {
                int ind = raw.IndexOf('(');
                if (ind > -1)
                {
                    raw = raw.Substring(ind + 1, raw.LastIndexOf(')') - ind - 1);
                }
                var components = raw.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(a =>
                {
                    a = a.Trim();
                    if (a.EndsWith('f'))
                    {
                        a = a.Substring(0, a.Length - 1);
                    }
                    return float.Parse(a);
                }).ToList();
                CoordinatesFloat = new Vector2(components[0], components[1]);
            }

            GUI.enabled = isInteractable;
            if (GUILayout.Button("Cheat"))
            {
                var targetCoord = CoordinatesFloat;
                if (targetCoord.x % 1 != 0 || targetCoord.y % 1 != 0)
                {
                    //Cheat works with OffsetCoordinates (int). If input coordinates are float we need to convert them
                    targetCoord *= FloatHexTile.FLOAT_COORD_PRECISION_MUL;
                }
                var fc = new FloatHexTile((int)targetCoord.x, (int)targetCoord.y, Dimensions.CurrentDimensionId);
                var oc = fc.ToFloatOffsetCoordinates();
                SpacetimeService.conn.Reducers.CheatTeleportFloat(new CheatTeleportFloatRequest() { PlayerEntityId = playerId, Destination = oc });
            }
            GUI.enabled = true;
        }
    }
}