using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public struct Spacer
    {
        private int _value;

        public int v => this;

        public Spacer(int value)
        {
            _value = Mathf.Clamp(value, 0, 7);
        }

        public static Spacer V0() => 0;
        public static Spacer V1() => 1;
        public static Spacer V2() => 2;
        public static Spacer V3() => 3;
        public static Spacer V4() => 4;
        public static Spacer V5() => 5;
        public static Spacer V6() => 6;
        public static Spacer V7() => 7;

        public int GetSizeInPixels() => GetSizeInPixels(v);

        public static int GetSizeInPixels(int spacer) => spacer switch
        {
            0 => 0,
            1 => 8,
            _ => 16 * (spacer - 1)
        };

        public static implicit operator Spacer(int value) => new Spacer(value);
        public static implicit operator int(Spacer spacer) => spacer._value;

        public override string ToString() => _value.ToString();

        public struct Overridable : IOverridable<Spacer>
        {
            private readonly bool _custom;
            private readonly Spacer _value;

            public Overridable(Spacer value)
            {
                _custom = true;
                _value = value;
            }

            public static implicit operator Overridable(Spacer value) => new(value);

            public static implicit operator Overridable(int value) => (Spacer)value;

            public Spacer GetValue(Spacer defaultValue) => _custom ? _value : defaultValue;
        }
    }
}