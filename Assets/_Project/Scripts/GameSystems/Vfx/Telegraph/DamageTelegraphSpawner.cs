using System;
using System.Collections;
using BitCraft.VFX;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft
{
    public class DamageTelegraphSpawner : MonoBehaviour
    {
        [SerializeField]
        private VfxReference hexTelegraphRef;

        [SerializeField]
        private VfxReference circleTelegraphRef;

        public static DamageTelegraphSpawner Instance { get; private set; }

        /// <summary>
        /// Spawns a single hex telegraph that indicates the range of an attack. Usually a CombatAction's maxrange.
        /// </summary>
        public void SpawnHexForAttackRange(Vector3 center, float range, float time, ulong followMobileEntityId = 0, VfxReference hexTelegraphOverride = default)
        {
            var vfxRef = hexTelegraphOverride.IsValid ? hexTelegraphOverride : hexTelegraphRef;
            var inst = Vfx.CreateInstance(vfxRef, gameObject);
            inst.transform.position = center;
            var widthUnityUnits = HexMetrics.InnerRadius * 2 * range * 2; // SmallHexDiameter * range * 2
            var scale = widthUnityUnits / (2 * HexMetrics.TerrainOuterRadius); // Hex telegraph is the size of a large tile.
            inst.GetComponent<DamageTelegraph>().PlayTelegraph(time, scale, followMobileEntityId);
        }

        /// <summary>
        /// Spawns multiple hexes that are the size of a large hex tile, in a radius around a center point.
        /// </summary>
        public void SpawnLargeHexesInRadius(Vector3 center, int radius, float time)
        {
            var centerTile = LargeHexTile.FromPosition(center, Dimensions.OVERWORLD);
            foreach (var coord in HexCoordinates.CoordinatesInRadius(centerTile.Coordinates, radius))
            {
                var inst = Vfx.CreateInstance(hexTelegraphRef, gameObject);
                inst.transform.position = coord.ToCenterPosition(true, center.y);
                inst.GetComponent<DamageTelegraph>().PlayTelegraph(time);
            }
        }

        /// <summary>
        /// Spawns a single circle with a radius in unity units.
        /// </summary>
        public void SpawnCircleTelegraph(Vector3 center, float radius, float time, ulong followMobileEntityId = 0, VfxReference telegraphOverride = default)
        {
            var vfxRef = telegraphOverride.IsValid ? telegraphOverride : circleTelegraphRef;
            var inst = Vfx.CreateInstance(vfxRef, gameObject);
            inst.transform.position = center;
            inst.GetComponent<DamageTelegraph>().PlayTelegraph(time, radius * 2, followMobileEntityId);
        }

        [Button]
        public void TestHexRangeTelegraph()
        {
            SpawnHexForAttackRange(transform.position, 3, 4.0f);
        }

        [Button]
        public void TestHexesTelegraph()
        {
            SpawnLargeHexesInRadius(transform.position, 2, 4.0f);
        }

        [Button]
        public void TestCircleTelegraph()
        {
            SpawnCircleTelegraph(transform.position, 80, 4.0f);
        }

        private void Awake()
        {
            Instance = this;
        }
    }
}