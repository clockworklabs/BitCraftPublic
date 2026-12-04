using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.VFX;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft
{
    public class TinyBirdManager : MonoBehaviour
    {
        [SerializeField]
        private VfxReference tinyBirdFlockVfx;

        [SerializeField]
        private List<Biome> validBiomes;

        [SerializeField, Range(0, 1)]
        private float spawnChance;

        [SerializeField]
        private int maxFlocks;

        private const int MinSpawnRadius = 5;

        public static TinyBirdManager Instance;
        private List<TinyBirdFlock> _flocks;

        public void Init()
        {
            Player.Local.OnPlayerLargeTileChanged += OnPlayerLargeTileChanged;
        }

        public TinyBirdFlock SpawnFlock(Vector3 location)
        {
            var flockObj = Vfx.CreateInstance(tinyBirdFlockVfx, gameObject);
            flockObj.transform.position = location;

            var flock = flockObj.GetComponent<TinyBirdFlock>();
            flock.Initialize();

            return flockObj.GetComponent<TinyBirdFlock>();
        }

        private void Awake()
        {
            Instance = this;
            _flocks = new List<TinyBirdFlock>(maxFlocks);
        }

        private void OnPlayerLargeTileChanged(Player player, LargeHexTile prevTile, LargeHexTile newTile)
        {
            CheckFlocksOutOfRange();

            if (_flocks.Count >= maxFlocks)
            {
                return;
            }

            var roll = Random.value;
            if (roll > spawnChance)
            {
                return;
            }

            if (!TerrainChunks.TryGetBiome(newTile, out var playerBiome))
            {
                return;
            }

            if (!validBiomes.Contains(playerBiome))
            {
                return;
            }

            var moveDir = new Vector3(newTile.Coordinates.X - prevTile.Coordinates.X, 0,
                newTile.Coordinates.Z - prevTile.Coordinates.Z).normalized;

            var validCoord = HexCoordinates.CoordinatesInRadiusMinMax(newTile.Coordinates, MinSpawnRadius,
                    AtmosphericManager.Shared.VfxRadius)
                .OrderByDescending(c =>
                {
                    var dirToTile = new Vector3(c.X - newTile.Coordinates.X, 0,
                        c.Z - newTile.Coordinates.Z).normalized;
                    return Vector3.Dot(moveDir, dirToTile) + Random.value * 0.2f;
                })
                .FirstOrDefault(c =>
                {
                    var largeTile = new LargeHexTile(c);
                    if (!TerrainChunks.TryGetBiome(largeTile, out var b) || TerrainChunks.IsCellSubmerged(largeTile))
                    {
                        return false;
                    }

                    return validBiomes.Contains(b);
                });

            if (validCoord.Equals(default))
            {
                return;
            }

            var pos = TerrainChunks.Position(new LargeHexTile(validCoord));
            var newFlock = SpawnFlock(pos);
            _flocks.Add(newFlock);
            newFlock.OnSequenceDone += DespawnFlock;
        }

        private void DespawnFlock(TinyBirdFlock flock)
        {
            flock.OnSequenceDone -= DespawnFlock;
            flock.VfxInstance.ReleaseImmediate();
            _flocks.Remove(flock);
        }

        private void CheckFlocksOutOfRange()
        {
            for (var i = _flocks.Count - 1; i >= 0; i--)
            {
                var largeTile = LargeHexTile.FromPosition(_flocks[i].transform.position, Dimensions.CurrentDimensionId);
                if (largeTile.DistanceTo(Player.Local.LargeHexTileCoordinates) > AtmosphericManager.Shared.VfxRadius)
                {
                    DespawnFlock(_flocks[i]);
                }
            }
        }
    }
}