using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using BitCraft.Spacetime;
using System.IO;
using System.Reflection;
using BitCraft.StaticData;
using SpacetimeDB.BSATN;
using Object = UnityEngine.Object;
using Steamworks.Data;

namespace BitCraft.WorldGeneration_4_0
{
    public static class StaticDataUpdater
    {
        public static void UpdateWithScriptableObjects(DbConnection connection)
        {
            // Clear staged static data just in case there is something left
            connection.Reducers.ClearStagedStaticData();

            StaticDataHelper.RefreshAllGlobals();
            var staticDataTypes = TypeCache.GetTypesDerivedFrom<StaticDataScriptableObject>()
                .Where(t => !t.IsAbstract && !t.IsInterface);

            foreach (var soType in staticDataTypes)
            {
                // Get stage reducer name.
                var inst = ScriptableObject.CreateInstance(soType) as StaticDataScriptableObject;
                var getStageReducerMethod = soType.GetMethod("GetStageReducer");
                var stageReducerDelegate = getStageReducerMethod.Invoke(inst, null) as Delegate;
                var stageReducerName = (string)getStageReducerMethod.Invoke(inst, null);

                // Get List of sats objects.
                var satsType = soType.BaseType.GetGenericArguments()[0];
                var toSatsMethod = typeof(StaticDataUpdater).GetMethod(nameof(ScriptableObjectsToSats),
                        BindingFlags.Static | BindingFlags.NonPublic)
                    .MakeGenericMethod(soType, satsType);
                var satsList = toSatsMethod.Invoke(null, null);
                var stageReducerMethodName = GetReducerMethodName(stageReducerName);
                var stageReducerMethod = typeof(RemoteReducers).GetMethod(stageReducerMethodName);

                // Temporary hack: crafting recipes is too big; splitting the export in two.
                // I'll let Andrew find a proper solution for it.
                if (stageReducerName == "stage_crafting_recipe_desc")
                {
                    List<CraftingRecipeDesc> craftingRecipes = (List<CraftingRecipeDesc>)satsList;
                    var subList1 = new List<CraftingRecipeDesc>();
                    var subList2 = new List<CraftingRecipeDesc>();

                    for (int i = 0; i < craftingRecipes.Count; i++)
                    {
                        if ((i & 1) == 0)
                        {
                            subList1.Add(craftingRecipes[i]);
                        }
                        else
                        {
                            subList2.Add(craftingRecipes[i]);
                        }
                    }
                    stageReducerMethod.Invoke(connection.Reducers, new[] { subList1 });
                    stageReducerMethod.Invoke(connection.Reducers, new[] { subList2 });
                }
                else if (stageReducerName == "stage_traveler_task_desc")
                {
                    // call the regular reducer for traveler tasks,
                    // but also call the stage reducer for traveler task knowledge requirements.
                    // Andrew will fix this one day. We should really extract the knowledge requirements to a separate static data scriptable object
                    // and render them in the same inspector as the traveler tasks, but for now this is faster to implement.
                    stageReducerMethod.Invoke(connection.Reducers, new[] { satsList });
                    var toKnowledgeRequirementSatsMethod = soType.GetMethod("ToKnowledgeRequirementSats");

                    var knowledgeReqSatsList = AssetDatabaseExtensions.DeepFindAllAssetsOfType<TravelerTask>(StaticDataHelper.StaticDataSOPath)
                        .Select(obj => obj.ToKnowledgeRequirementSats())
                        .Where(ls => ls.BlockingKnowledges.Count > 0 || ls.RequiredKnowledges.Count > 0)
                        .ToList();

                    var stageKnowledgeRequirementReducerMethod = typeof(RemoteReducers).GetMethod(GetReducerMethodName("stage_traveler_task_knowledge_requirement_desc"));
                    stageKnowledgeRequirementReducerMethod.Invoke(connection.Reducers, new[] { knowledgeReqSatsList });
                }
                else
                {
                    stageReducerMethod.Invoke(connection.Reducers, new[] { satsList });
                }

                Object.DestroyImmediate(inst);
            }

            connection.Reducers.CommitStagedStaticData();
        }

        public static void UpdateWithScriptableObjects(Action<string, object[]> reducerCallback)
        {
            StaticDataHelper.RefreshAllGlobals();
            var staticDataTypes = TypeCache.GetTypesDerivedFrom<StaticDataScriptableObject>()
                .Where(t => !t.IsAbstract && !t.IsInterface);

            foreach (var soType in staticDataTypes)
            {
                // Get stage reducer name.
                var inst = ScriptableObject.CreateInstance(soType) as StaticDataScriptableObject;
                var getStageReducerMethod = soType.GetMethod("GetStageReducer");
                var stageReducerDelegate = getStageReducerMethod.Invoke(inst, null) as Delegate;
                var stageReducerName = (string)getStageReducerMethod.Invoke(inst, null);

                // Get List of sats objects.
                var satsType = soType.BaseType.GetGenericArguments()[0];
                var toSatsMethod = typeof(StaticDataUpdater).GetMethod(nameof(ScriptableObjectsToSats),
                        BindingFlags.Static | BindingFlags.NonPublic)
                    .MakeGenericMethod(soType, satsType);
                var satsList = toSatsMethod.Invoke(null, null);

                // Temporary hack: crafting recipes is too big; splitting the export in two.
                // I'll let Andrew find a proper solution for it.
                if (stageReducerName == "stage_crafting_recipe_desc")
                {
                    List<CraftingRecipeDesc> craftingRecipes = (List<CraftingRecipeDesc>)satsList;
                    var subList1 = new List<CraftingRecipeDesc>();
                    var subList2 = new List<CraftingRecipeDesc>();

                    for (int i = 0; i < craftingRecipes.Count; i++)
                    {
                        if ((i & 1) == 0)
                        {
                            subList1.Add(craftingRecipes[i]);
                        }
                        else
                        {
                            subList2.Add(craftingRecipes[i]);
                        }
                    }
                    reducerCallback(stageReducerName, new[] { subList1 });
                    reducerCallback(stageReducerName, new[] { subList2 });
                }
                else
                {
                    reducerCallback(stageReducerName, new[] { satsList });
                }

                Object.DestroyImmediate(inst);
            }

            reducerCallback("commit_staged_static_data", new object[] { });
        }

        public static void UpdateConfig(Action<string, object[]> callback)
        {
            string[] environments = new string[] { "local", "default", "testing", "qa", "staging", "production" };
            var configs = environments.Select(env => ReadConfigString(env)).ToArray();
            callback("load_config", new object[] { environments, configs });
        }

        private static List<TSats> ScriptableObjectsToSats<TSObj, TSats>()
            where TSats : IStructuralReadWrite where TSObj : MultiStaticDataScriptableObject<TSats>
        {
            return AssetDatabaseExtensions.DeepFindAllAssetsOfType<TSObj>(StaticDataHelper.StaticDataSOPath)
                ?.SelectMany(obj => obj.AllToSats())
                .ToList() ?? new List<TSats>(0);
        }

        private static string ReadConfigString(string environment)
        {
            string path = Path.Combine(Application.dataPath, "../BitCraftServer/packages/game/config",
                $"{environment}.json");
            return File.ReadAllText(path);
        }

        private static string GetReducerMethodName(string snakeCaseReducerName)
        {
            return snakeCaseReducerName.
                Split(new[] { "_" }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => char.ToUpperInvariant(s[0]) + s[1..])
                .Aggregate(string.Empty, (s1, s2) => s1 + s2);
        }
    }
}
