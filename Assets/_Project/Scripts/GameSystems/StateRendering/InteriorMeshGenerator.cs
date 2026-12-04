using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.GameSystems.AssetManagement;
using UnityEngine;

namespace BitCraft
{
    public class InteriorMeshGenerator : MonoBehaviour
    {
        public static InteriorMeshGenerator Instance { get; private set; }

        public Material DefaultFloorMaterial;
        public Material DefaultWallMaterial;

        const int ELEVATION = 20;

        public GameObject CurrentObject;
        public Mesh CurrentFloorMesh;
        public Mesh CurrentWallMesh;

        private LayerMask TerrainLayer;



        private void Awake()
        {
            Instance = this;
            TerrainLayer = LayerMask.NameToLayer("Terrain");
        }

        private void OnEnable()
        {
            FloatingOriginManager.OriginShifted += OnOriginShifted;
        }

        private void OnDisable()
        {
            FloatingOriginManager.OriginShifted -= OnOriginShifted;
        }

        private void OnOriginShifted(Vector3 offsetDelta)
        {
            if (CurrentObject != null)
            {
                CurrentObject.transform.position += offsetDelta;
            }
        }

        public void DestroyCurrentObjects()
        {
            if (CurrentObject != null)
            {
                Destroy(CurrentObject);
                CurrentObject = null;
            }
            if (CurrentFloorMesh != null)
            {
                Destroy(CurrentFloorMesh);
                CurrentFloorMesh = null;
            }
            if (CurrentWallMesh != null)
            {
                Destroy(CurrentWallMesh);
                CurrentWallMesh = null;
            }
        }

        public GameObject CreateGameObjectForCurrentDimension(System.Action onFinishedCallback = null)
        {
            DimensionDescriptionState dimensionDesc = Dimensions.CurrentDimension;
            if (dimensionDesc == null || dimensionDesc.DimensionType == DimensionType.Overworld)
            {
                onFinishedCallback?.Invoke();
                return null;
            }

            var go = new GameObject("Interior");
            go.transform.position = FloatingOriginManager.Offset.Data;

            InteriorInstanceDesc interiorInstance = InteriorInstanceDesc.Get(dimensionDesc.InteriorInstanceId);
            InteriorShapeDesc interiorShape = InteriorShapeDesc.Get(interiorInstance.InteriorShapeId);
            int minX = interiorShape.MinX;
            int minZ = interiorShape.MinZ;
            int asyncLoads = 1; //Start this at 1 so that callback doesn't get called until this method finishes processing all meshes

            void onAsyncLoadFinished()
            {
                asyncLoads--;
                if (asyncLoads == 0)
                {
                    onFinishedCallback?.Invoke();
                }
            }

            if (!string.IsNullOrEmpty(interiorInstance.InteriorModel))
            {
                asyncLoads++;
                AddressableAssetsManager.LoadInterior(interiorInstance.InteriorModel, prefab =>
                {
                    if (prefab == null)
                    {
                        Debug.LogError($"Failed to load interior prefab '{interiorInstance.InteriorModel}'");
                        return;
                    }
                    //The interior can be torn down while the addressable is still loading
                    if (go == null)
                    {
                        return;
                    }
                    var model = Instantiate(prefab, go.transform);
                    var coord = new SmallHexTile(new OffsetCoordinates(-minX, -minZ, 0)).ToCenterPosition(ELEVATION, addFloatingOriginOffset: false);
                    model.transform.localPosition = coord;
                    onAsyncLoadFinished();
                });
            }

            if (interiorInstance.GenerateFloorMesh || interiorInstance.GenerateWallsMesh)
            {
                var footprint = interiorShape.Footprint.Select((a) => new SmallHexTile(new OffsetCoordinates(a.X - minX, a.Z - minZ, Dimensions.CurrentDimensionId))).ToList();

                if (interiorInstance.GenerateFloorMesh)
                {
                    var floorMesh = HexMeshGenerator.GenerateFloorMesh(footprint, ELEVATION, addFloatingOriginOffset: false);
                    var floorObject = new GameObject("InteriorFloor");
                    floorObject.layer = TerrainLayer;
                    floorObject.transform.SetParent(go.transform, false);
                    floorObject.AddComponent<MeshFilter>().sharedMesh = floorMesh;
                    floorObject.AddComponent<MeshCollider>();
                    var mr = floorObject.AddComponent<MeshRenderer>();
                    if (!string.IsNullOrEmpty(interiorInstance.FloorMaterial))
                    {
                        asyncLoads++;
                        AddressableAssetsManager.LoadMaterial(interiorInstance.FloorMaterial, mat =>
                        {
                            if (mat == null)
                            {
                                Debug.LogError($"Failed to load material '{interiorInstance.FloorMaterial}'");
                                mat = DefaultFloorMaterial;
                            }
                            mr.sharedMaterial = mat;
                            onAsyncLoadFinished();
                        });
                    }
                    else
                    {
                        mr.sharedMaterial = DefaultFloorMaterial;
                    }
                    CurrentFloorMesh = floorMesh;
                }

                if (interiorInstance.GenerateWallsMesh)
                {
                    var wallMesh = HexMeshGenerator.GenerateWallMesh(footprint, new HexMeshGenerator.WallGenerationSettings()
                    {
                        WallHeight = 19f,
                        DistanceFromTileCenterMultiplierOutside = 1f,
                        DistanceFromTileCenterMultiplierHole = 1f,
                        UvScaleX = 0.2f,
                        ReverseTriangles = true,
                        InvertHoleWalls = false,
                        DontGenerateInteriorWalls = true,
                        GenerateNormals = true,
                        ExcludeFloatingOriginOffset = true,
                    });
                    var wallObject = new GameObject("InteriorWall");
                    wallObject.transform.SetParent(go.transform, false);
                    wallObject.AddComponent<MeshFilter>().sharedMesh = wallMesh;
                    var mr = wallObject.AddComponent<MeshRenderer>();
                    if (!string.IsNullOrEmpty(interiorInstance.WallMaterial))
                    {
                        asyncLoads++;
                        AddressableAssetsManager.LoadMaterial(interiorInstance.WallMaterial, mat =>
                        {
                            if (mat == null)
                            {
                                Debug.LogError($"Failed to load material '{interiorInstance.WallMaterial}'");
                                mat = DefaultWallMaterial;
                            }
                            mr.sharedMaterial = mat;
                            onAsyncLoadFinished();
                        });
                    }
                    else
                    {
                        mr.sharedMaterial = DefaultWallMaterial;
                    }
                    CurrentWallMesh = wallMesh;
                }
            }

            CurrentObject = go;
            onAsyncLoadFinished();
            return go;
        }

    }
}
