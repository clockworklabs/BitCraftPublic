using System;
using System.Collections.Generic;
using BitCraft.Global;
using BitCraft.UI.Randy.WorldSpace.Views.WorldMap;
using Unity.Mathematics;
using UnityEngine;

namespace BitCraft
{
    [Serializable]
    public class EmpireClusterLabel
    {
        public GWM_EmpireCluster Cluster;

        public int PrimaryColorId;
        public int SecondaryColorId;
        public float Rotation;
        public string EmpireName;
        public SmallHexTile Position;
        public float TextStrokeWidth;
        public float FontSize;
        public float FontSpacing;

        public List<GWM_Vector2> PathPoints;
        public List<EmpireWorldLabelPathPoint> CharacterPoints;

        public EmpireClusterLabel(GWM_EmpireCluster cluster, EmpireState empireState, float textStrokeWidth,
            float fontSize, float fontSpacing, List<GWM_Vector2> pathPoints, List<EmpireWorldLabelPathPoint> characterPoints)
        {
            Cluster = cluster;

            EmpireName = empireState.Name;
            TextStrokeWidth = textStrokeWidth;
            FontSize = fontSize;
            FontSpacing = fontSpacing;

            var emblem = empireState.Emblem;
            PrimaryColorId = emblem.Color1Id;
            SecondaryColorId = emblem.Color2Id;

            //POSITION
            var pos1 = new int2(cluster.X_Start, cluster.Z_Start);
            var pos2 = new int2(cluster.X_End, cluster.Z_End);

            var posMid = new int2((int)math.lerp(pos1.x, pos2.x, 0.5f), (int)math.lerp(pos1.y, pos2.y, 0.5f));

            Position = LargeHexTile.FromOffsetCoordinates(posMid.x, posMid.y, Dimensions.CurrentDimensionId).CenterTile;

            //ROTATION
            var delta = pos2 - pos1;
            var angle = math.atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            if (angle < 0f) angle += 360f;

            Rotation = angle;
            PathPoints = pathPoints;
            CharacterPoints = characterPoints;
        }
    }
}