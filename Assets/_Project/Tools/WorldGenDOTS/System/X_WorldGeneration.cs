using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BitCraft._Project.Tools.WorldGenDOTS.Data;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Managed;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft.WorldGeneration_4_0;
using Unity.Jobs;
using BitCraft._Project.Tools.WorldGenDOTS.Jobs;
using BitCraft._Project.Tools.WorldGenDOTS.Tests;
using Unity.Collections;
#if UNITY_EDITOR
using Unity.EditorCoroutines.Editor;
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.ResourceManagement.Util;

namespace BitCraft._Project.Tools.WorldGenDOTS.System
{
#if UNITY_EDITOR
    [ExecuteInEditMode]
    public class X_WorldGeneration : ComponentSingleton<X_WorldGeneration>
    {
        /// <summary>
        /// Shared world
        /// </summary>
        public static X_WorldGenInfo SharedWorld = null;
        
        /// <summary>
        /// Queue to gather request to generate world.
        /// </summary>
        private Queue<X_WorldGenRequest> _worldGenQueue = new();

        /// <summary>
        /// Lock for world gen.
        /// </summary>
        private bool _generatingWorld;
        public bool GeneratingWorld => _generatingWorld;
        private EditorCoroutine _generateCo;
        
        public void OnDisable()
        {
            X_Noise.DisposeContainers();
            
            SharedWorld?.Dispose();
        }
        
        /// <summary>
        /// Update loop.
        /// </summary>
        public void Update()
        {
            if (_worldGenQueue.Any())
            {
                var worldGenReq = _worldGenQueue.Dequeue();
                _worldGenQueue.Clear();

                _generatingWorld = true;
                worldGenReq.WorldGenInfo.Lock();

                EditorUtility.DisplayProgressBar("World Generation","Generating World", 0.0f);
                _generateCo = EditorCoroutineUtility.StartCoroutine(GenerateWorldCo(worldGenReq), this);
            }
        }
        
        /// <summary>
        /// Coroutine for job scheduling
        /// </summary>
        /// <param name="req"></param>
        /// <returns></returns>
        private IEnumerator GenerateWorldCo(X_WorldGenRequest req)
        {
            Debug.Log("Generating World . . .");
            if (req.PreAction != null)
            {
                req.PreAction.Invoke();
            }

            var startTime = DateTime.UtcNow;
            
            var genInfo = req.WorldGenInfo;
            var worldGenParameters = req.WorldGenParameters;
            X_WorldGenerator.GenerateWorld(genInfo, worldGenParameters);

            if (req.Immediate)
            {
                X_WorldGenerator.Complete();
            }
            else
            {
                //wait for generator to finish
                while (X_WorldGenerator.GeneratingWorld)
                {
                    yield return null;
                }
            
                yield return null;
                yield return null;
            }

            if (req.DisposeGenInfoOnComplete)
            {
                req.WorldGenInfo.Dispose();
            }
            else
            {
                req.WorldGenInfo.Unlock();
            }
            
            CleanupAfterGeneration();

            var endTime = DateTime.UtcNow;
            var durationSeconds = endTime.Subtract(startTime).TotalSeconds;
            Debug.LogFormat("[DOTS] Finished {0} at {1} after {2} seconds", "Generating World", endTime,
                durationSeconds);

            if (X_WorldGenResults.CollectResults_Instance)
            {
                X_WorldGenResults.InitializeInstance(req.WorldGenInfo, startTime, endTime, durationSeconds);
                CollectResults(req);
            }
            
            yield return null;

            req.Callback?.Invoke();
        }

        /// <summary>
        /// Collects results associated to world generation
        /// </summary>
        /// <param name="req"></param>
        private void CollectResults(X_WorldGenRequest req)
        {
            Debug.Log("[DOTS] Collecting results.");
            var worldGenInfo = req.WorldGenInfo;
            new X_WorldGenResultsJobs.FetchEntityResults()
            {
                ResourceDatas = worldGenInfo.ResourceDatas,
                BuildingDatas = worldGenInfo.BuildingDatas,
                EntityNodes = worldGenInfo.EntityNodes,
                BuildingCounts = worldGenInfo.BuildingCounts,
                ResourceCounts = worldGenInfo.ResourceCounts
            }.Schedule().Complete();
            
            var buildingIdsArray = worldGenInfo.BuildingCounts.GetKeyArray(Allocator.Temp);
            var buildingsSB = new StringBuilder();
            buildingsSB.Append("Building Counts:\n");
            for (var i = 0; i < buildingIdsArray.Length; i++)
            {
                var buildingDefId = buildingIdsArray[i];
                var buildingCount = worldGenInfo.BuildingCounts[buildingDefId];
                var building = worldGenInfo.WorldDefinition.BuildingsMap.GetBuilding(buildingDefId);

                buildingsSB.Append($"{building.name} ({buildingDefId}) Count: {buildingCount}\n");
            }

            Debug.Log(buildingsSB);
            buildingIdsArray.Dispose();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="def"></param>
        /// <param name="step"></param>
        /// <param name="callback"></param>
        /// <param name="preAction"></param>
        /// <param name="immediate"></param>
        public void GenerateWorld(WorldDefinition def, int step, Action callback = null, Action preAction = null, bool immediate = false)
        {
            _worldGenQueue.Enqueue(new X_WorldGenRequest(new X_WorldGenInfo(def),
                new X_WorldGenParameters(step, 1), callback, preAction, true, immediate));
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="worldGenInfo"></param>
        /// <param name="genParams"></param>
        /// <param name="callback"></param>
        /// <param name="immediate"></param>
        public void GenerateWorld(X_WorldGenInfo worldGenInfo, X_WorldGenParameters genParams, Action callback, bool immediate = false)
        {
            var req = new X_WorldGenRequest(worldGenInfo, genParams, callback, null, false, immediate);
            if (immediate)
            {
                var e = GenerateWorldCo(req);
                while (e.MoveNext()) ;
            }
            else
            {
                _worldGenQueue.Enqueue(req);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public void Halt()
        {
            X_WorldGenerator.Complete();

            CleanupAfterGeneration();

            if(_generateCo != null)
            {EditorCoroutineUtility.StopCoroutine(_generateCo);}
        }

        /// <summary>
        /// 
        /// </summary>
        private void CleanupAfterGeneration()
        {
            _generatingWorld = false;
            EditorUtility.ClearProgressBar();
        }

        public static void UpdateSharedWorld(WorldDefinition worldDefinition)
        {
            SharedWorld?.Dispose();
            SharedWorld = new X_WorldGenInfo(worldDefinition);
        }
    }
#endif
}