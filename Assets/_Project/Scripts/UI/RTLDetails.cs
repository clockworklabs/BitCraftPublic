using UnityEngine;

namespace BitCraft.UI.Randy
{
    public struct RTLDetails
    {
        private int _value;

        public int v => this;

        private RTLDetails(int value)
        {
            _value = Mathf.Clamp(value, 0, 4);
        }

        public static RTLDetails VerySimple() => 5;
        public static RTLDetails Simple() => 4;
        public static RTLDetails Balanced() => 3;
        public static RTLDetails Complex() => 2;
        public static RTLDetails VeryComplex() => 1;

        public static implicit operator RTLDetails(int value) => new RTLDetails(value - 1);
        public static implicit operator int(RTLDetails details) => details._value + 1;

        public override string ToString() => _value.ToString();
    }
}