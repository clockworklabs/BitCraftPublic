#region Assembly UnityEngine.CoreModule, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null
// location unknown
// Decompiled with ICSharpCode.Decompiler 8.1.1.7464
#endregion

using System.Runtime.CompilerServices;

public struct Vector2Int
{
    public int x;
    public int y;

    public Vector2Int(int _x, int _y)
    {
        x = _x;
        y = _y;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(Vector2Int a, Vector2Int b)
    {
        return a.x == b.x && a.y == b.y;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(Vector2Int a, Vector2Int b)
    {
        return a.x != b.x || a.y != b.y;
    }

    public override bool Equals(object obj)
    {
        if (obj == null || GetType() != obj.GetType())
        {
            return false;
        }

        Vector2Int other = (Vector2Int)obj;
        return x == other.x && y == other.y;
    }

    public override int GetHashCode()
    {
        return (x, y).GetHashCode();
    }
}

//
// Summary:
//     Representation of 2D vectors and points.
public struct Vector2 : IEquatable<Vector2>
{
    //
    // Summary:
    //     X component of the vector.
    public double x;

    //
    // Summary:
    //     Y component of the vector.
    public double y;

    private static readonly Vector2 zeroVector = new Vector2(0f, 0f);

    private static readonly Vector2 oneVector = new Vector2(1f, 1f);

    private static readonly Vector2 upVector = new Vector2(0f, 1f);

    private static readonly Vector2 downVector = new Vector2(0f, -1f);

    private static readonly Vector2 leftVector = new Vector2(-1f, 0f);

    private static readonly Vector2 rightVector = new Vector2(1f, 0f);

    private static readonly Vector2 positiveInfinityVector = new Vector2(double.PositiveInfinity, double.PositiveInfinity);

    private static readonly Vector2 negativeInfinityVector = new Vector2(double.NegativeInfinity, double.NegativeInfinity);

    public const double kEpsilon = 1E-05f;

    public const double kEpsilonNormalSqrt = 1E-15f;

    public double this[int index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return index switch
            {
                0 => x,
                1 => y,
                _ => throw new IndexOutOfRangeException("Invalid Vector2 index!"),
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
                default:
                    throw new IndexOutOfRangeException("Invalid Vector2 index!");
            }
        }
    }

    //
    // Summary:
    //     Returns a normalized vector based on the current vector. The normalized vector
    //     has a magnitude of 1 and is in the same direction as the current vector. Returns
    //     a zero vector If the current vector is too small to be normalized.
    public Vector2 normalized
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            Vector2 result = new Vector2(x, y);
            result.Normalize();
            return result;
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
            return Math.Sqrt(x * x + y * y);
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
            return x * x + y * y;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector2(0, 0).
    public static Vector2 zero
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return zeroVector;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector2(1, 1).
    public static Vector2 one
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return oneVector;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector2(0, 1).
    public static Vector2 up
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return upVector;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector2(0, -1).
    public static Vector2 down
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return downVector;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector2(-1, 0).
    public static Vector2 left
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return leftVector;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector2(1, 0).
    public static Vector2 right
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return rightVector;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector2(double.PositiveInfinity, double.PositiveInfinity).
    public static Vector2 positiveInfinity
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return positiveInfinityVector;
        }
    }

    //
    // Summary:
    //     Shorthand for writing Vector2(double.NegativeInfinity, double.NegativeInfinity).
    public static Vector2 negativeInfinity
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return negativeInfinityVector;
        }
    }

    //
    // Summary:
    //     Constructs a new vector with given x, y components.
    //
    // Parameters:
    //   x:
    //
    //   y:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector2(double x, double y)
    {
        this.x = x;
        this.y = y;
    }

    //
    // Summary:
    //     Set x and y components of an existing Vector2.
    //
    // Parameters:
    //   newX:
    //
    //   newY:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Set(double newX, double newY)
    {
        x = newX;
        y = newY;
    }

    //
    // Summary:
    //     Linearly interpolates between vectors a and b by t.
    //
    // Parameters:
    //   a:
    //
    //   b:
    //
    //   t:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector2 Lerp(Vector2 a, Vector2 b, double t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
    }

    //
    // Summary:
    //     Linearly interpolates between vectors a and b by t.
    //
    // Parameters:
    //   a:
    //
    //   b:
    //
    //   t:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector2 LerpUnclamped(Vector2 a, Vector2 b, double t)
    {
        return new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
    }

    //
    // Summary:
    //     Moves a point current towards target.
    //
    // Parameters:
    //   current:
    //
    //   target:
    //
    //   maxDistanceDelta:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector2 MoveTowards(Vector2 current, Vector2 target, double maxDistanceDelta)
    {
        double num = target.x - current.x;
        double num2 = target.y - current.y;
        double num3 = num * num + num2 * num2;
        if (num3 == 0f || (maxDistanceDelta >= 0f && num3 <= maxDistanceDelta * maxDistanceDelta))
        {
            return target;
        }

        double num4 = Math.Sqrt(num3);
        return new Vector2(current.x + num / num4 * maxDistanceDelta, current.y + num2 / num4 * maxDistanceDelta);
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
    public static Vector2 Scale(Vector2 a, Vector2 b)
    {
        return new Vector2(a.x * b.x, a.y * b.y);
    }

    //
    // Summary:
    //     Multiplies every component of this vector by the same component of scale.
    //
    // Parameters:
    //   scale:
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Scale(Vector2 scale)
    {
        x *= scale.x;
        y *= scale.y;
    }

    //
    // Summary:
    //     Makes this vector have a magnitude of 1.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Normalize()
    {
        double num = magnitude;
        if (num > 1E-05f)
        {
            this /= num;
        }
        else
        {
            this = zero;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override int GetHashCode()
    {
        return x.GetHashCode() ^ (y.GetHashCode() << 2);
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
        if (!(other is Vector2))
        {
            return false;
        }

        return Equals((Vector2)other);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(Vector2 other)
    {
        return x == other.x && y == other.y;
    }

    //
    // Summary:
    //     Reflects a vector off the surface defined by a normal.
    //
    // Parameters:
    //   inDirection:
    //     The direction vector towards the surface.
    //
    //   inNormal:
    //     The normal vector that defines the surface.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector2 Reflect(Vector2 inDirection, Vector2 inNormal)
    {
        double num = -2f * Dot(inNormal, inDirection);
        return new Vector2(num * inNormal.x + inDirection.x, num * inNormal.y + inDirection.y);
    }

    //
    // Summary:
    //     Returns the 2D vector perpendicular to this 2D vector. The result is always rotated
    //     90-degrees in a counter-clockwise direction for a 2D coordinate system where
    //     the positive Y axis goes up.
    //
    // Parameters:
    //   inDirection:
    //     The input direction.
    //
    // Returns:
    //     The perpendicular direction.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector2 Perpendicular(Vector2 inDirection)
    {
        return new Vector2(0f - inDirection.y, inDirection.x);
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
    public static double Dot(Vector2 lhs, Vector2 rhs)
    {
        return lhs.x * rhs.x + lhs.y * rhs.y;
    }

    //
    // Summary:
    //     Gets the unsigned angle in degrees between from and to.
    //
    // Parameters:
    //   from:
    //     The vector from which the angular difference is measured.
    //
    //   to:
    //     The vector to which the angular difference is measured.
    //
    // Returns:
    //     The unsigned angle in degrees between the two vectors.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Angle(Vector2 from, Vector2 to)
    {
        double num = Math.Sqrt(from.sqrMagnitude * to.sqrMagnitude);
        if (num < 1E-15f)
        {
            return 0f;
        }

        double num2 = Math.Clamp(Dot(from, to) / num, -1f, 1f);
        return Math.Acos(num2) * 57.29578f;
    }

    //
    // Summary:
    //     Gets the signed angle in degrees between from and to.
    //
    // Parameters:
    //   from:
    //     The vector from which the angular difference is measured.
    //
    //   to:
    //     The vector to which the angular difference is measured.
    //
    // Returns:
    //     The signed angle in degrees between the two vectors.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SignedAngle(Vector2 from, Vector2 to)
    {
        double num = Angle(from, to);
        double num2 = Math.Sign(from.x * to.y - from.y * to.x);
        return num * num2;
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
    public static double Distance(Vector2 a, Vector2 b)
    {
        double num = a.x - b.x;
        double num2 = a.y - b.y;
        return Math.Sqrt(num * num + num2 * num2);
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
    public static Vector2 ClampMagnitude(Vector2 vector, double maxLength)
    {
        double num = vector.sqrMagnitude;
        if (num > maxLength * maxLength)
        {
            double num2 = Math.Sqrt(num);
            double num3 = vector.x / num2;
            double num4 = vector.y / num2;
            return new Vector2(num3 * maxLength, num4 * maxLength);
        }

        return vector;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SqrMagnitude(Vector2 a)
    {
        return a.x * a.x + a.y * a.y;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double SqrMagnitude()
    {
        return x * x + y * y;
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
    public static Vector2 Min(Vector2 lhs, Vector2 rhs)
    {
        return new Vector2(Math.Min(lhs.x, rhs.x), Math.Min(lhs.y, rhs.y));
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
    public static Vector2 Max(Vector2 lhs, Vector2 rhs)
    {
        return new Vector2(Math.Max(lhs.x, rhs.x), Math.Max(lhs.y, rhs.y));
    }

    /*
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector2 SmoothDamp(Vector2 current, Vector2 target, ref Vector2 currentVelocity, double smoothTime, double maxSpeed)
    {
        double deltaTime = Time.deltaTime;
        return SmoothDamp(current, target, ref currentVelocity, smoothTime, maxSpeed, deltaTime);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector2 SmoothDamp(Vector2 current, Vector2 target, ref Vector2 currentVelocity, double smoothTime)
    {
        double deltaTime = Time.deltaTime;
        double maxSpeed = double.PositiveInfinity;
        return SmoothDamp(current, target, ref currentVelocity, smoothTime, maxSpeed, deltaTime);
    }
    */

    public static Vector2 SmoothDamp(Vector2 current, Vector2 target, ref Vector2 currentVelocity, double smoothTime, double maxSpeed, double deltaTime)
    {
        smoothTime = Math.Max(0.0001f, smoothTime);
        double num = 2f / smoothTime;
        double num2 = num * deltaTime;
        double num3 = 1f / (1f + num2 + 0.48f * num2 * num2 + 0.235f * num2 * num2 * num2);
        double num4 = current.x - target.x;
        double num5 = current.y - target.y;
        Vector2 vector = target;
        double num6 = maxSpeed * smoothTime;
        double num7 = num6 * num6;
        double num8 = num4 * num4 + num5 * num5;
        if (num8 > num7)
        {
            double num9 = Math.Sqrt(num8);
            num4 = num4 / num9 * num6;
            num5 = num5 / num9 * num6;
        }

        target.x = current.x - num4;
        target.y = current.y - num5;
        double num10 = (currentVelocity.x + num * num4) * deltaTime;
        double num11 = (currentVelocity.y + num * num5) * deltaTime;
        currentVelocity.x = (currentVelocity.x - num * num10) * num3;
        currentVelocity.y = (currentVelocity.y - num * num11) * num3;
        double num12 = target.x + (num4 + num10) * num3;
        double num13 = target.y + (num5 + num11) * num3;
        double num14 = vector.x - current.x;
        double num15 = vector.y - current.y;
        double num16 = num12 - vector.x;
        double num17 = num13 - vector.y;
        if (num14 * num16 + num15 * num17 > 0f)
        {
            num12 = vector.x;
            num13 = vector.y;
            currentVelocity.x = (num12 - vector.x) / deltaTime;
            currentVelocity.y = (num13 - vector.y) / deltaTime;
        }

        return new Vector2(num12, num13);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector2 operator +(Vector2 a, Vector2 b)
    {
        return new Vector2(a.x + b.x, a.y + b.y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector2 operator -(Vector2 a, Vector2 b)
    {
        return new Vector2(a.x - b.x, a.y - b.y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector2 operator *(Vector2 a, Vector2 b)
    {
        return new Vector2(a.x * b.x, a.y * b.y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector2 operator /(Vector2 a, Vector2 b)
    {
        return new Vector2(a.x / b.x, a.y / b.y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector2 operator -(Vector2 a)
    {
        return new Vector2(0f - a.x, 0f - a.y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector2 operator *(Vector2 a, double d)
    {
        return new Vector2(a.x * d, a.y * d);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector2 operator *(double d, Vector2 a)
    {
        return new Vector2(a.x * d, a.y * d);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector2 operator /(Vector2 a, double d)
    {
        return new Vector2(a.x / d, a.y / d);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(Vector2 lhs, Vector2 rhs)
    {
        double num = lhs.x - rhs.x;
        double num2 = lhs.y - rhs.y;
        return num * num + num2 * num2 < 9.99999944E-11f;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(Vector2 lhs, Vector2 rhs)
    {
        return !(lhs == rhs);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator Vector2(Vector3 v)
    {
        return new Vector2(v.x, v.y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator Vector3(Vector2 v)
    {
        return new Vector3(v.x, v.y, 0f);
    }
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