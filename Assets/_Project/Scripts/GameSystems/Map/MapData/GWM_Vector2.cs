using System;
using System.Runtime.CompilerServices;

namespace BitCraft
{
    public struct GWM_Vector2 : IEquatable<GWM_Vector2>
    {
        public float x;
        public float y;

        public static readonly GWM_Vector2 zero = new GWM_Vector2(0f, 0f);

        public GWM_Vector2(float x, float y)
        {
            this.x = x;
            this.y = y;
        }

        public bool Equals(GWM_Vector2 other)
        {
            return x.Equals(other.x) && y.Equals(other.y);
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
        public static float Distance(GWM_Vector2 a, GWM_Vector2 b)
        {
            var num = a.x - b.x;
            var num2 = a.y - b.y;
            return (float)Math.Sqrt(num * num + num2 * num2);
        }
        
        //
        // Summary:
        //     Returns a normalized vector based on the current vector. The normalized vector
        //     has a magnitude of 1 and is in the same direction as the current vector. Returns
        //     a zero vector If the current vector is too small to be normalized.
        public GWM_Vector2 normalized
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                GWM_Vector2 result = new GWM_Vector2(x, y);
                result.Normalize();
                return result;
            }
        }

        //
        // Summary:
        //     Returns the length of this vector (Read Only).
        public float magnitude
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                return (float)Math.Sqrt(x * x + y * y);
            }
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
        public static GWM_Vector2 Lerp(GWM_Vector2 a, GWM_Vector2 b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return new GWM_Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
        }

        //
        // Summary:
        //     Makes this vector have a magnitude of 1.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Normalize()
        {
            var num = magnitude;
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
        public static GWM_Vector2 operator +(GWM_Vector2 a, GWM_Vector2 b)
        {
            return new GWM_Vector2(a.x + b.x, a.y + b.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GWM_Vector2 operator -(GWM_Vector2 a, GWM_Vector2 b)
        {
            return new GWM_Vector2(a.x - b.x, a.y - b.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GWM_Vector2 operator *(GWM_Vector2 a, GWM_Vector2 b)
        {
            return new GWM_Vector2(a.x * b.x, a.y * b.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GWM_Vector2 operator /(GWM_Vector2 a, GWM_Vector2 b)
        {
            return new GWM_Vector2(a.x / b.x, a.y / b.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GWM_Vector2 operator -(GWM_Vector2 a)
        {
            return new GWM_Vector2(0f - a.x, 0f - a.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GWM_Vector2 operator *(GWM_Vector2 a, float d)
        {
            return new GWM_Vector2(a.x * d, a.y * d);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GWM_Vector2 operator *(float d, GWM_Vector2 a)
        {
            return new GWM_Vector2(a.x * d, a.y * d);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GWM_Vector2 operator /(GWM_Vector2 a, float d)
        {
            return new GWM_Vector2(a.x / d, a.y / d);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(GWM_Vector2 lhs, GWM_Vector2 rhs)
        {
            double num = lhs.x - rhs.x;
            double num2 = lhs.y - rhs.y;
            return num * num + num2 * num2 < 9.99999944E-11f;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(GWM_Vector2 lhs, GWM_Vector2 rhs)
        {
            return !(lhs == rhs);
        }
    }
}