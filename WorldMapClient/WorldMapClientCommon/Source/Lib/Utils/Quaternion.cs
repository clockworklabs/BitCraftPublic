#region Assembly UnityEngine.CoreModule, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null
// location unknown
// Decompiled with ICSharpCode.Decompiler 8.1.1.7464
#endregion

using System.Runtime.CompilerServices;

//
// Summary:
//     Quaternions are used to represent rotations.
namespace WorldMapClient.Source.Lib.Utils
{
    public struct Quaternion : IEquatable<Quaternion>
    {
        //
        // Summary:
        //     X component of the Quaternion. Don't modify this directly unless you know quaternions
        //     inside out.
        public float x;

        //
        // Summary:
        //     Y component of the Quaternion. Don't modify this directly unless you know quaternions
        //     inside out.
        public float y;

        //
        // Summary:
        //     Z component of the Quaternion. Don't modify this directly unless you know quaternions
        //     inside out.
        public float z;

        //
        // Summary:
        //     W component of the Quaternion. Do not directly modify quaternions.
        public float w;

        private static readonly Quaternion identityQuaternion = new Quaternion(0f, 0f, 0f, 1f);

        public const float kEpsilon = 1E-06f;

        public float this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                return index switch
                {
                    0 => x,
                    1 => y,
                    2 => z,
                    3 => w,
                    _ => throw new IndexOutOfRangeException("Invalid Quaternion index!"),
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
                    case 3:
                        w = value;
                        break;
                    default:
                        throw new IndexOutOfRangeException("Invalid Quaternion index!");
                }
            }
        }

        //
        // Summary:
        //     The identity rotation (Read Only).
        public static Quaternion identity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                return identityQuaternion;
            }
        }

        //
        // Summary:
        //     Returns or sets the euler angle representation of the rotation in degrees.
        public Vector3 eulerAngles
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                return Internal_MakePositive(Internal_ToEulerRad(this) * 57.29578f);
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                this = Internal_FromEulerRad(value * (float)(Math.PI / 180f));
            }
        }

        //
        // Summary:
        //     Returns this quaternion with a magnitude of 1 (Read Only).
        public Quaternion normalized
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                return Normalize(this);
            }
        }

        //
        // Summary:
        //     Creates a rotation from fromDirection to toDirection.
        //
        // Parameters:
        //   fromDirection:
        //     A non-unit or unit vector representing a direction axis to rotate.
        //
        //   toDirection:
        //     A non-unit or unit vector representing the target direction axis.
        //
        // Returns:
        //     A unit quaternion which rotates from fromDirection to toDirection.
        public static Quaternion FromToRotation(Vector3 fromDirection, Vector3 toDirection)
        {
            FromToRotation_Injected(ref fromDirection, ref toDirection, out var ret);
            return ret;
        }

        //
        // Summary:
        //     Returns the Inverse of rotation.
        //
        // Parameters:
        //   rotation:
        public static Quaternion Inverse(Quaternion rotation)
        {
            Inverse_Injected(ref rotation, out var ret);
            return ret;
        }

        //
        // Summary:
        //     Spherically linear interpolates between unit quaternions a and b by a ratio of
        //     t.
        //
        // Parameters:
        //   a:
        //     Start unit quaternion value, returned when t = 0.
        //
        //   b:
        //     End unit quaternion value, returned when t = 1.
        //
        //   t:
        //     Interpolation ratio. Value is clamped to the range [0, 1].
        //
        // Returns:
        //     A unit quaternion spherically interpolated between quaternions a and b.
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t)
        {
            Slerp_Injected(ref a, ref b, t, out var ret);
            return ret;
        }

        //
        // Summary:
        //     Spherically linear interpolates between unit quaternions a and b by t.
        //
        // Parameters:
        //   a:
        //     Start unit quaternion value, returned when t = 0.
        //
        //   b:
        //     End unit quaternion value, returned when t = 1.
        //
        //   t:
        //     Interpolation ratio. Value is unclamped.
        //
        // Returns:
        //     A unit quaternion spherically interpolated between unit quaternions a and b.
        public static Quaternion SlerpUnclamped(Quaternion a, Quaternion b, float t)
        {
            SlerpUnclamped_Injected(ref a, ref b, t, out var ret);
            return ret;
        }

        //
        // Summary:
        //     Interpolates between a and b by t and normalizes the result afterwards.
        //
        // Parameters:
        //   a:
        //     Start unit quaternion value, returned when t = 0.
        //
        //   b:
        //     End unit quaternion value, returned when t = 1.
        //
        //   t:
        //     Interpolation ratio. The value is clamped to the range [0, 1].
        //
        // Returns:
        //     A unit quaternion interpolated between quaternions a and b.
        public static Quaternion Lerp(Quaternion a, Quaternion b, float t)
        {
            Lerp_Injected(ref a, ref b, t, out var ret);
            return ret;
        }

        //
        // Summary:
        //     Interpolates between a and b by t and normalizes the result afterwards. The parameter
        //     t is not clamped.
        //
        // Parameters:
        //   a:
        //
        //   b:
        //
        //   t:
        public static Quaternion LerpUnclamped(Quaternion a, Quaternion b, float t)
        {
            LerpUnclamped_Injected(ref a, ref b, t, out var ret);
            return ret;
        }

        private static Quaternion Internal_FromEulerRad(Vector3 euler)
        {
            Internal_FromEulerRad_Injected(ref euler, out var ret);
            return ret;
        }

        private static Vector3 Internal_ToEulerRad(Quaternion rotation)
        {
            Internal_ToEulerRad_Injected(ref rotation, out var ret);
            return ret;
        }

        private static void Internal_ToAxisAngleRad(Quaternion q, out Vector3 axis, out float angle)
        {
            Internal_ToAxisAngleRad_Injected(ref q, out axis, out angle);
        }

        //
        // Summary:
        //     Creates a rotation which rotates angle degrees around axis.
        //
        // Parameters:
        //   angle:
        //
        //   axis:
        public static Quaternion AngleAxis(float angle, Vector3 axis)
        {
            AngleAxis_Injected(angle, ref axis, out var ret);
            return ret;
        }

        //
        // Summary:
        //     Creates a rotation with the specified forward and upwards directions.
        //
        // Parameters:
        //   forward:
        //     The direction to look in.
        //
        //   upwards:
        //     The vector that defines in which direction up is.
        public static Quaternion LookRotation(Vector3 forward, Vector3 upwards)
        {
            LookRotation_Injected(ref forward, ref upwards, out var ret);
            return ret;
        }

        //
        // Summary:
        //     Creates a rotation with the specified forward and upwards directions.
        //
        // Parameters:
        //   forward:
        //     The direction to look in.
        //
        //   upwards:
        //     The vector that defines in which direction up is.
        public static Quaternion LookRotation(Vector3 forward)
        {
            return LookRotation(forward, Vector3.up);
        }

        //
        // Summary:
        //     Constructs new Quaternion with given x,y,z,w components.
        //
        // Parameters:
        //   x:
        //
        //   y:
        //
        //   z:
        //
        //   w:
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Quaternion(float x, float y, float z, float w)
        {
            this.x = x;
            this.y = y;
            this.z = z;
            this.w = w;
        }

        //
        // Summary:
        //     Set x, y, z and w components of an existing Quaternion.
        //
        // Parameters:
        //   newX:
        //
        //   newY:
        //
        //   newZ:
        //
        //   newW:
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Set(float newX, float newY, float newZ, float newW)
        {
            x = newX;
            y = newY;
            z = newZ;
            w = newW;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Quaternion operator *(Quaternion lhs, Quaternion rhs)
        {
            return new Quaternion(lhs.w * rhs.x + lhs.x * rhs.w + lhs.y * rhs.z - lhs.z * rhs.y, lhs.w * rhs.y + lhs.y * rhs.w + lhs.z * rhs.x - lhs.x * rhs.z, lhs.w * rhs.z + lhs.z * rhs.w + lhs.x * rhs.y - lhs.y * rhs.x, lhs.w * rhs.w - lhs.x * rhs.x - lhs.y * rhs.y - lhs.z * rhs.z);
        }

        public static Vector3 operator *(Quaternion rotation, Vector3 point)
        {
            float num = rotation.x * 2f;
            float num2 = rotation.y * 2f;
            float num3 = rotation.z * 2f;
            float num4 = rotation.x * num;
            float num5 = rotation.y * num2;
            float num6 = rotation.z * num3;
            float num7 = rotation.x * num2;
            float num8 = rotation.x * num3;
            float num9 = rotation.y * num3;
            float num10 = rotation.w * num;
            float num11 = rotation.w * num2;
            float num12 = rotation.w * num3;
            Vector3 result = default(Vector3);
            result.x = (1f - (num5 + num6)) * point.x + (num7 - num12) * point.y + (num8 + num11) * point.z;
            result.y = (num7 + num12) * point.x + (1f - (num4 + num6)) * point.y + (num9 - num10) * point.z;
            result.z = (num8 - num11) * point.x + (num9 + num10) * point.y + (1f - (num4 + num5)) * point.z;
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsEqualUsingDot(float dot)
        {
            return dot > 0.999999f;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(Quaternion lhs, Quaternion rhs)
        {
            return IsEqualUsingDot(Dot(lhs, rhs));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(Quaternion lhs, Quaternion rhs)
        {
            return !(lhs == rhs);
        }

        //
        // Summary:
        //     The dot product between two rotations.
        //
        // Parameters:
        //   a:
        //
        //   b:
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Dot(Quaternion a, Quaternion b)
        {
            return a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
        }

        //
        // Summary:
        //     Creates a rotation with the specified forward and upwards directions.
        //
        // Parameters:
        //   view:
        //     The direction to look in.
        //
        //   up:
        //     The vector that defines in which direction up is.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetLookRotation(Vector3 view)
        {
            Vector3 up = Vector3.up;
            SetLookRotation(view, up);
        }

        //
        // Summary:
        //     Creates a rotation with the specified forward and upwards directions.
        //
        // Parameters:
        //   view:
        //     The direction to look in.
        //
        //   up:
        //     The vector that defines in which direction up is.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetLookRotation(Vector3 view, Vector3 up)
        {
            this = LookRotation(view, up);
        }

        //
        // Summary:
        //     Returns the angle in degrees between two rotations a and b. The resulting angle
        //     ranges from 0 to 180.
        //
        // Parameters:
        //   a:
        //
        //   b:
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Angle(Quaternion a, Quaternion b)
        {
            float num = Math.Min(Math.Abs(Dot(a, b)), 1f);
            return IsEqualUsingDot(num) ? 0f : ((float)Math.Acos(num) * 2f * 57.29578f);
        }

        private static Vector3 Internal_MakePositive(Vector3 euler)
        {
            float num = -0.005729578f;
            float num2 = 360f + num;
            if (euler.x < num)
            {
                euler.x += 360f;
            }
            else if (euler.x > num2)
            {
                euler.x -= 360f;
            }

            if (euler.y < num)
            {
                euler.y += 360f;
            }
            else if (euler.y > num2)
            {
                euler.y -= 360f;
            }

            if (euler.z < num)
            {
                euler.z += 360f;
            }
            else if (euler.z > num2)
            {
                euler.z -= 360f;
            }

            return euler;
        }

        //
        // Summary:
        //     Returns a rotation that rotates z degrees around the z axis, x degrees around
        //     the x axis, and y degrees around the y axis; applied in that order.
        //
        // Parameters:
        //   x:
        //
        //   y:
        //
        //   z:
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Quaternion Euler(float x, float y, float z)
        {
            return Internal_FromEulerRad(new Vector3(x, y, z) * (float)(Math.PI / 180f));
        }

        //
        // Summary:
        //     Returns a rotation that rotates z degrees around the z axis, x degrees around
        //     the x axis, and y degrees around the y axis.
        //
        // Parameters:
        //   euler:
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Quaternion Euler(Vector3 euler)
        {
            return Internal_FromEulerRad(euler * (float)(Math.PI / 180f));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ToAngleAxis(out float angle, out Vector3 axis)
        {
            Internal_ToAxisAngleRad(this, out axis, out angle);
            angle *= 57.29578f;
        }

        //
        // Summary:
        //     Creates a rotation which rotates from fromDirection to toDirection.
        //
        // Parameters:
        //   fromDirection:
        //
        //   toDirection:
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetFromToRotation(Vector3 fromDirection, Vector3 toDirection)
        {
            this = FromToRotation(fromDirection, toDirection);
        }

        //
        // Summary:
        //     Rotates a rotation from towards to.
        //
        // Parameters:
        //   from:
        //     The unit quaternion to be aligned with to.
        //
        //   to:
        //     The target unit quaternion.
        //
        //   maxDegreesDelta:
        //     The maximum angle in degrees allowed for this rotation.
        //
        // Returns:
        //     A unit quaternion rotated towards to by an angular step of maxDegreesDelta.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Quaternion RotateTowards(Quaternion from, Quaternion to, float maxDegreesDelta)
        {
            float num = Angle(from, to);
            if (num == 0f)
            {
                return to;
            }

            return SlerpUnclamped(from, to, Math.Min(1f, maxDegreesDelta / num));
        }

        //
        // Summary:
        //     Converts this quaternion to a quaternion with the same orientation but with a
        //     magnitude of 1.0.
        //
        // Parameters:
        //   q:
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Quaternion Normalize(Quaternion q)
        {
            float num = (float)Math.Sqrt(Dot(q, q));
            if (num < float.Epsilon)
            {
                return identity;
            }

            return new Quaternion(q.x / num, q.y / num, q.z / num, q.w / num);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Normalize()
        {
            this = Normalize(this);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode()
        {
            return x.GetHashCode() ^ (y.GetHashCode() << 2) ^ (z.GetHashCode() >> 2) ^ (w.GetHashCode() >> 1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override bool Equals(object other)
        {
            if (!(other is Quaternion))
            {
                return false;
            }

            return Equals((Quaternion)other);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Quaternion other)
        {
            return x.Equals(other.x) && y.Equals(other.y) && z.Equals(other.z) && w.Equals(other.w);
        }

        /*
	//
	// Summary:
	//     Returns a formatted string for this quaternion.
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
	//     Returns a formatted string for this quaternion.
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
	//     Returns a formatted string for this quaternion.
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
			format = "F5";
		}

		if (formatProvider == null)
		{
			formatProvider = CultureInfo.InvariantCulture.NumberFormat;
		}

		return UnityString.Format("({0}, {1}, {2}, {3})", x.ToString(format, formatProvider), y.ToString(format, formatProvider), z.ToString(format, formatProvider), w.ToString(format, formatProvider));
	}

	*/

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [Obsolete("Use Quaternion.Euler instead. This function was deprecated because it uses radians instead of degrees.")]
        public static Quaternion EulerRotation(float x, float y, float z)
        {
            return Internal_FromEulerRad(new Vector3(x, y, z));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [Obsolete("Use Quaternion.Euler instead. This function was deprecated because it uses radians instead of degrees.")]
        public static Quaternion EulerRotation(Vector3 euler)
        {
            return Internal_FromEulerRad(euler);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [Obsolete("Use Quaternion.Euler instead. This function was deprecated because it uses radians instead of degrees.")]
        public void SetEulerRotation(float x, float y, float z)
        {
            this = Internal_FromEulerRad(new Vector3(x, y, z));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [Obsolete("Use Quaternion.Euler instead. This function was deprecated because it uses radians instead of degrees.")]
        public void SetEulerRotation(Vector3 euler)
        {
            this = Internal_FromEulerRad(euler);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [Obsolete("Use Quaternion.eulerAngles instead. This function was deprecated because it uses radians instead of degrees.")]
        public Vector3 ToEuler()
        {
            return Internal_ToEulerRad(this);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [Obsolete("Use Quaternion.Euler instead. This function was deprecated because it uses radians instead of degrees.")]
        public static Quaternion EulerAngles(float x, float y, float z)
        {
            return Internal_FromEulerRad(new Vector3(x, y, z));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [Obsolete("Use Quaternion.Euler instead. This function was deprecated because it uses radians instead of degrees.")]
        public static Quaternion EulerAngles(Vector3 euler)
        {
            return Internal_FromEulerRad(euler);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [Obsolete("Use Quaternion.ToAngleAxis instead. This function was deprecated because it uses radians instead of degrees.")]
        public void ToAxisAngle(out Vector3 axis, out float angle)
        {
            Internal_ToAxisAngleRad(this, out axis, out angle);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [Obsolete("Use Quaternion.Euler instead. This function was deprecated because it uses radians instead of degrees.")]
        public void SetEulerAngles(float x, float y, float z)
        {
            SetEulerRotation(new Vector3(x, y, z));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [Obsolete("Use Quaternion.Euler instead. This function was deprecated because it uses radians instead of degrees.")]
        public void SetEulerAngles(Vector3 euler)
        {
            this = EulerRotation(euler);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [Obsolete("Use Quaternion.eulerAngles instead. This function was deprecated because it uses radians instead of degrees.")]
        public static Vector3 ToEulerAngles(Quaternion rotation)
        {
            return Internal_ToEulerRad(rotation);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [Obsolete("Use Quaternion.eulerAngles instead. This function was deprecated because it uses radians instead of degrees.")]
        public Vector3 ToEulerAngles()
        {
            return Internal_ToEulerRad(this);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [Obsolete("Use Quaternion.AngleAxis instead. This function was deprecated because it uses radians instead of degrees.")]
        public void SetAxisAngle(Vector3 axis, float angle)
        {
            this = AxisAngle(axis, angle);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [Obsolete("Use Quaternion.AngleAxis instead. This function was deprecated because it uses radians instead of degrees")]
        public static Quaternion AxisAngle(Vector3 axis, float angle)
        {
            return AngleAxis(57.29578f * angle, axis);
        }

        [MethodImpl(MethodImplOptions.InternalCall)]
        private static extern void FromToRotation_Injected(ref Vector3 fromDirection, ref Vector3 toDirection, out Quaternion ret);

        [MethodImpl(MethodImplOptions.InternalCall)]
        private static extern void Inverse_Injected(ref Quaternion rotation, out Quaternion ret);

        [MethodImpl(MethodImplOptions.InternalCall)]
        private static extern void Slerp_Injected(ref Quaternion a, ref Quaternion b, float t, out Quaternion ret);

        [MethodImpl(MethodImplOptions.InternalCall)]
        private static extern void SlerpUnclamped_Injected(ref Quaternion a, ref Quaternion b, float t, out Quaternion ret);

        [MethodImpl(MethodImplOptions.InternalCall)]
        private static extern void Lerp_Injected(ref Quaternion a, ref Quaternion b, float t, out Quaternion ret);

        [MethodImpl(MethodImplOptions.InternalCall)]
        private static extern void LerpUnclamped_Injected(ref Quaternion a, ref Quaternion b, float t, out Quaternion ret);

        [MethodImpl(MethodImplOptions.InternalCall)]
        private static extern void Internal_FromEulerRad_Injected(ref Vector3 euler, out Quaternion ret);

        [MethodImpl(MethodImplOptions.InternalCall)]
        private static extern void Internal_ToEulerRad_Injected(ref Quaternion rotation, out Vector3 ret);

        [MethodImpl(MethodImplOptions.InternalCall)]
        private static extern void Internal_ToAxisAngleRad_Injected(ref Quaternion q, out Vector3 axis, out float angle);

        [MethodImpl(MethodImplOptions.InternalCall)]
        private static extern void AngleAxis_Injected(float angle, ref Vector3 axis, out Quaternion ret);

        [MethodImpl(MethodImplOptions.InternalCall)]
        private static extern void LookRotation_Injected(ref Vector3 forward, ref Vector3 upwards, out Quaternion ret);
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