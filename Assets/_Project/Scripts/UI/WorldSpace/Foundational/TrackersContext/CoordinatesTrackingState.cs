using System;
using Sappy;

namespace BitCraft.UI.Randy.WorldSpace
{
    public static class CoordinatesTrackingState
    {
        private static SapStem<LargeHexTile?> OnTrackingStem { get; } = new();
        public static SapTargets<LargeHexTile?> OnTracking => OnTrackingStem.Targets;
        
        public static LargeHexTile? _hexTile;
        public static LargeHexTile? HexTile
        {
            get => _hexTile;
            private set
            {
                if (_hexTile == value) return;
                _hexTile = value;
                OnTrackingStem.Send(value);
            }
        }

        public static void Track(LargeHexTile hexTile) => HexTile = hexTile;
        public static void Clear() => HexTile = null;

        public static void Toggle(LargeHexTile hexTile)
        {
            if (HexTile == hexTile)
            {
                Clear();
            }
            else
            {
                Track(hexTile);
            }
        }
    }
}