using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public readonly struct Trapezoid
    {
        public readonly Vector2 topLeft;
        public readonly Vector2 topRight;
        public readonly Vector2 bottomRight;
        public readonly Vector2 bottomLeft;

        private readonly Vector2 a;
        private readonly Vector2 b;
        private readonly Vector2 c;
        private readonly Vector2 d;

        public Trapezoid(Vector2 tl, Vector2 tr, Vector2 br, Vector2 bl)
        {
            topLeft = tl;
            topRight = tr;
            bottomRight = br;
            bottomLeft = bl;

            a = tr - tl;
            b = br - tr;
            c = bl - br;
            d = tl - bl;
        }

        // This is a simplified solution knowing that the trapezoid is always oriented in a clockwise fashion
        public bool Contains(Vector2 point)
        {
            var sideA = GetSide(point, topLeft, a);
            if (sideA < 0) return false;

            var sideB = GetSide(point, topRight, b);
            if (sideB < 0) return false;

            var sideC = GetSide(point, bottomRight, c);
            if (sideC < 0) return false;

            var sideD = GetSide(point, bottomLeft, d);
            return sideD > 0;
        }

        private static int GetSide(Vector2 point, Vector2 corner, Vector2 segment)
        {
            var toCorner = point - corner;

            var c = segment.x * toCorner.y - segment.y * toCorner.x;

            return c <= 0 || Mathf.Approximately(c, 0) ? 1 : -1;
        }

        public static bool operator ==(Trapezoid lhs, Trapezoid rhs) => lhs.topLeft == rhs.topLeft &&
                                                                        lhs.topRight == rhs.topRight &&
                                                                        lhs.bottomRight == rhs.bottomRight &&
                                                                        lhs.bottomLeft == rhs.bottomLeft;
        public static bool operator !=(Trapezoid lhs, Trapezoid rhs) => !(lhs == rhs);

        public override string ToString() => $"{topLeft} - {topRight} - {bottomRight} - {bottomLeft}";
    }
}