using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using BitCraft.Spacetime;
using SpacetimeDB;
using System.Drawing;
using BitCraft.VFX;
using Unity.Entities.UniversalDelegates;

namespace BitCraft
{
    public class WindMapOverlayManager : MonoBehaviour
    {
        public static WindMapOverlayManager Instance { get; private set; }

        [Serializable]
        public struct ZoomDefinition
        {
            public float MaxOrthoZoom;
            public int ArrowsPerChunkSqrt;
        }

        public ZoomDefinition[] ZoomLevels;

        public GameObject ArrowPrefab;

        private struct ZoomData
        {
            public ZoomDefinition Def;
            public int MaxObservableChunks;
            public Mesh GeneratedMesh;
            public Material InstancedMaterial;
            public GameObject Obj;
        }
        private ZoomData[] Data;
        private Transform[] Objs;

        private float PrevZoom;
        private float PrevAspectRatio;
        private int PrevZoomIndex = -1;

        public bool Initialized => Data != null;

        private Transform PoolParent { get; set; }
        const int POOL_CAPACITY = 11050;
        List<GameObject> Pool = new(POOL_CAPACITY);

        private int PrevVisibleChunksCount;
        private ChunkCoordinates PrevBottomLeftChunk;
        private int VisibleArrows;

        private void Awake()
        {
            if (Instance != null)
            {
                Log.Error("Only one instance of WindMapOverlayManager should ever exist");
                Destroy(gameObject);
                return;
            }

            Instance = this;
            ZoomLevels = ZoomLevels.OrderByDescending(v => v.MaxOrthoZoom).ToArray();
        }

        public void Initialize()
        {
            if (Initialized)
            {
                return;
            }

            if (SpacetimeService.conn.Db.WindParamsDesc.Count == 0)
            {
                enabled = false;
                return;
            }

            Data = new ZoomData[ZoomLevels.Length];
            Objs = new Transform[ZoomLevels.Length];
            for (int i = 0; i < ZoomLevels.Length; i++)
            {
                Data[i].Def = ZoomLevels[i];
            }

            #region Mesh
            var arrowWidthDiv2 = 15;
            var arrowHeight = 200;
            var verts = new Vector3[4];
            var uv0 = new Vector2[4];
            var indices = new int[6];

            verts[0] = new Vector3(0, 0, -arrowWidthDiv2);
            verts[1] = new Vector3(arrowHeight, 0, -arrowWidthDiv2);
            verts[2] = new Vector3(arrowHeight, 0, arrowWidthDiv2);
            verts[3] = new Vector3(0, 0, arrowWidthDiv2);

            uv0[0] = new Vector2(0, 0);
            uv0[1] = new Vector2(1, 0);
            uv0[2] = new Vector2(1, 1);
            uv0[3] = new Vector2(0, 1);

            indices[0] = 3;
            indices[1] = 1;
            indices[2] = 0;
            indices[3] = 2;
            indices[4] = 1;
            indices[5] = 3;

            Mesh m = new Mesh();
            m.name = "WindArrow";
            m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(verts);
            m.SetUVs(0, uv0);
            m.SetIndices(indices, MeshTopology.Triangles, 0);
            m.UploadMeshData(true);
            ArrowPrefab.GetComponent<MeshFilter>().sharedMesh = m;
            #endregion

            PoolParent = new GameObject("Pool").transform;
            PoolParent.parent = transform;
            PoolParent.localPosition = Vector3.zero;

            CameraController.Instance.OnMap += Instance_OnMap;
            UserPrefs.ShowWind.ValueChanged += ShowWind_OnValueChanged;
        }

        private void Instance_OnMap(bool showMap) => gameObject.SetActive(UserPrefs.ShowWind && showMap);

        private void ShowWind_OnValueChanged(bool value) => gameObject.SetActive(CameraController.Instance.ShowingMap && value);

        private void Update()
        {
            if (!Initialized) return;

            var region = WorldRegionState.Region;
            if (region == null) return;

            var floatOrigin = FloatingOriginManager.Offset.Data;

            #region Update arrow positions
            //Find visible chunk that's most bottom-left
            var camera = Camera.main;
            var orthoH = CameraController.Instance.MapSize;
            var orthoW = orthoH * camera.aspect;
            var bottomLeft = camera.transform.position - new Vector3(orthoW, 0, orthoH);
            var largeTile = LargeHexTile.FromPosition(bottomLeft, 0);
            var chunk = largeTile.ChunkCoordinates;
            var visibleChunks = OrthoChunks(orthoH, camera.aspect);
            var visibleChunksCount = visibleChunks.x * visibleChunks.y;

            var zoomIndex = 0;
            for (int i = 0; i < ZoomLevels.Length; i++)
            {
                if (orthoH < ZoomLevels[i].MaxOrthoZoom)
                {
                    zoomIndex = i;
                }
            }

            if (chunk != PrevBottomLeftChunk || PrevVisibleChunksCount != visibleChunksCount || PrevZoomIndex != zoomIndex)
            {
                for (int i = visibleChunksCount; i < Pool.Count; i++)
                {
                    GetFromPool(i).SetActive(false);
                }

                var arrowsPerChunk = ZoomLevels[zoomIndex].ArrowsPerChunkSqrt;
                float stride = 1f / arrowsPerChunk;
                int j = 0;
                for (int x = 0; x < visibleChunks.x; x++)
                {
                    for (int y = 0; y < visibleChunks.y; y++)
                    {
                        var chunkCoordinates = new ChunkCoordinates((short)(chunk.X + x), (short)(chunk.Z + y), Dimensions.OVERWORLD);
                        var visible = chunkCoordinates.X >= 0 && chunkCoordinates.X < region.WorldWidthChunks &&
                                      chunkCoordinates.Z >= 0 && chunkCoordinates.Z < region.WorldHeightChunks;

                        for (int cx = 0; cx < arrowsPerChunk; cx++)
                        {
                            for (int cz = 0; cz < arrowsPerChunk; cz++)
                            {
                                var obj = GetFromPool(j);
                                obj.SetActive(visible);
                                obj.transform.localPosition = floatOrigin + new Vector3((chunk.X + x + (cx + 0.5f) * stride) * HexMetrics.ChunkWidth, 0, (chunk.Z + y + (cz + 0.5f) * stride) * HexMetrics.ChunkHeight);
                                j++;
                            }
                        }
                    }
                }
                VisibleArrows = j;

                PrevVisibleChunksCount = visibleChunksCount;
                PrevBottomLeftChunk = chunk;
                PrevZoomIndex = zoomIndex;
            }
            #endregion

            //Update rotation
            var time = (ulong)ServerTime.CurrentTime;
            for (int i = 0; i < VisibleArrows; i++)
            {
                var obj = GetFromPool(i);
                var pos = obj.transform.position;
                var wind = WindSystem.Sample(pos.x - floatOrigin.x, pos.z - floatOrigin.z, time);
                obj.transform.rotation = Quaternion.Euler(0, -wind * Mathf.Rad2Deg, 0);
            }
        }

        private GameObject GetFromPool(int index)
        {
            if (index < Pool.Count)
            {
                return Pool[index];
            }
            
            var obj = Instantiate(ArrowPrefab, PoolParent);
            obj.SetActive(false);
            Pool.Add(obj);

            return obj;
        }

        private static Vector2Int OrthoChunks(float orthoH, float aspectRatio)
        {
            var orthoW = orthoH * aspectRatio;
            int w = (int)(orthoW * 2 / HexMetrics.ChunkWidth + 2);
            int h = (int)(orthoH * 2 / HexMetrics.ChunkHeight + 2);
            return new Vector2Int(w, h);
        }

        private static int MaxChunksAtOrtho(float orthoH, float aspectRatio)
        {
            var size = OrthoChunks(orthoH, aspectRatio);
            return size.x * size.y;
        }

        //private void OnGUI()
        //{
        //    var ortho = CameraController.Instance.MapSize;
        //    var aspect = Camera.main.aspect;
        //    GUI.Label(new Rect(0, 0, 100, 100), $"{ortho} - {MaxChunksAtOrtho(ortho, aspect)}");
        //}



        //Shader code that I couldn't get to work before going on vacation
        /*
        [Serializable]
        public struct ZoomDefinition
        {
            public float MaxOrthoZoom;
            public int ArrowsPerChunkSqrt;
            public Vector2 ArrowSize;
        }

        public ZoomDefinition[] ZoomLevels;

        public Material MeshMaterial;

        private struct ZoomData
        {
            public ZoomDefinition Def;
            public int MaxObservableChunks;
            public Mesh GeneratedMesh;
            public Material InstancedMaterial;
            public GameObject Obj;
        }
        private ZoomData[] Data;
        private Transform[] Objs;

        private float PrevZoom;
        private float PrevAspectRatio;

        private static ComputeBuffer CbNoisePerm, CbNoisePermGrad4, CbNoiseLookup4DHashToChainIndex, CbNoiseLookup4DIndexChain, CbNoiseLookup4DValuesD, CbNoiseLookup4DValuesSb;
        private static ComputeBuffer CbWindScaleWeight, CbWindCyclePhase;
        private static float[] WindCyclePhases;
        private static WindParamsDesc[] WindDesc;

        public bool Initialized => Data != null;

        private void Awake()
        {
            if (Instance != null)
            {
                Log.Error("Only one instance of WindMapOverlayManager should ever exist");
                Destroy(gameObject);
                return;
            }

            Instance = this;
            ZoomLevels = ZoomLevels.OrderBy(v => v.MaxOrthoZoom).ToArray();
        }

        public void Initialize()
        {
            if (Initialized)
            {
                return;
            }

            if (SpacetimeService.conn.Db.WindParamsDesc.Count == 0)
            {
                enabled = false;
                return;
            }

            (CbNoisePerm, CbNoisePermGrad4, CbNoiseLookup4DHashToChainIndex, CbNoiseLookup4DIndexChain, CbNoiseLookup4DValuesD, CbNoiseLookup4DValuesSb) = WindSystem.Noise.CreateShaderBuffers4D();
            CreateStaticDataShaderParams();

            Data = new ZoomData[ZoomLevels.Length];
            Objs = new Transform[ZoomLevels.Length];
            for (int i = 0; i < ZoomLevels.Length; i++)
            {
                Data[i].Def = ZoomLevels[i];
            }

            InitializeInternal();
            GameInitializer.OnSubscriptionsLoaded += GameInitializer_OnSubscriptionsLoaded;
        }

        private void GameInitializer_OnSubscriptionsLoaded()
        {
            SpacetimeService.conn.Db.WindParamsDesc.OnInsert += (a, b) => CreateStaticDataShaderParams();
            SpacetimeService.conn.Db.WindParamsDesc.OnUpdate += (a, b, c) => CreateStaticDataShaderParams();
            SpacetimeService.conn.Db.WindParamsDesc.OnDelete += (a, b) => CreateStaticDataShaderParams();
        }

        private void CreateStaticDataShaderParams()
        {
            CbWindScaleWeight?.Dispose();
            CbWindCyclePhase?.Dispose();

            WindDesc = SpacetimeService.conn.Db.WindParamsDesc.Iter().ToArray();
            var windOctaves = WindDesc.Length;
            float[] scaleWeight = new float[windOctaves * 2];
            for (int i = 0; i < windOctaves; i++)
            {
                var octave = WindDesc[i];
                scaleWeight[i * 2 + 0] = (float)octave.Scale;
                scaleWeight[i * 2 + 1] = (float)octave.Weight;
            }
            CbWindScaleWeight = new ComputeBuffer(windOctaves, sizeof(float) * 2);
            CbWindScaleWeight.SetData(scaleWeight);

            WindCyclePhases = new float[windOctaves * 2];
            CbWindCyclePhase = new ComputeBuffer(windOctaves, sizeof(float) * 2);
            CbWindCyclePhase.SetData(WindCyclePhases);

            if (Data != null)
            {
                foreach (var obj in Data)
                {
                    obj.InstancedMaterial.SetBuffer("_WindScaleWeight", CbWindScaleWeight);
                    obj.InstancedMaterial.SetBuffer("_WindCyclePhase", CbWindCyclePhase);
                }
            }
        }

        private static Vector3[] CameraFrustumCorners = new Vector3[4];

        private void InitializeInternal()
        {
            var aspectRatio = Camera.main.aspect;
            for (int i = 0; i < Data.Length; i++)
            {
                var d = Data[i];
                if (d.MaxObservableChunks != MaxChunksAtOrtho(d.Def.MaxOrthoZoom, aspectRatio))
                {
                    if (d.GeneratedMesh != null)
                    {
                        GameObject.Destroy(d.GeneratedMesh);
                        d.GeneratedMesh = null;
                    }
                    GenerateMesh(ref d);

                    if (d.InstancedMaterial == null)
                    {
                        var mat = d.InstancedMaterial = Instantiate(MeshMaterial);
                        SetMaterialParameters(mat);
                    }

                    if (d.Obj == null)
                    {
                        var obj = d.Obj = new GameObject("WindOverlay" + d.Def.ArrowsPerChunkSqrt);
                        obj.layer = LayerMask.NameToLayer("Map");
                        obj.transform.parent = transform;
                        obj.AddComponent<MeshFilter>().sharedMesh = d.GeneratedMesh;
                        var mr = obj.AddComponent<MeshRenderer>();
                        mr.sharedMaterial = d.InstancedMaterial;
                        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        mr.staticShadowCaster = false;
                        mr.allowOcclusionWhenDynamic = false;

                        Objs[i] = obj.transform;
                    }
                    d.Obj.GetComponent<MeshFilter>().sharedMesh = d.GeneratedMesh;

                    Data[i] = d;
                }
            }
            PrevAspectRatio = aspectRatio;
        }

        private void SetMaterialParameters(Material mat)
        {
            mat.SetBuffer("_NoisePerm", CbNoisePerm);
            mat.SetBuffer("_NoisePermGrad4", CbNoisePermGrad4);
            mat.SetBuffer("_NoiseLookup4DHashToChainIndex", CbNoiseLookup4DHashToChainIndex);
            mat.SetBuffer("_NoiseLookup4DIndexChain", CbNoiseLookup4DIndexChain);
            mat.SetBuffer("_NoiseLookup4DValuesD", CbNoiseLookup4DValuesD);
            mat.SetBuffer("_NoiseLookup4DValuesSb", CbNoiseLookup4DValuesSb);
            
            mat.SetBuffer("_WindScaleWeight", CbWindScaleWeight);
            mat.SetBuffer("_WindCyclePhase", CbWindCyclePhase);

            mat.SetVector("_OriginOffset", FloatingOriginManager.Offset.Data);
        }

        private static Vector2Int OrthoChunks(float orthoH, float aspectRatio)
        {
            var orthoW = orthoH * aspectRatio;
            int w = (int)(orthoW * 2 / HexMetrics.ChunkWidth + 2);
            int h = (int)(orthoH * 2 / HexMetrics.ChunkHeight + 2);
            return new Vector2Int(w, h);
        }

        private static int MaxChunksAtOrtho(float orthoH, float aspectRatio)
        {
            var size = OrthoChunks(orthoH, aspectRatio);
            return size.x * size.y;
        }

        public static List<Vector2> Pivots = new List<Vector2>();
        private static void GenerateMesh(ref ZoomData data)
        {
            var def = data.Def;
            var size = OrthoChunks(def.MaxOrthoZoom, Camera.main.aspect);
            var chunkCount = size.x * size.y;
            var arrowCount = chunkCount * def.ArrowsPerChunkSqrt * def.ArrowsPerChunkSqrt;

            var arrowWidthDiv2 = def.ArrowSize.x / 2;
            var arrowHeight = def.ArrowSize.y;
            var verts = new Vector3[arrowCount * 4];
            var uv0 = new Vector2[arrowCount * 4]; //Texture UV
            var uv1 = new Vector2[arrowCount * 4]; //Arrow pivot
            var indices = new int[arrowCount * 6];
            Pivots.Clear();
            for (int i = 0; i < arrowCount; i++)
            {
                int x = i % size.x;
                int z = i / size.x;
                //TODO ArrowsPerChunkSqrt

                var center = new Vector3(x * HexMetrics.ChunkWidth + HexMetrics.ChunkWidth / 2, 0, z * HexMetrics.ChunkHeight + HexMetrics.ChunkHeight / 2);
                verts[i * 4 + 0] = center + new Vector3(0, 0, -arrowWidthDiv2);
                verts[i * 4 + 1] = center + new Vector3(arrowHeight, 0, -arrowWidthDiv2);
                verts[i * 4 + 2] = center + new Vector3(arrowHeight, 0, arrowWidthDiv2);
                verts[i * 4 + 3] = center + new Vector3(0, 0, arrowWidthDiv2);

                uv0[i * 4 + 0] = new Vector2(0, 0);
                uv0[i * 4 + 1] = new Vector2(1, 0);
                uv0[i * 4 + 2] = new Vector2(1, 1);
                uv0[i * 4 + 3] = new Vector2(0, 1);

                Pivots.Add(center.xz());
                uv1[i * 4 + 0] = uv1[i * 4 + 1] = uv1[i * 4 + 2] = uv1[i * 4 + 3] = center.xz();

                indices[i * 6 + 0] = i * 4 + 3;
                indices[i * 6 + 1] = i * 4 + 1;
                indices[i * 6 + 2] = i * 4 + 0;
                indices[i * 6 + 3] = i * 4 + 2;
                indices[i * 6 + 4] = i * 4 + 1;
                indices[i * 6 + 5] = i * 4 + 3;
            }

            Mesh m = new Mesh();
            m.name = "WindOverlay" + def.ArrowsPerChunkSqrt;
            m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(verts);
            m.SetUVs(0, uv0);
            m.SetUVs(1, uv1);
            m.SetIndices(indices, MeshTopology.Triangles, 0);
            m.UploadMeshData(true);
            data.GeneratedMesh = m;
            data.MaxObservableChunks = chunkCount;
        }

        void LateUpdate()
        {
            if (!Initialized)
            {
                return;
            }

            if (PrevAspectRatio != Camera.main.aspect)
            {
                InitializeInternal(); //We may need to resize arrow meshes
            }

            //Uncomment for shader hot reloading
            for (int i = 0; i < Data.Length; i++)
            {
                SetMaterialParameters(Data[i].InstancedMaterial);
            }

            #region Update phase value in shader
            var windOctaves = WindDesc.Length;
            for (int i = 0; i < windOctaves; i++)
            {
                var octave = WindDesc[i];
                var (x, z) = WindSystem.GetWindPhase(octave);
                WindCyclePhases[i * 2 + 0] = (float)x;
                WindCyclePhases[i * 2 + 1] = (float)z;
            }
            CbWindCyclePhase.SetData(WindCyclePhases);

            for (int i = 0; i < Data.Length; i++)
            {
                //Phase uses very large numbers (unix ms), so we can't calculate it in shader
                Data[i].InstancedMaterial.SetBuffer("_WindCyclePhase", CbWindCyclePhase);
                Data[i].InstancedMaterial.SetBuffer("_WindScaleWeight", CbWindScaleWeight);
                Data[i].InstancedMaterial.SetVector("_OriginOffset", FloatingOriginManager.Offset.Data);
            }
            #endregion

            #region Update mesh position
            //Find visible chunk that's most bottom-left
            var camera = Camera.main;
            var orthoH = CameraController.Instance.MapSize;
            var orthoW = orthoH * camera.aspect;
            var bottomLeft = camera.transform.position - new Vector3(orthoW, 0, orthoH);
            var largeTile = LargeHexTile.FromPosition(bottomLeft, 0);
            var chunk = largeTile.ChunkCoordinates;

            //Calculate mesh anchor
            var pos = FloatingOriginManager.Offset.Data + new Vector3(Mathf.Max(0, chunk.X) * HexMetrics.ChunkWidth, 0, Mathf.Max(0, chunk.Z) * HexMetrics.ChunkHeight);
            foreach (var t in Objs)
            {
                t.localPosition = pos;
            }
            #endregion
        }

        private void OnGUI()
        {
            //var ortho = CameraController.Instance.MapSize;
            //var aspect = Camera.main.aspect;
            //GUI.Label(new Rect(0, 0, 100, 100), $"{ortho} - {MaxChunksAtOrtho(ortho, aspect)}");
        }
        */
    }
}
