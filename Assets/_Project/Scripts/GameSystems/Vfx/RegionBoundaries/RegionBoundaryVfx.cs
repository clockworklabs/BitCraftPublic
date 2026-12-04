using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.VFX
{
    public class RegionBoundaryVfx : MonoBehaviour
    {
        [SerializeField]
        private MeshFilter meshFilter;
        
        [SerializeField]
        private MeshRenderer meshRenderer;
        
        private RegionBoundaryVfxManager.Direction _side;
        private Mesh _mesh;
        
        public void Init(RegionBoundaryVfxManager.Direction side)
        {
            _side = side;
            Regenerate();
        }

        public void Activate(bool activate)
        {
            gameObject.SetActive(activate);
            if (activate)
            {
                OriginShifted(Vector3.zero);
            }
        }

        private void OnEnable()
        {
            FloatingOriginManager.OriginShifted += OriginShifted;
        }
        
        private void OnDisable()
        {
            FloatingOriginManager.OriginShifted -= OriginShifted;
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                Destroy(_mesh);
            }
        }

        private void OriginShifted(Vector3 offsetdelta)
        {
            transform.position = FloatingOriginManager.Offset.Data;
        }

        [Button]
        private void Regenerate()
        {
            if (_mesh != null)
            {
                Destroy(_mesh);
            }
            
            _mesh = GenerateMesh();
            meshFilter.sharedMesh = _mesh;
        }

        private Mesh GenerateMesh()
        {
            var vec = new List<Vector3>(4);
            var ind = new List<int>(12);
            var uvs = new List<Vector2>(4);
            
            var botLeftCoords = TerrainChunks.GetMinLargeTileCoordsInRegion() - new OffsetCoordinates(1, 1, Dimensions.OVERWORLD);
            var topRightCoords = TerrainChunks.GetMaxLargeTileCoordsInRegion() + new OffsetCoordinates(1, 1, Dimensions.OVERWORLD);
            var topLeftCoords = new OffsetCoordinates(botLeftCoords.X, topRightCoords.Z, topRightCoords.Dimension);
            var botRightCoords = new OffsetCoordinates(topRightCoords.X, botLeftCoords.Z, topRightCoords.Dimension);
            
            var botLeft = LargeHexTile.FromOffsetCoordinates(botLeftCoords);
            var botRight = LargeHexTile.FromOffsetCoordinates(botRightCoords);
            var topLeft = LargeHexTile.FromOffsetCoordinates(topLeftCoords);
            var topRight = LargeHexTile.FromOffsetCoordinates(topRightCoords);

            Vector3 v1, v2, v3, v4;

            switch (_side)
            {
                case RegionBoundaryVfxManager.Direction.North:
                    v1 = topLeft.ToCenterPosition();
                    v2 = v1 + Vector3.up * 500;
                    v4 = topRight.ToCenterPosition();
                    v3 = v4 + Vector3.up * 500;
                    break;
                case RegionBoundaryVfxManager.Direction.South:
                    v1 = botRight.ToCenterPosition();
                    v2 = v1 + Vector3.up * 500;
                    v4 = botLeft.ToCenterPosition();
                    v3 = v4 + Vector3.up * 500;
                    break;
                case RegionBoundaryVfxManager.Direction.East:
                    v1 = topRight.ToCenterPosition();
                    v2 = v1 + Vector3.up * 500;
                    v4 = botRight.ToCenterPosition();
                    v3 = v4 + Vector3.up * 500;
                    break;
                case RegionBoundaryVfxManager.Direction.West:
                    v1 = botLeft.ToCenterPosition();
                    v2 = v1 + Vector3.up * 500;
                    v4 = topLeft.ToCenterPosition();
                    v3 = v4 + Vector3.up * 500;
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            
            vec.Add(v1);
            vec.Add(v2);
            vec.Add(v3);
            vec.Add(v4);

            var sideLength = Vector3.Distance(v1, v4);
            uvs.Add(new Vector2(0, 0));
            uvs.Add(new Vector2(0, 500));
            uvs.Add(new Vector2(sideLength, 500));
            uvs.Add(new Vector2(sideLength, 0));
            
            // Front Quad
            ind.Add(0);
            ind.Add(1);
            ind.Add(2);
            ind.Add(2);
            ind.Add(3);
            ind.Add(0);
            
            // Back Quad
            ind.Add(1);
            ind.Add(0);
            ind.Add(2);
            ind.Add(2);
            ind.Add(0);
            ind.Add(3);

            var mesh = new Mesh();
            mesh.SetVertices(vec);
            mesh.SetUVs(0, uvs);
            mesh.SetIndices(ind, MeshTopology.Triangles, 0);
            mesh.Optimize();
            mesh.OptimizeReorderVertexBuffer();
            mesh.OptimizeIndexBuffers();
            return mesh;
        }
    }
}