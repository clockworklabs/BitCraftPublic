using BitCraft.Spacetime;
using Unity.Burst;
using UnityEngine;

namespace BitCraft
{
    public delegate void OriginShiftedHandler(Vector3 offsetDelta);

    public abstract class FloatingOriginManager
    {
        public static event OriginShiftedHandler OriginShifted;
        public static readonly SharedStatic<Vector3> Offset = SharedStatic<Vector3>.GetOrCreate<FloatingOriginManager>();

        private static int _distanceThreshold;
        private static int _floatingOriginOffset;
        private static LargeHexTile _origin;

        #region Private Methods
        [RuntimeInitializeOnLoadMethod]
        private static void RuntimeInitializeOnLoad()
        {
            GameInitializer.OnWorldPlaced += Init;

#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged -= EditorApplication_playModeStateChanged;
            UnityEditor.EditorApplication.playModeStateChanged += EditorApplication_playModeStateChanged;
#endif
        }

        private static void Init()
        {
            _distanceThreshold = ParametersDesc.Values.FloatingOriginDistanceThreshold;
            _floatingOriginOffset = Shader.PropertyToID("_FloatingOriginOffset");

            if (!Config.FloatingOriginEnabledEnabled)
            {
                Shader.SetGlobalVector(_floatingOriginOffset, Vector3.zero);
                BitCraft.Tools.TerrainInstanceRenderer.SetDistanceDensityOrigin(Offset.Data);
                return;
            }

            _origin = Player.Local.LargeHexTileCoordinates;
            ShiftOrigin(Player.Local.transform.position);

            Player.Local.OnPlayerLargeTileChanged += LocalPlayer_OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.ParametersDesc.OnUpdate += ParametersDesc_OnUpdate;
        }

#if UNITY_EDITOR
        private static void EditorApplication_playModeStateChanged(UnityEditor.PlayModeStateChange obj)
        {
            if (obj == UnityEditor.PlayModeStateChange.ExitingPlayMode)
            {
                //We need to reset origin shift when exiting play mode, otherwise tools (like world generator) may break
                _origin = default;
                Offset.Data = Vector3.zero;
                BitCraft.Tools.TerrainInstanceRenderer.SetDistanceDensityOrigin(Vector3.zero);
            }
        }
#endif

        private static void LocalPlayer_OnPlayerLargeTileChanged(Player player, LargeHexTile prevTile, LargeHexTile newTile)
        {
            if (newTile.Dimension != _origin.Dimension || newTile.DistanceTo(_origin) > _distanceThreshold)
            {
                _origin = newTile;
                ShiftOrigin(player.transform.position);
            }
        }

        private static void ParametersDesc_OnUpdate(EventContext update, ParametersDesc oldValue, ParametersDesc newValue)
        {
            if (oldValue.FloatingOriginDistanceThreshold != newValue.FloatingOriginDistanceThreshold)
            {
                _distanceThreshold = newValue.FloatingOriginDistanceThreshold;
            }
        }

        private static void ShiftOrigin(Vector3 playerPosition)
        {
            var offsetDelta = new Vector3(-playerPosition.x, 0f, -playerPosition.z);
            Offset.Data += offsetDelta;
            Shader.SetGlobalVector(_floatingOriginOffset, Offset.Data);
            BitCraft.Tools.TerrainInstanceRenderer.SetDistanceDensityOrigin(Offset.Data);
            Debug.Log($"[{Time.frameCount}] Shift origin after a distance of {offsetDelta}, new offset: {Offset.Data}");
            OriginShifted?.Invoke(offsetDelta);
        }

        #endregion
    }
}
