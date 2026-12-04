#region Assembly UnityEngine.CoreModule, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null
// location unknown
// Decompiled with ICSharpCode.Decompiler 8.1.1.7464
#endregion

using System.Runtime.CompilerServices;

namespace WorldMapClient.Source.Lib.Utils;

public struct Vector3Int
{
    public int x;
    public int y;
    public int z;
    public Vector3Int(int _x, int _y, int _z)
    {
        x = _x;
        y = _y;
        z = _z;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(Vector3Int a, Vector3Int b)
    {
        return a.x == b.x && a.y == b.y && a.z == b.z;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(Vector3Int a, Vector3Int b)
    {
        return a.x != b.x || a.y != b.y || a.z != b.z;
    }

    public override bool Equals(object obj)
    {
        if (obj == null || GetType() != obj.GetType())
        {
            return false;
        }

        Vector3Int other = (Vector3Int)obj;
        return this == other;
    }

    public override int GetHashCode()
    {
        return (x, y, z).GetHashCode();
    }
}

//
// Summary:
//     Representation of 3D vectors and points.
public struct Vector3 : IEquatable<Vector3>
{
    public const double kEpsilon = 1E-05f;

    public const double kEpsilonNormalSqrt = 1E-15f;

    //
    // Summary:
    //     X component of the vector.
    public double x;

    //
    // Summary:
    //     Y component of the vector.
    public double y;

    //
    // Summary:
    //     Z component of the vector.
    public double z;

    private static readonly Vector3 zeroVector = new Vector3(0f, 0f, 0f);

    private static readonly Vector3 oneVector = new Vector3(1f, 1f, 1f);

    private static readonly Vector3 upVector = new Vector3(0f, 1f, 0f);

    private static readonly Vector3 downVector = new Vector3(0f, -1f, 0f);

    private static readonly Vector3 leftVector = new Vector3(-1f, 0f, 0f);

    private static readonly Vector3 rightVector = new Vector3(1f, 0f, 0f);

    private static readonly Vector3 forwardVector = new Vector3(0f, 0f, 1f);

    private static readonly Vector3 backVector = new Vector3(0f, 0f, -1f);

    private static readonly Vector3 positiveInfinityVector = new Vector3(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity);

    private static readonly Vector3 negativeInfinityVector = new Vector3(double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity);

    public double this[int index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return index switch
            {
                0 => x,
                1 => y,
                2 => z,
                _ => throw new IndexOutOfRangeException("Invalid Vector3 index!"),
            };
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set
        {
            switch (index)
            {
                case 0:
                    x = value;
                    break;
                case 1:
                    y = value;
                    break;
                case 2:
                    z = value;
                    break;
                default:
                    throw new IndexOutOfRangeException("Invalid Vector3 index!");
            }
        }
    }

    //
    // Summary:
    //     Returns a normalized vector based on the current vector. The normalized vector
    //     has a magnitude of 1 and is in the same direction as the current vector. Returns
    //     a zero vector If the current vector is too small to be normalized.
    public Vector3 normalized
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return Normalize(this);
        }
    }

    //
    // Summary:
    //     Returns the length of this vector (Read Only).
    public double magnitude
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return (double)Math.Sqrt(x * x + y * y + z * z);
        }
    }

    //
    // Summary:
    //     Returns the squared length of this vector (Read Only).
    public double sqrMagnitude
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return x * x + y * y + z * z;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector3(0, 0, 0).
    public static Vector3 zero
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return zeroVector;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector3(1, 1, 1).
    public static Vector3 one
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return oneVector;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector3(0, 0, 1).
    public static Vector3 forward
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return forwardVector;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector3(0, 0, -1).
    public static Vector3 back
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return backVector;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector3(0, 1, 0).
    public static Vector3 up
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return upVector;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector3(0, -1, 0).
    public static Vector3 down
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return downVector;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector3(-1, 0, 0).
    public static Vector3 left
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return leftVector;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector3(1, 0, 0).
    public static Vector3 right
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return rightVector;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector3(double.PositiveInfinity, double.PositiveInfinity,
    //     double.PositiveInfinity).
    public static Vector3 positiveInfinity
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return positiveInfinityVector;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector3(double.NegativeInfinity, double.NegativeInfinity,
    //     double.NegativeInfinity).
    public static Vector3 negativeInfinity
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return negativeInfinityVector;
        }
    }

    [Obsolete("Use Vector3.forward instead.")]
    public static Vector3 fwd => new Vector3(0f, 0f, 1f);

    //
    // Summary:
    //     Spherically interpolates between two vectors.
    //
    // Parameters:
    //   a:
    //
    //   b:
    //
    //   t:
    public static Vector3 Slerp(Vector3 a, Vector3 b, double t)
    {
        Slerp_Injected(ref a, ref b, t, out var ret);
        return ret;
    }

    //
    // Summary:
    //     Spherically interpolates between two vectors.
    //
    // Parameters:
    //   a:
    //
    //   b:
    //
    //   t:
    public static Vector3 SlerpUnclamped(Vector3 a, Vector3 b, double t)
    {
        SlerpUnclamped_Injected(ref a, ref b, t, out var ret);
        return ret;
    }

    [MethodImpl(MethodImplOptions.InternalCall)]
    private static extern void OrthoNormalize2(ref Vector3 a, ref Vector3 b);

    public static void OrthoNormalize(ref Vector3 normal, ref Vector3 tangent)
    {
        OrthoNormalize2(ref normal, ref tangent);
    }

    [MethodImpl(MethodImplOptions.InternalCall)]
    private static extern void OrthoNormalize3(ref Vector3 a, ref Vector3 b, ref Vector3 c);

    public static void OrthoNormalize(ref Vector3 normal, ref Vector3 tangent, ref Vector3 binormal)
    {
        OrthoNormalize3(ref normal, ref tangent, ref binormal);
    }

    //
    // Summary:
    //     Rotates a vector current towards target.
    //
    // Parameters:
    //   current:
    //     The vector being managed.
    //
    //   target:
    //     The vector.
    //
    //   maxRadiansDelta:
    //     The maximum angle in radians allowed for this rotation.
    //
    //   maxMagnitudeDelta:
    //     The maximum allowed change in vector magnitude for this rotation.
    //
    // Returns:
    //     The location that RotateTowards generates.
    public static Vector3 RotateTowards(Vector3 current, Vector3 target, double maxRadiansDelta, double maxMagnitudeDelta)
    {
        RotateTowards_Injected(ref current, ref target, maxRadiansDelta, maxMagnitudeDelta, out var ret);
        return ret;
    }

    //
    // Summary:
    //     Linearly interpolates between two points.
    //
    // Parameters:
    //   a:
    //     Start value, returned when t = 0.
    //
    //   b:
    //     End value, returned when t = 1.
    //
    //   t:
    //     Value used to interpolate between a and b.
    //
    // Returns:
    //     Interpolated value, equals to a + (b - a) * t.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 Lerp(Vector3 a, Vector3 b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        return new Vector3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
    }

    //
    // Summary:
    //     Linearly interpolates between two vectors.
    //
    // Parameters:
    //   a:
    //
    //   b:
    //
    //   t:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, double t)
    {
        return new Vector3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
    }

    //
    // Summary:
    //     Calculate a position between the points specified by current and target, moving
    //     no farther than the distance specified by maxDistanceDelta.
    //
    // Parameters:
    //   current:
    //     The position to move from.
    //
    //   target:
    //     The position to move towards.
    //
    //   maxDistanceDelta:
    //     Distance to move current per call.
    //
    // Returns:
    //     The new position.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 MoveTowards(Vector3 current, Vector3 target, double maxDistanceDelta)
    {
        double num = target.x - current.x;
        double num2 = target.y - current.y;
        double num3 = target.z - current.z;
        double num4 = num * num + num2 * num2 + num3 * num3;
        if (num4 == 0f || (maxDistanceDelta >= 0f && num4 <= maxDistanceDelta * maxDistanceDelta))
        {
            return target;
        }

        double num5 = Math.Sqrt(num4);
        return new Vector3(current.x + num / num5 * maxDistanceDelta, current.y + num2 / num5 * maxDistanceDelta, current.z + num3 / num5 * maxDistanceDelta);
    }

    /*
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 SmoothDamp(Vector3 current, Vector3 target, ref Vector3 currentVelocity, double smoothTime, double maxSpeed)
    {
        double deltaTime = Time.deltaTime;
        return SmoothDamp(current, target, ref currentVelocity, smoothTime, maxSpeed, deltaTime);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 SmoothDamp(Vector3 current, Vector3 target, ref Vector3 currentVelocity, double smoothTime)
    {
        double deltaTime = Time.deltaTime;
        double maxSpeed = double.PositiveInfinity;
        return SmoothDamp(current, target, ref currentVelocity, smoothTime, maxSpeed, deltaTime);
    }
    */

    public static Vector3 SmoothDamp(Vector3 current, Vector3 target, ref Vector3 currentVelocity, double smoothTime, double maxSpeed, double deltaTime)
    {
        double num = 0f;
        double num2 = 0f;
        double num3 = 0f;
        smoothTime = Math.Max(0.0001f, smoothTime);
        double num4 = 2f / smoothTime;
        double num5 = num4 * deltaTime;
        double num6 = 1f / (1f + num5 + 0.48f * num5 * num5 + 0.235f * num5 * num5 * num5);
        double num7 = current.x - target.x;
        double num8 = current.y - target.y;
        double num9 = current.z - target.z;
        Vector3 vector = target;
        double num10 = maxSpeed * smoothTime;
        double num11 = num10 * num10;
        double num12 = num7 * num7 + num8 * num8 + num9 * num9;
        if (num12 > num11)
        {
            double num13 = Math.Sqrt(num12);
            num7 = num7 / num13 * num10;
            num8 = num8 / num13 * num10;
            num9 = num9 / num13 * num10;
        }

        target.x = current.x - num7;
        target.y = current.y - num8;
        target.z = current.z - num9;
        double num14 = (currentVelocity.x + num4 * num7) * deltaTime;
        double num15 = (currentVelocity.y + num4 * num8) * deltaTime;
        double num16 = (currentVelocity.z + num4 * num9) * deltaTime;
        currentVelocity.x = (currentVelocity.x - num4 * num14) * num6;
        currentVelocity.y = (currentVelocity.y - num4 * num15) * num6;
        currentVelocity.z = (currentVelocity.z - num4 * num16) * num6;
        num = target.x + (num7 + num14) * num6;
        num2 = target.y + (num8 + num15) * num6;
        num3 = target.z + (num9 + num16) * num6;
        double num17 = vector.x - current.x;
        double num18 = vector.y - current.y;
        double num19 = vector.z - current.z;
        double num20 = num - vector.x;
        double num21 = num2 - vector.y;
        double num22 = num3 - vector.z;
        if (num17 * num20 + num18 * num21 + num19 * num22 > 0f)
        {
            num = vector.x;
            num2 = vector.y;
            num3 = vector.z;
            currentVelocity.x = (num - vector.x) / deltaTime;
            currentVelocity.y = (num2 - vector.y) / deltaTime;
            currentVelocity.z = (num3 - vector.z) / deltaTime;
        }

        return new Vector3(num, num2, num3);
    }

    //
    // Summary:
    //     Creates a new vector with given x, y, z components.
    //
    // Parameters:
    //   x:
    //
    //   y:
    //
    //   z:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector3(double x, double y, double z)
    {
        this.x = x;
        this.y = y;
        this.z = z;
    }

    //
    // Summary:
    //     Creates a new vector with given x, y components and sets z to zero.
    //
    // Parameters:
    //   x:
    //
    //   y:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector3(double x, double y)
    {
        this.x = x;
        this.y = y;
        z = 0f;
    }

    //
    // Summary:
    //     Set x, y and z components of an existing Vector3.
    //
    // Parameters:
    //   newX:
    //
    //   newY:
    //
    //   newZ:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Set(double newX, double newY, double newZ)
    {
        x = newX;
        y = newY;
        z = newZ;
    }

    //
    // Summary:
    //     Multiplies two vectors component-wise.
    //
    // Parameters:
    //   a:
    //
    //   b:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 Scale(Vector3 a, Vector3 b)
    {
        return new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
    }

    //
    // Summary:
    //     Multiplies every component of this vector by the same component of scale.
    //
    // Parameters:
    //   scale:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Scale(Vector3 scale)
    {
        x *= scale.x;
        y *= scale.y;
        z *= scale.z;
    }

    //
    // Summary:
    //     Cross Product of two vectors.
    //
    // Parameters:
    //   lhs:
    //
    //   rhs:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 Cross(Vector3 lhs, Vector3 rhs)
    {
        return new Vector3(lhs.y * rhs.z - lhs.z * rhs.y, lhs.z * rhs.x - lhs.x * rhs.z, lhs.x * rhs.y - lhs.y * rhs.x);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override int GetHashCode()
    {
        return x.GetHashCode() ^ (y.GetHashCode() << 2) ^ (z.GetHashCode() >> 2);
    }

    //
    // Summary:
    //     Returns true if the given vector is exactly equal to this vector.
    //
    // Parameters:
    //   other:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Equals(object other)
    {
        if (!(other is Vector3))
        {
            return false;
        }

        return Equals((Vector3)other);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(Vector3 other)
    {
        return x == other.x && y == other.y && z == other.z;
    }

    //
    // Summary:
    //     Reflects a vector off the plane defined by a normal.
    //
    // Parameters:
    //   inDirection:
    //     The direction vector towards the plane.
    //
    //   inNormal:
    //     The normal vector that defines the plane.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 Reflect(Vector3 inDirection, Vector3 inNormal)
    {
        double num = -2f * Dot(inNormal, inDirection);
        return new Vector3(num * inNormal.x + inDirection.x, num * inNormal.y + inDirection.y, num * inNormal.z + inDirection.z);
    }

    //
    // Summary:
    //     Returns a normalized vector based on the given vector. The normalized vector
    //     has a magnitude of 1 and is in the same direction as the given vector. Returns
    //     a zero vector If the given vector is too small to be normalized.
    //
    // Parameters:
    //   value:
    //     The vector to be normalized.
    //
    // Returns:
    //     A new vector with the same direction as the original vector but with a magnitude
    //     of 1.0.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 Normalize(Vector3 value)
    {
        double num = Magnitude(value);
        if (num > 1E-05f)
        {
            return value / num;
        }

        return zero;
    }

    //
    // Summary:
    //     Makes this vector have a magnitude of 1.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Normalize()
    {
        double num = Magnitude(this);
        if (num > 1E-05f)
        {
            this /= num;
        }
        else
        {
            this = zero;
        }
    }

    //
    // Summary:
    //     Dot Product of two vectors.
    //
    // Parameters:
    //   lhs:
    //
    //   rhs:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Dot(Vector3 lhs, Vector3 rhs)
    {
        return lhs.x * rhs.x + lhs.y * rhs.y + lhs.z * rhs.z;
    }

    //
    // Summary:
    //     Projects a vector onto another vector.
    //
    // Parameters:
    //   vector:
    //
    //   onNormal:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 Project(Vector3 vector, Vector3 onNormal)
    {
        double num = Dot(onNormal, onNormal);
        if (num < kEpsilon)
        {
            return zero;
        }

        double num2 = Dot(vector, onNormal);
        return new Vector3(onNormal.x * num2 / num, onNormal.y * num2 / num, onNormal.z * num2 / num);
    }

    //
    // Summary:
    //     Projects a vector onto a plane.
    //
    // Parameters:
    //   vector:
    //     The vector to project on the plane.
    //
    //   planeNormal:
    //     The normal which defines the plane to project on.
    //
    // Returns:
    //     The orthogonal projection of vector on the plane.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 ProjectOnPlane(Vector3 vector, Vector3 planeNormal)
    {
        double num = Dot(planeNormal, planeNormal);
        if (num < kEpsilon)
        {
            return vector;
        }

        double num2 = Dot(vector, planeNormal);
        return new Vector3(vector.x - planeNormal.x * num2 / num, vector.y - planeNormal.y * num2 / num, vector.z - planeNormal.z * num2 / num);
    }

    //
    // Summary:
    //     Calculates the angle between two vectors.
    //
    // Parameters:
    //   from:
    //     The vector from which the angular difference is measured.
    //
    //   to:
    //     The vector to which the angular difference is measured.
    //
    // Returns:
    //     The angle in degrees between the two vectors.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Angle(Vector3 from, Vector3 to)
    {
        double num = (float)Math.Sqrt(from.sqrMagnitude * to.sqrMagnitude);
        if (num < 1E-15f)
        {
            return 0f;
        }

        double num2 = Math.Clamp(Dot(from, to) / num, -1f, 1f);
        return (double)Math.Acos(num2) * 57.29578f;
    }

    //
    // Summary:
    //     Calculates the signed angle between vectors from and to in relation to axis.
    //
    //
    // Parameters:
    //   from:
    //     The vector from which the angular difference is measured.
    //
    //   to:
    //     The vector to which the angular difference is measured.
    //
    //   axis:
    //     A vector around which the other vectors are rotated.
    //
    // Returns:
    //     Returns the signed angle between from and to in degrees.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SignedAngle(Vector3 from, Vector3 to, Vector3 axis)
    {
        double num = Angle(from, to);
        double num2 = from.y * to.z - from.z * to.y;
        double num3 = from.z * to.x - from.x * to.z;
        double num4 = from.x * to.y - from.y * to.x;
        double num5 = Math.Sign(axis.x * num2 + axis.y * num3 + axis.z * num4);
        return num * num5;
    }

    //
    // Summary:
    //     Returns the distance between a and b.
    //
    // Parameters:
    //   a:
    //
    //   b:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Distance(Vector3 a, Vector3 b)
    {
        double num = a.x - b.x;
        double num2 = a.y - b.y;
        double num3 = a.z - b.z;
        return (double)Math.Sqrt(num * num + num2 * num2 + num3 * num3);
    }

    //
    // Summary:
    //     Returns a copy of vector with its magnitude clamped to maxLength.
    //
    // Parameters:
    //   vector:
    //
    //   maxLength:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 ClampMagnitude(Vector3 vector, double maxLength)
    {
        double num = vector.sqrMagnitude;
        if (num > maxLength * maxLength)
        {
            double num2 = (float)Math.Sqrt(num);
            double num3 = vector.x / num2;
            double num4 = vector.y / num2;
            double num5 = vector.z / num2;
            return new Vector3(num3 * maxLength, num4 * maxLength, num5 * maxLength);
        }

        return vector;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Magnitude(Vector3 vector)
    {
        return Math.Sqrt(vector.x * vector.x + vector.y * vector.y + vector.z * vector.z);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SqrMagnitude(Vector3 vector)
    {
        return vector.x * vector.x + vector.y * vector.y + vector.z * vector.z;
    }

    //
    // Summary:
    //     Returns a vector that is made from the smallest components of two vectors.
    //
    // Parameters:
    //   lhs:
    //
    //   rhs:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 Min(Vector3 lhs, Vector3 rhs)
    {
        return new Vector3(Math.Min(lhs.x, rhs.x), Math.Min(lhs.y, rhs.y), Math.Min(lhs.z, rhs.z));
    }

    //
    // Summary:
    //     Returns a vector that is made from the largest components of two vectors.
    //
    // Parameters:
    //   lhs:
    //
    //   rhs:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 Max(Vector3 lhs, Vector3 rhs)
    {
        return new Vector3(Math.Max(lhs.x, rhs.x), Math.Max(lhs.y, rhs.y), Math.Max(lhs.z, rhs.z));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 operator +(Vector3 a, Vector3 b)
    {
        return new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 operator -(Vector3 a, Vector3 b)
    {
        return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 operator -(Vector3 a)
    {
        return new Vector3(0f - a.x, 0f - a.y, 0f - a.z);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 operator *(Vector3 a, double d)
    {
        return new Vector3(a.x * d, a.y * d, a.z * d);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 operator *(double d, Vector3 a)
    {
        return new Vector3(a.x * d, a.y * d, a.z * d);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 operator /(Vector3 a, double d)
    {
        return new Vector3(a.x / d, a.y / d, a.z / d);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(Vector3 lhs, Vector3 rhs)
    {
        double num = lhs.x - rhs.x;
        double num2 = lhs.y - rhs.y;
        double num3 = lhs.z - rhs.z;
        double num4 = num * num + num2 * num2 + num3 * num3;
        return num4 < 9.99999944E-11f;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(Vector3 lhs, Vector3 rhs)
    {
        return !(lhs == rhs);
    }

    /*
    //
    // Summary:
    //     Returns a formatted string for this vector.
    //
    // Parameters:
    //   format:
    //     A numeric format string.
    //
    //   formatProvider:
    //     An object that specifies culture-specific formatting.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override string ToString()
    {
        return ToString(null, null);
    }

    //
    // Summary:
    //     Returns a formatted string for this vector.
    //
    // Parameters:
    //   format:
    //     A numeric format string.
    //
    //   formatProvider:
    //     An object that specifies culture-specific formatting.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ToString(string format)
    {
        return ToString(format, null);
    }

    //
    // Summary:
    //     Returns a formatted string for this vector.
    //
    // Parameters:
    //   format:
    //     A numeric format string.
    //
    //   formatProvider:
    //     An object that specifies culture-specific formatting.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ToString(string format, IFormatProvider formatProvider)
    {
        if (string.IsNullOrEmpty(format))
        {
            format = "F2";
        }

        if (formatProvider == null)
        {
            formatProvider = CultureInfo.InvariantCulture.NumberFormat;
        }

        return UnityString.Format("({0}, {1}, {2})", x.ToString(format, formatProvider), y.ToString(format, formatProvider), z.ToString(format, formatProvider));
    }
    */

    [Obsolete("Use Vector3.Angle instead. AngleBetween uses radians instead of degrees and was deprecated for this reason")]
    public static double AngleBetween(Vector3 from, Vector3 to)
    {
        return (double)Math.Acos(Math.Clamp(Dot(from.normalized, to.normalized), -1f, 1f));
    }

    [Obsolete("Use Vector3.ProjectOnPlane instead.")]
    public static Vector3 Exclude(Vector3 excludeThis, Vector3 fromThat)
    {
        return ProjectOnPlane(fromThat, excludeThis);
    }

    [MethodImpl(MethodImplOptions.InternalCall)]
    private static extern void Slerp_Injected(ref Vector3 a, ref Vector3 b, double t, out Vector3 ret);

    [MethodImpl(MethodImplOptions.InternalCall)]
    private static extern void SlerpUnclamped_Injected(ref Vector3 a, ref Vector3 b, double t, out Vector3 ret);

    [MethodImpl(MethodImplOptions.InternalCall)]
    private static extern void RotateTowards_Injected(ref Vector3 current, ref Vector3 target, double maxRadiansDelta, double maxMagnitudeDelta, out Vector3 ret);
}
#if false // Decompilation log
'241' items in cache
------------------
Resolve: 'netstandard, Version=2.1.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51'
Found single assembly: 'netstandard, Version=2.1.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\netstandard.dll'
------------------
Resolve: 'UnityEngine.SharedInternalsModule, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null'
Found single assembly: 'UnityEngine.SharedInternalsModule, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\Managed\UnityEngine\UnityEngine.SharedInternalsModule.dll'
------------------
Resolve: 'mscorlib, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Found single assembly: 'mscorlib, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\mscorlib.dll'
------------------
Resolve: 'System.Core, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Found single assembly: 'System.Core, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Core.dll'
------------------
Resolve: 'System, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Found single assembly: 'System, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.dll'
------------------
Resolve: 'System.Data, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Found single assembly: 'System.Data, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Data.dll'
------------------
Resolve: 'System.Diagnostics.Tracing, Version=4.2.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a'
Could not find by name: 'System.Diagnostics.Tracing, Version=4.2.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a'
------------------
Resolve: 'System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a'
Found single assembly: 'System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Drawing.dll'
------------------
Resolve: 'System.IO.Compression, Version=4.2.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Found single assembly: 'System.IO.Compression, Version=4.2.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.IO.Compression.dll'
------------------
Resolve: 'System.IO.Compression.FileSystem, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Found single assembly: 'System.IO.Compression.FileSystem, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.IO.Compression.FileSystem.dll'
------------------
Resolve: 'System.ComponentModel.Composition, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Found single assembly: 'System.ComponentModel.Composition, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.ComponentModel.Composition.dll'
------------------
Resolve: 'System.Net.Http, Version=4.2.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a'
Found single assembly: 'System.Net.Http, Version=4.2.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Net.Http.dll'
------------------
Resolve: 'System.Numerics, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Found single assembly: 'System.Numerics, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Numerics.dll'
------------------
Resolve: 'System.Runtime.Serialization, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Found single assembly: 'System.Runtime.Serialization, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Runtime.Serialization.dll'
------------------
Resolve: 'System.Transactions, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Found single assembly: 'System.Transactions, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Transactions.dll'
------------------
Resolve: 'System.Web, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a'
Could not find by name: 'System.Web, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a'
------------------
Resolve: 'System.Xml, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Found single assembly: 'System.Xml, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Xml.dll'
------------------
Resolve: 'System.Xml.Linq, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Found single assembly: 'System.Xml.Linq, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Xml.Linq.dll'
------------------
Resolve: 'System.Data.DataSetExtensions, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Found single assembly: 'System.Data.DataSetExtensions, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Data.DataSetExtensions.dll'
------------------
Resolve: 'System.Numerics.Vectors, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a'
Found single assembly: 'System.Numerics.Vectors, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Numerics.Vectors.dll'
------------------
Resolve: 'System.Runtime.InteropServices, Version=2.1.0.0, Culture=neutral, PublicKeyToken=null'
Found single assembly: 'System.Runtime.InteropServices, Version=4.1.2.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a'
WARN: Version mismatch. Expected: '2.1.0.0', Got: '4.1.2.0'
Load from: 'C:\Program Files\Unity\Hub\Editor\2022.3.32f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Runtime.InteropServices.dll'
------------------
Resolve: 'System.Runtime.CompilerServices.Unsafe, Version=2.1.0.0, Culture=neutral, PublicKeyToken=null'
Found single assembly: 'System.Runtime.CompilerServices.Unsafe, Version=4.0.4.1, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a'
WARN: Version mismatch. Expected: '2.1.0.0', Got: '4.0.4.1'
Load from: 'C:\ClockworkLabs\BitCraftClient\Library\PackageCache\com.clockworklabs.spacetimedbsdk@6ea850dd82\Packages\System.Runtime.CompilerServices.Unsafe.4.5.2\lib\netstandard2.0\System.Runtime.CompilerServices.Unsafe.dll'
#endif