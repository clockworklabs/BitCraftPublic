using System;
using System.Collections.Generic;

namespace BitCraft
{
    [Serializable]
    public class GWM_EmpireCluster
    {
        public ulong EmpireId;

        public int X_Start;
        public int Z_Start;

        public int X_End;
        public int Z_End;

        public float FontSize;
        public float FontSpacing;

        public List<GWM_Vector2> PathPoints;

        public GWM_EmpireCluster(ulong empireId, OffsetCoordinates start, OffsetCoordinates end, float fontSize,
            float fontSpacing, List<GWM_Vector2> points) : this(empireId, start.X, start.Z, end.X, end.Z, fontSize, fontSpacing, points)
        {
        }

        public GWM_EmpireCluster(ulong empireId, int startX, int startZ, int endX, int endZ, float fontSize,
            float fontSpacing, List<GWM_Vector2> points)
        {
            EmpireId = empireId;

            X_Start = startX;
            Z_Start = startZ;

            X_End = endX;
            Z_End = endZ;

            FontSize = fontSize;
            FontSpacing = fontSpacing;

            PathPoints = points;
        }
    }
}