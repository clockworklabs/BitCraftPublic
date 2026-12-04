using UnityEngine;
using BitCraft.Spacetime;

namespace BitCraft
{
    public static class HexDirectionExtensions
    {
        public static HexDirection[] Pointy =
        {
            HexDirection.Ene,
            HexDirection.Ese,
            HexDirection.S,
            HexDirection.Wsw,
            HexDirection.Wnw,
            HexDirection.N
        };

        public static readonly HexDirection[] Flat =
        {
            HexDirection.Ne,
            HexDirection.E,
            HexDirection.Se,
            HexDirection.Sw,
            HexDirection.W,
            HexDirection.Nw
        };

        public static readonly HexDirection[] All =
        {
            HexDirection.Ne,
            HexDirection.Ene,
            HexDirection.E,
            HexDirection.Ese,
            HexDirection.Se,
            HexDirection.S,
            HexDirection.Sw,
            HexDirection.Wsw,
            HexDirection.W,
            HexDirection.Wnw,
            HexDirection.Nw,
            HexDirection.N
        };

        public static HexDirection Opposite(this HexDirection direction)
        {
            return (int)direction < 6 ? direction + 6 : direction - 6;
        }

        public static Vector3 Forward(this HexDirection direction)
        {
            var forward = Vector3.forward;
            var up = Vector3.up;
            return Quaternion.AngleAxis((int)direction * 30 + 30, up) * forward;
        }

        // 0 -> (0, 30, 0) -> 0
        // 1 -> (0, 60, 0) -> 1
        // 2 -> (0, 90, 0) -> 2
        // 3 -> (0, 120, 0) -> 2
        // 4 -> (0, 150, 0) -> 2
        // 6 -> (0, 210, 0)
        // 8 -> (0, 270, 0)
        // 10 -> (0, 330, 0)
        public static Quaternion ToQuaternion(this HexDirection direction)
        {
            return Quaternion.Euler(0, 30 * (int)direction + 30, 0);
        }

        public static Vector3 ToEulerForTiles(this HexDirection direction)
        {
            // return new Vector3(0, 30 * (int) direction + 30, 0);
            return new Vector3(0, 30 * (int)direction, 0);
            // return new Vector3(0, 30 * ((int) direction.NextFlat().PreviousFlat()) + 30, 0);
        }

        public static HexDirection FromEulerForTiles(Vector3 eulerRotation)
        {
            int intValue = ((int)eulerRotation.y) / 30;
            intValue = intValue % 12;

            return (HexDirection)intValue;
        }

        public static Vector3 ToEulerForForward(this HexDirection direction, int offset = 30)
        {
            return new Vector3(0, 30 * (int)direction + offset, 0);
            // return new Vector3(0, 30 * ((int) direction.NextFlat().PreviousFlat()) + 30, 0);
        }

        public static HexDirection FromEulerForForward(Vector3 eulerRotation)
        {
            int intValue = ((int)eulerRotation.y - 30) / 30;
            intValue = intValue % 12;

            return (HexDirection)intValue;
        }

        public static string ToDisplayString(this HexDirection direction)
        {
            switch (direction)
            {
                case HexDirection.Ne:
                    return "North East";
                case HexDirection.Ene:
                    return "East North East";
                case HexDirection.E:
                    return "East";
                case HexDirection.Ese:
                    return "East South East";
                case HexDirection.Se:
                    return "South East";
                case HexDirection.S:
                    return "South";
                case HexDirection.Sw:
                    return "South West";
                case HexDirection.Wsw:
                    return "West South West";
                case HexDirection.W:
                    return "West";
                case HexDirection.Wnw:
                    return "West North West";
                case HexDirection.Nw:
                    return "North West";
                case HexDirection.N:
                    return "North";
                default:
                    return "";
            }
        }

        public static HexDirection Previous(this HexDirection direction, int steps = 1)
        {
            return (HexDirection)((((int)direction - steps) % 12 + 12) % 12);
        }

        public static HexDirection Next(this HexDirection direction, int steps = 1)
        {
            return (HexDirection)(((int)direction + steps) % 12);
        }

        public static HexDirection PreviousFlat(this HexDirection direction, int steps = 1)
        {
            var flatSpace = (int)direction >> 1;
            var d = ((flatSpace - steps) % 6 + 6) % 6;

            return (HexDirection)(d << 1);
        }

        public static HexDirection NextFlat(this HexDirection direction, int steps = 1)
        {
            var flatSpace = (int)direction >> 1;
            var d = (flatSpace + steps) % 6;

            return (HexDirection)(d << 1);
        }

        public static bool IsPointy(this HexDirection direction)
        {
            return (int)direction % 2 == 1;
        }

        public static HexDirection DirectionOfPoint(Vector3 source, Vector3 target)
        {
            var offset = target - source;
            var angle = Vector2.SignedAngle(Vector2.right, new Vector3(offset.x, offset.z));
            if (angle > -30 && angle <= 30)
            {
                return HexDirection.E;
            }

            if (angle > 30 && angle <= 90)
            {
                return HexDirection.Ne;
            }

            if (angle > 90 && angle <= 150)
            {
                return HexDirection.Nw;
            }

            if (angle > 150 || angle < -150)
            {
                return HexDirection.W;
            }

            if (angle > -150 && angle <= -90)
            {
                return HexDirection.Sw;
            }

            return HexDirection.Se;
        }
    }
}