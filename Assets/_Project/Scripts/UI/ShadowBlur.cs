using UnityEngine;

namespace BitCraft.UI.Randy
{
    public struct ShadowBlur
    {
        private int _value;

        public int v => this;

        private ShadowBlur(int value)
        {
            _value = Mathf.Clamp(value, 0, 2);
        }

        public static ShadowBlur V1() => 1;
        public static ShadowBlur V2() => 2;
        public static ShadowBlur V3() => 3;

        public static implicit operator ShadowBlur(int value) => new ShadowBlur(value - 1);
        public static implicit operator int(ShadowBlur spacer) => spacer._value + 1;

        public override string ToString() => (_value + 1).ToString();
    }
}