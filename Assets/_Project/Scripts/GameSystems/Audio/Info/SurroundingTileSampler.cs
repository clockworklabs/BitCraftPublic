using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft.Audio
{
    public class SurroundingTileSampler : MonoBehaviour
    {
        public enum TileType
        {
            Unsupported,
            Grass,
            Sand,
            Water,
            Snow,
        }

        public enum TreeType
        {
            None,
            Sapling,
            Young,
            Mature
        }

        [Serializable]
        public struct NearbyTileData
        {
            public bool Valid;
            public TileType Tile;
            public TreeType Tree;
            public Biome Biome;
            public HexCoordinates Coords;
        }

        [Serializable]
        public struct NearbyTileSummary
        {
            public int TotalTiles;
            [ListDrawerSettings(ShowIndexLabels = true, ListElementLabelName = "@Enum.GetName(typeof(SurroundingTileSampler.TileType), (SurroundingTileSampler.TileType)($property.Index))")]
            public int[] TileCount;
            [ListDrawerSettings(ShowIndexLabels = true, ListElementLabelName = "@Enum.GetName(typeof(SurroundingTileSampler.TreeType), (SurroundingTileSampler.TreeType)($property.Index))")]
            public int[] TreeCount;
            [ListDrawerSettings(ShowIndexLabels = true, ListElementLabelName = "@Enum.GetName(typeof(BitCraft.Spacetime.Biome), (BitCraft.Spacetime.Biome)($property.Index))")]
            public int[] BiomeCount;

            public NearbyTileSummary(int totalTiles)
            {
                TotalTiles = totalTiles;
                TileCount = new int[Enum.GetNames(typeof(TileType)).Length];
                TreeCount = new int[Enum.GetNames(typeof(TreeType)).Length];
                BiomeCount = new int[Enum.GetNames(typeof(Biome)).Length];
            }

            public int GetTileCount(TileType type) => TileCount[(int)type];
            public int GetTreeCount(TreeType type) => TreeCount[(int)type];
            public int GetBiomeCount(Biome biome) => BiomeCount[(int)biome];
        }

        [SerializeField]
        private SurroundingTileSamplerSettings settings;

        [BoxGroup("Debugging", VisibleIf = "@UnityEngine.Application.isPlaying")]
        [ShowInInspector]
        private bool debugDraw;

        [BoxGroup("Debugging")]
        [ShowInInspector, InlineProperty, HideLabel]
        public NearbyTileSummary Summary { get; private set; }

        public static SurroundingTileSampler Instance;

        private int Radius => settings.radius;
        private int TilesWithinRadius => 1 + 3 * Radius * (Radius + 1);
        private float TickInterval => settings.tickInterval;

        private NearbyTileData[] CircularData;
        private int circularDataIndex;

        private void Awake()
        {
            Instance = this;
            ResetData();
        }

#if UNITY_EDITOR
        private void Update()
        {
            // For adjusting settings on the fly in editor.
            bool arrayInvalid = CircularData == null || CircularData.Length != TilesWithinRadius;
            if (arrayInvalid)
            {
                ResetData();
                StopAllCoroutines();
                StartCoroutine(CheckTiles());
            }
        }
#endif

        public void Init()
        {
            StartCoroutine(CheckTiles());
        }

        private void ResetData()
        {
            CircularData = new NearbyTileData[TilesWithinRadius];
            Summary = new NearbyTileSummary(TilesWithinRadius);
            circularDataIndex = 0;
        }

        private IEnumerator CheckTiles()
        {
            while (true)
            {
                while (GameInitializer.Shared.IsInitializing) //Player is reconnecting / switching modules
                {
                    yield return null;
                }

                float elapsed = 0;
                int totalTiles = TilesWithinRadius;
                int mostRecentTileIterated = -1;

                var enumerator = SmallHexTile.CoordinatesInRadius(new SmallHexTile(0, 0, Player.Local.FloatCoordinates.Dimension), Radius).GetEnumerator();

                while (elapsed < TickInterval)
                {
                    while (GameInitializer.Shared.IsInitializing || SpacetimeService.conn?.IsActive != true) //Player is reconnecting / switching modules
                    {
                        yield return null;
                    }

                    float percentComplete = elapsed / TickInterval;
                    int tileToIterateUpTo = Mathf.FloorToInt(percentComplete * totalTiles);
                    int tilesToIterate = tileToIterateUpTo - mostRecentTileIterated;

                    for (int i = 0; i < tilesToIterate; i++)
                    {
                        enumerator.MoveNext();
                        var tile = enumerator.Current + Player.Local.FloatCoordinates.ParentSmallTile;
                        AddTileInfoToSummary(tile);
                    }

                    mostRecentTileIterated = tileToIterateUpTo;

                    elapsed += Time.deltaTime;
                    yield return null;
                }

                while (enumerator.MoveNext())
                {
                    while (GameInitializer.Shared.IsInitializing) //Player is reconnecting / switching modules
                    {
                        yield return null;
                    }

                    var tile = enumerator.Current + Player.Local.FloatCoordinates.ParentSmallTile;
                    AddTileInfoToSummary(tile);
                }
            }
        }

        private void OnDrawGizmos()
        {
            if (!debugDraw)
                return;

            if (CircularData == null)
                return;

            foreach (var tile in CircularData)
            {
                if (!tile.Valid)
                    continue;

                var floatTile = new FloatHexTile(new SmallHexTile(tile.Coords));
                Vector3 pos = TerrainChunks.Position(floatTile, true);

                Color sphereCol = tile.Tile switch
                {
                    TileType.Unsupported => Color.gray,
                    TileType.Grass => Color.green,
                    TileType.Sand => Color.yellow,
                    TileType.Water => Color.blue,
                    TileType.Snow => Color.cyan,
                    _ => Color.gray,
                };

                var treeCubeProps = tile.Tree switch
                {
                    TreeType.None => (scale: 0, col: Color.black),
                    TreeType.Sapling => (scale: .5f, col: new Color(0, 1, 0)),
                    TreeType.Young => (scale: .8f, col: new Color(.2f, 1, 0)),
                    TreeType.Mature => (scale: 1.0f, col: new Color(.5f, 1, 0)),
                    _ => (scale: 0, col: Color.black),
                };

                Gizmos.color = sphereCol;
                Gizmos.DrawSphere(pos + Vector3.up * 2, 1);

                Gizmos.color = treeCubeProps.col;
                Gizmos.DrawCube(pos, treeCubeProps.scale * Vector3.one);
            }
        }

        private void AddTileInfoToSummary(SmallHexTile tile)
        {
            var biomeAndTileType = GetTileBiomeAndMaterial(tile);

            var mat = biomeAndTileType.material;
            var tree = GetTreeType(tile);
            var biome = biomeAndTileType.biome;

            var newData = new NearbyTileData() { Valid = true, Tile = mat, Tree = tree, Biome = biome, Coords = tile.Coordinates };

            RemoveOldTileDataFromSummary(CircularData[circularDataIndex]);

            Summary.TileCount[(int)newData.Tile]++;
            Summary.TreeCount[(int)newData.Tree]++;
            Summary.BiomeCount[(int)newData.Biome]++;

            CircularData[circularDataIndex] = newData;
            circularDataIndex = (circularDataIndex + 1) % CircularData.Length;
        }

        private (Biome biome, TileType material) GetTileBiomeAndMaterial(SmallHexTile tile)
        {
            (Biome biome, TileType material) output = new();

            var terrainChunk = TerrainChunks.GetTerrainChunk(tile.ParentLargeTile);
            if (terrainChunk == null)
            {
                output.biome = Biome.Dev;
                output.material = TileType.Unsupported;
            }
            else
            {
                var index = tile.ParentLargeTile.ToOffsetCoordinates();
                output.biome = terrainChunk.GetBiome(index);

                bool water = terrainChunk.IsSubmerged(index);
                if (water)
                {
                    output.material = TileType.Water;
                    return output;
                }
            }


            output.material = output.biome switch
            {
                Biome.Dev => TileType.Unsupported,
                Biome.CalmForest => TileType.Grass,
                Biome.PineWoods => TileType.Grass,
                Biome.SnowyPeaks => TileType.Snow,
                Biome.BreezyPlains => TileType.Grass,
                Biome.AutumnForest => TileType.Grass,
                Biome.Tundra => TileType.Snow,
                Biome.Desert => TileType.Sand,
                Biome.DesertedBeach => TileType.Sand,
                Biome.Swamp => TileType.Grass,
                Biome.Canyon => TileType.Sand,
                Biome.Ocean => TileType.Water,
                Biome.UnchartedOcean => TileType.Water,
                Biome.SafeMeadows => TileType.Grass,
                Biome.Cave => TileType.Unsupported,
                Biome.Jungle => TileType.Grass,
                Biome.Sapwoods => TileType.Grass,
                Biome.TropicalCanopy => TileType.Grass,
                Biome.VolcanicCrag => TileType.Unsupported,
                _ => TileType.Unsupported,
            };



            return output;
        }

        private TreeType GetTreeType(SmallHexTile tile)
        {
            var resource = ResourceState.GetComponentAtLocation(tile)?.Resource;

            if (resource != null)
            {
                if (resource.Tag.Equals("Tree", StringComparison.OrdinalIgnoreCase))
                    return TreeType.Mature;
                if (resource.Tag.Equals("Young Tree", StringComparison.OrdinalIgnoreCase))
                    return TreeType.Young;
                if (resource.Tag.Equals("Sapling", StringComparison.OrdinalIgnoreCase))
                    return TreeType.Sapling;
            }
            return TreeType.None;
        }

        private void RemoveOldTileDataFromSummary(NearbyTileData oldData)
        {
            if (!oldData.Valid)
                return;

            Summary.TileCount[(int)oldData.Tile]--;
            Summary.TreeCount[(int)oldData.Tree]--;
            Summary.BiomeCount[(int)oldData.Biome]--;
        }
    }
}