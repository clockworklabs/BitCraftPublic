using UnityEngine;

namespace BitCraft.UI.Randy
{
    public struct Opacity
    {
        private int _value;

        public int v => this;

        private Opacity(int value)
        {
            value = value / 5 * 5;
            _value = Mathf.Clamp(value, 0, 100);
        }

        public static int V00 => 0;
        public static int V005 => 5;
        public static int V010 => 10;
        public static int V015 => 15;
        public static int V020 => 20;
        public static int V025 => 25;
        public static int V030 => 30;
        public static int V035 => 35;
        public static int V040 => 40;
        public static int V045 => 45;
        public static int V050 => 50;
        public static int V055 => 55;
        public static int V060 => 60;
        public static int V065 => 65;
        public static int V070 => 70;
        public static int V075 => 75;
        public static int V080 => 80;
        public static int V085 => 85;
        public static int V090 => 90;
        public static int V095 => 95;
        public static int V100 => 100;

        public static implicit operator Opacity(int value) => new Opacity(value);
        public static implicit operator int(Opacity spacer) => spacer._value;

        public override string ToString() => _value.ToString();
    }
}