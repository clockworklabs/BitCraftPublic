using System;
using System.Linq;
using BitCraft.Spacetime;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.VFX
{
    public class RegionBoundaryVfxManager : MonoBehaviour
    {
        private static readonly int PlayerPosShaderId = Shader.PropertyToID("_PlayerPos");

        [SerializeField]
        private GameObject boundaryPrefab;

        public enum Direction
        {
            North, South, East, West
        }

        private bool _boundariesDirty;
        private RegionBoundaryVfx[] _boundaryVfxs;
        private int[] _chunkBoundaries;

        private void Start()
        {
            enabled = false;
            SpacetimeService.OnConnect += OnConnected;
        }

        private void Update()
        {
            if (Player.Local != null)
            {
                Shader.SetGlobalVector(PlayerPosShaderId, Player.Local.transform.position);
            }

            if (!_boundariesDirty)
            {
                return;
            }
            _boundariesDirty = false;

            var shouldBeActive = new bool[4];
            if (Dimensions.CurrentDimensionId == Dimensions.OVERWORLD)
            {
                foreach (var chunk in SpacetimeService.conn.Db.TerrainChunkState.Iter())
                {
                    if (chunk.ChunkZ == _chunkBoundaries[(int)Direction.North])
                    {
                        shouldBeActive[(int)Direction.North] = true;
                    }
                    if (chunk.ChunkZ == _chunkBoundaries[(int)Direction.South])
                    {
                        shouldBeActive[(int)Direction.South] = true;
                    }
                    if (chunk.ChunkX == _chunkBoundaries[(int)Direction.East])
                    {
                        shouldBeActive[(int)Direction.East] = true;
                    }
                    if (chunk.ChunkX == _chunkBoundaries[(int)Direction.West])
                    {
                        shouldBeActive[(int)Direction.West] = true;
                    }
                }
            }

            for (var dir = 0; dir < 4; dir++)
            {
                var isActive = _boundaryVfxs[dir].gameObject.activeSelf;

                if (isActive != shouldBeActive[dir])
                {
                    _boundaryVfxs[dir].Activate(shouldBeActive[dir]);
                }
            }
        }

        private void OnConnected(DbConnection arg1, Identity arg2, string arg3)
        {
            SpacetimeService.OnConnect -= OnConnected;
            SpacetimeService.conn.Db.WorldRegionState.OnInsert += OnWorldRegionStateReceived;
        }

        private void OnWorldRegionStateReceived(EventContext context, WorldRegionState row)
        {
            SpacetimeService.conn.Db.WorldRegionState.OnInsert -= OnWorldRegionStateReceived;

            _chunkBoundaries = new int[4];
            _chunkBoundaries[(int)Direction.North] = row.RegionMaxChunkZ;
            _chunkBoundaries[(int)Direction.South] = row.RegionMinChunkZ;
            _chunkBoundaries[(int)Direction.East] = row.RegionMaxChunkX;
            _chunkBoundaries[(int)Direction.West] = row.RegionMinChunkX;

            _boundaryVfxs = new RegionBoundaryVfx[4];
            for (int i = 0; i < 4; i++)
            {
                var dir = (Direction)i;
                _boundaryVfxs[i] = Instantiate(boundaryPrefab, transform).GetComponent<RegionBoundaryVfx>();
                _boundaryVfxs[i].Activate(false);
                _boundaryVfxs[i].Init(dir);
            }

            SpacetimeService.conn.Db.TerrainChunkState.OnInsert += OnTerrainChunkInsert;
            SpacetimeService.conn.Db.TerrainChunkState.OnDelete += OnTerrainChunkDelete;

            enabled = true;
        }

        private void OnTerrainChunkDelete(EventContext context, TerrainChunkState row)
        {
            _boundariesDirty = true;
        }

        private void OnTerrainChunkInsert(EventContext context, TerrainChunkState row)
        {
            _boundariesDirty = true;
        }
    }
}