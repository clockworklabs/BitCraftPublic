using System.Collections.Generic;
using System.Linq;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Building;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Managed;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft._Project.Tools.WorldGenDOTS.Jobs;
using BitCraft._Project.Tools.WorldGenDOTS.System;
using BitCraft.WorldGeneration_4_0;
using Noise;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Tests
{
    [ExecuteInEditMode]
    public partial class X_WorldGenTests : MonoBehaviour
    {
        private bool _testing;
        public bool Testing => _testing;

        private bool _initialized;

        /// <summary>
        /// 
        /// </summary>
        public WorldDefinition WorldDefinition;
        public HexGraph<WorldGraph.TerrainNode> TerrainGraph;
        public HexGraph<WorldGraph.EntityNode> EntityGraph;


        /// <summary>
        /// See <see cref="WorldDefinition"/> Step
        /// </summary>
        public int WorldDefinitionStep = 5;

        public int BiomesMapDefinitionStep => WorldDefinitionStep * 6;

        /// <summary>
        /// Batch size for parallel jobs.
        /// </summary>
        public int ParallelForBatchSize = 1;

        /// <summary>
        /// DOTS
        /// </summary>
        public X_WorldGenInfo WorldGenInfo;

        /// <summary>
        /// Whether or not to use code modifications.
        /// </summary>
        public bool UseOptimizations;

        /// <summary>
        /// Whether or not to verify data (standard -> DOTS)
        /// </summary>
        public bool VerifyData;

        /// <summary>
        /// Whether or not to fix the consistency of certain steps.
        /// DOTS can and does produce slightly different results, which aren't necessarily wrong.
        /// This fixes previous steps in order to test the current step against consistent data.
        /// </summary>
        public bool FixConsistency;

        /// <summary>
        /// Toggles for generating separately.
        /// </summary>
        public bool Generate_Managed;
        public bool Generate_DOTS;

        /// <summary>
        /// Toggles for drawing separately.
        /// </summary>
        public bool DrawMap_DOTS;
        public bool DrawMap_Managed;

        public List<GameObject> BuildingObjects_DOTS;
        public List<GameObject> BuildingObjects_MG;

        public GameObject BuildingObjectsContainer_DOTS;
        public GameObject BuildingObjectsContainer_MG;

        public GameObject BuildingObjectPrefab;
        public GameObject BuildingFootprintObjectPrefab;

        public bool UseWorldPositions;

        public void OnEnable()
        {
            Reset();
        }

        public void OnDestroy()
        {
            Shutdown();
        }

        /// <summary>
        /// 
        /// </summary>
        public void Reset()
        {
            Shutdown();
            Initialize();
            _testing = false;
        }

        /// <summary>
        /// 
        /// </summary>
        private void Initialize()
        {
            X_Noise.Initialize();
            InitializeSimplex();
            Initialize(WorldDefinition);
        }

        /// <summary>
        /// 
        /// </summary>
        public void GenerateWorld_DOTS()
        {
#if UNITY_EDITOR
            InitializeTest("[DOTS] Generating World");
            X_WorldGeneration.Instance.GenerateWorld(WorldDefinition, WorldDefinitionStep, EndTest_DOTS,
                StartTest_DOTS);
#endif
        }

        /// <summary>
        /// 
        /// </summary>
        public void InitializeSimplex()
        {
            Debug.Log("Initializing Simplex Static Values . . .");
            //initialize simplex
            new X_OpenSimplexJobs.InitializeOpenSimplexJob()
            {
                Gradients2D = X_Noise.Gradients2D,
                All = X_Noise.All,
                Lookup2D = X_Noise.Lookup2D,
            }.Schedule().Complete();

            if (VerifyData)
            {
                //check gradients
                for (int i = 0; i < OpenSimplex.Gradients2D.Length; i++)
                {
                    var xgrad2 = X_Noise.Gradients2D[i];
                    var grad2 = OpenSimplex.Gradients2D[i];

                    Debug.Assert(math.abs(grad2.dx - xgrad2.x) < .001f, grad2.dx + " != " + xgrad2.x);
                    Debug.Assert(math.abs(grad2.dy - xgrad2.y) < .001f, grad2.dy + " != " + xgrad2.y);
                }

                //check all
                for (int i = 0; i < OpenSimplex.All.Length; i++)
                {
                    var all = OpenSimplex.All[i];
                    var xall = X_Noise.All[i];

                    Debug.Assert(math.abs(all.dx - xall.dx) < .001f, all.dx + " != " + xall.dx);
                    Debug.Assert(math.abs(all.dy - xall.dy) < .001f, all.dy + " != " + xall.dy);
                    Debug.Assert(math.abs(all.xsb - xall.xsb) < .001f, all.xsb + " != " + xall.xsb);
                    Debug.Assert(math.abs(all.ysb - xall.ysb) < .001f, all.ysb + " != " + xall.ysb);
                    Debug.Assert(math.abs(all.Next - xall.Next) < .001f, all.Next + " != " + xall.Next);
                }

                //check lookup
                for (int i = 0; i < OpenSimplex.Lookup2D.Length; i++)
                {
                    var lookup = OpenSimplex.Lookup2D[i];
                    var xlookup = X_Noise.Lookup2D[i];

                    if (lookup == null) continue;

                    Debug.Assert(math.abs(lookup.dx - xlookup.dx) < .001f, lookup.dx + " != " + xlookup.dx);
                    Debug.Assert(math.abs(lookup.dy - xlookup.dy) < .001f, lookup.dy + " != " + xlookup.dy);
                    Debug.Assert(math.abs(lookup.xsb - xlookup.xsb) < .001f, lookup.xsb + " != " + xlookup.xsb);
                    Debug.Assert(math.abs(lookup.ysb - xlookup.ysb) < .001f, lookup.ysb + " != " + xlookup.ysb);
                    Debug.Assert(math.abs(lookup.Next - xlookup.Next) < .001f, lookup.Next + " != " + xlookup.Next);
                }
            }

            Debug.Log("Finished Initializing Simplex Static Values . . .");
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="worldDef"></param>
        public void UpdateWorldDefinition(WorldDefinition worldDef)
        {
            Initialize(worldDef);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="worldDef"></param>
        private void Initialize(WorldDefinition worldDef)
        {
            WorldDefinition = worldDef;
        }

        /// <summary>
        /// 
        /// </summary>
        private void Shutdown()
        {
            ClearMapVisuals();

            X_Noise.DisposeContainers();

            if (WorldGenInfo != null)
            {
                WorldGenInfo.Dispose();
                WorldGenInfo = null;
            }
        }

        #region TEST MGMT

        private XTestDetails _testDetails = new();

        /// <summary>
        /// 
        /// </summary>
        /// <param name="testName"></param>
        private void InitializeTest(string testName)
        {
            _testDetails.SetName(testName);
        }

        private void StartTest_Managed()
        {
            _testDetails.SetStartTime_Managed();
            Debug.LogFormat("[MANAGED] Starting {0} at {1}", _testDetails.TestName, _testDetails.TestStartTime_Managed);
        }

        /// <summary>
        /// 
        /// </summary>
        private void EndTest_Managed()
        {
#if UNITY_EDITOR
            _testDetails.SetDuration_Managed();
            Debug.LogFormat("[MANAGED] Finished {0} at {1} after {2} seconds", _testDetails.TestName, _testDetails.TestEndTime_Managed,
                _testDetails.TestDuration_Managed.TotalSeconds);
            
            EditorUtility.ClearProgressBar();
#endif
        }

        /// <summary>
        /// 
        /// </summary>
        public void StartTest_DOTS()
        {
            _testDetails.SetStartTime_DOTS();
            Debug.LogFormat("[DOTS] Starting {0} at {1}", _testDetails.TestName, _testDetails.TestStartTime_DOTS);
        }

        /// <summary>
        /// 
        /// </summary>
        private void EndTest_DOTS()
        {
#if UNITY_EDITOR
            _testDetails.SetDuration_DOTS();
            Debug.LogFormat("[DOTS] Finished {0} at {1} after {2} seconds", _testDetails.TestName, _testDetails.TestEndTime_DOTS,
                _testDetails.TestDuration_DOTS.TotalSeconds);
            EditorUtility.ClearProgressBar();
#endif
        }

        /// <summary>
        /// 
        /// </summary>
        private void CompleteTest()
        {
            _testing = false;
        }

        #endregion

        #region Map Drawing

        private void ClearMapVisuals()
        {
            foreach (var b in BuildingObjects_DOTS)
            {
                GameObject.DestroyImmediate(b);
            }
            BuildingObjects_DOTS.Clear();

            foreach (var b in BuildingObjects_MG)
            {
                GameObject.DestroyImmediate(b);
            }
            BuildingObjects_MG.Clear();
        }

        private void SpawnBuildingObjects(bool managed, bool dots)
        {
            if (!managed && !dots) return;

            for (int i = 0; i < WorldGenInfo.EntityWidthDepth; i++)
            {

                if (managed)
                {
                    var entityNode = EntityGraph.Get(i);

                    if (entityNode.Building != null)
                    {
                        var buildingId = entityNode.Building.Details?.Id ?? -1;
                        if (buildingId >= 0)
                        {
                            SpawnBuildingObject(entityNode, entityNode.Building);
                            var biomeIndex = (int)entityNode.TerrainNodes.Item1.Biomes;
                            var building = WorldDefinition.BuildingsMap.Buildings.First(a =>
                                a.BuildingDetails.Id == entityNode.Building.Details.Id);

                            DrawBuildingMinDistanceCircle(entityNode.Coordinates,
                                building.GetBiome(biomeIndex).PoissonDiscSampling
                                                    .MinDistance, Color.magenta);
                        }
                    }
                }

                if (dots)
                {
                    var xentityNode = WorldGenInfo.EntityNodes[i];

                    var xbuildingId = -1;
                    if (xentityNode.BuildingDataId >= 0)
                    {
                        var xbuildingData = WorldGenInfo.BuildingDatas[xentityNode.BuildingDataId];
                        if (xbuildingData.BuildingDefId >= 0)
                        {
                            var xbuilding = WorldGenInfo.Buildings[xbuildingData.BuildingDefId];
                            xbuildingId = xbuilding.BuildingDetails.Id;

                            SpawnBuildingObject(xentityNode, xbuilding);
                            DrawBuildingMinDistanceCircle(xentityNode.Coordinates,
                                WorldGenInfo.BuildingBiomes[xbuildingData.BuildingBiomeId].PoissonDiscSampling
                                            .MinDistance, Color.magenta);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="coords"></param>
        /// <param name="minDistance"></param>
        /// <param name="color"></param>
        /// <param name="time"></param>
        private void DrawBuildingMinDistanceCircle(HexCoordinates coords, int minDistance, Color color, float time = 25)
        {
            var position = coords.ToCenterPosition(UseWorldPositions);
            var radius = (float)minDistance;

            //ratio of hex grid coordinates
            radius *= 5f;
            if (UseWorldPositions)
            {
                radius *= 3f;
            }

            //3.333 hex is to 6 meters
            radius /= 1.8f;

            const float corners = 40;
            var offset = Vector3.forward * radius;
            for (var i = 0; i < corners; i++)
            {
                var q0 = Quaternion.AngleAxis(360 * (i / corners), Vector3.up);
                var q1 = Quaternion.AngleAxis(360 * ((i + 1) / corners), Vector3.up);

                var a = position + q0 * offset;
                // var aCoords = HexCoordinates.FromPosition(a, 0, true);
                // var aOffset = aCoords.ToOffsetCoordinates();
                // aCoords = HexCoordinates.FromOffsetCoordinates(aOffset.X + Data.Width / 2, aOffset.Z + Data.Height / 2, 0);
                // a.y = math.max(Data.GetElevation(aCoords), Data.GetElevation(aCoords, true));

                var b = position + q1 * offset;
                // var bCoords = HexCoordinates.FromPosition(b - worldPosition.sX0Z(), 0, true);
                // var bOffset = bCoords.ToOffsetCoordinates();
                // bCoords = HexCoordinates.FromOffsetCoordinates(bOffset.X + Data.Width / 2, bOffset.Z + Data.Height / 2, 0);
                // b.y = Mathf.Max(Data.GetElevation(bCoords), Data.GetElevation(bCoords, true));

                Debug.DrawLine(a, b, color, time);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="xentityNode"></param>
        /// <param name="xbuilding"></param>
        private void SpawnBuildingObject(X_EntityNode xentityNode, X_BuildingDefinition xbuilding)
        {
            var obj = GameObject.Instantiate(BuildingObjectPrefab, BuildingObjectsContainer_DOTS.transform);
            obj.name = "Building : " + xbuilding.BuildingDetails.Id;
            for (int i = 0; i < xbuilding.BuildingDetails.FootprintCount; i++)
            {
                var footprintPos = WorldGenInfo.BuildingFootprints[xbuilding.BuildingDetails.FootprintStartIndex + i];
                SpawnFootprint(footprintPos, obj.transform, Color.yellow);
            }

            obj.transform.position = xentityNode.Coordinates.ToCenterPosition(UseWorldPositions);

            BuildingObjects_DOTS.Add(obj);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="entityNode"></param>
        /// <param name="buildingData"></param>
        private void SpawnBuildingObject(WorldGraph.EntityNode entityNode, WorldGraph.BuildingData buildingData)
        {
            var obj = GameObject.Instantiate(BuildingObjectPrefab, BuildingObjectsContainer_MG.transform);
            obj.name = "Building : " + buildingData.Details.Id;

            for (int i = 0; i < buildingData.Details.Footprint.Length; i++)
            {
                var footprintPos = buildingData.Details.Footprint[i];
                SpawnFootprint(footprintPos, obj.transform, Color.green);
            }
            obj.transform.position = entityNode.Coordinates.ToCenterPosition(UseWorldPositions);

            BuildingObjects_MG.Add(obj);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="footprintPos"></param>
        /// <param name="parent"></param>
        /// <param name="col"></param>
        private void SpawnFootprint(HexCoordinates footprintPos, Transform parent, Color col)
        {
            var pos = footprintPos.ToCenterPosition(UseWorldPositions);
            var footprintObj = GameObject.Instantiate(BuildingFootprintObjectPrefab, pos, Quaternion.identity, parent);

            if (UseWorldPositions)
            {
                footprintObj.transform.localScale *= 3;
            }

            var meshR = footprintObj.gameObject.GetComponentInChildren<MeshRenderer>();
            var propBlock = new MaterialPropertyBlock();
            propBlock.SetColor("_BaseColor", col);

            meshR.SetPropertyBlock(propBlock);
        }

        #endregion

    }
}