using lisandroct.Core.Utils;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public readonly struct MapZoom
    {
        private readonly int _value;

        public static readonly MapZoom Z0 = 1;
        public static readonly MapZoom Z1 = 2;
        public static readonly MapZoom Z2 = 4;
        public static readonly MapZoom Z3 = 8;
        public static readonly MapZoom Z4 = 16;
        public static readonly MapZoom Z5 = 32;
        public static readonly MapZoom Z6 = 64;
        public static readonly MapZoom Z7 = 128;
        public static readonly MapZoom Z8 = 256;
        public static readonly MapZoom Z9 = 512;
        public static readonly MapZoom Z10 = 1024;

        public static readonly MapZoom Minimap = 2048;

        public static readonly MapZoom VeryFar = Z0;
        public static readonly MapZoom Far = Z1;
        public static readonly MapZoom MidFar = Z2 | Z3;
        public static readonly MapZoom Mid = Z4 | Z5 | Z6;
        public static readonly MapZoom MidClose = Z7 | Z8;
        public static readonly MapZoom Close = Z9;
        public static readonly MapZoom VeryClose = Z10;

        public static readonly MapZoom Map = Z0.To(Z10);

        private MapZoom(int value)
        {
            _value = value;
        }

        public MapZoom To(MapZoom other)
        {
            if (other == this)
            {
                return this;
            }

            var combined = this | other;

            var min = int.MaxValue;
            var max = int.MinValue;
            for (var i = 0; i < 11; i++)
            {
                var v = (int)Mathf.Pow(2, i);
                if (v < min && (combined & v) > 0)
                {
                    min = v;
                }
                if (v > max && (combined & v) > 0)
                {
                    max = v;
                }
            }

            var result = min | Mathf.NextPowerOfTwo(min + 1);
            while (result < max)
            {
                result |= Mathf.NextPowerOfTwo(result);
            }

            return new MapZoom(result);
        }

        public bool Evaluate(int? mapZoom) => mapZoom.HasValue && Contains(mapZoom.Value);
        public bool Contains(MapZoom mapZoom) => Contains(mapZoom._value);
        public bool Contains(int mapZoom) => (mapZoom & _value) > 0;

        public static int Get(float zoom)
        {
            // We want to consider 8000 max map size for icons. Anything above it is the same.
            var mapData = CameraController.Instance.MapData;
            var size = Mathf.Lerp(mapData.maxSize, mapData.minSize, zoom);
            var t = Mathf.Clamp01(size.Map(mapData.minSize, 8000, 1, 0));
            return (int)Mathf.Pow(2, Mathf.Min(10, Mathf.FloorToInt(t * 11)));
        }

        public static implicit operator MapZoom(int value) => new(value);
        public static implicit operator int(MapZoom value) => value._value;

        public override string ToString() => $"{_value}";
    }
}