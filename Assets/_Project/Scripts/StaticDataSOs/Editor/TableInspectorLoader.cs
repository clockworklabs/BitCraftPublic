#if ODIN_INSPECTOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace BitCraft.StaticData
{
    [InitializeOnLoad]
    public static class TableInspectorLoader
    {
        public class LoadData
        {
            public ITableInspector TableInspector;
            public string[] Guids;
            public int CurrentIndex;
            public float LoadProgress => Guids == null ? 0.0f : Guids.Length == 0 || CurrentIndex == Guids.Length ? 1.0f : 1.0f * CurrentIndex / Guids.Length;

            public LoadData(ITableInspector tableInspector)
            {
                TableInspector = tableInspector;
            }

            public void RestartLoad()
            {
                Guids = AssetDatabaseExtensions.DeepFindAllAssetGuidsOfType(TableInspector.SOType,
                    StaticDataHelper.StaticDataSOPath);
                CurrentIndex = 0;
            }
        }

        private static readonly Type[] TableTypes = TypeCache.GetTypesDerivedFrom<StaticDataScriptableObject>()
            .Where(t => !t.IsAbstract && !t.IsInterface)
            .OrderBy(t => t.Name)
            .ToArray();

        private static readonly LinkedList<LoadData> ActiveLoads = new();
        public static Dictionary<Type, LoadData> AllLoads = new();
        private static readonly bool Started;
        private static bool IsSubscribedToUpdate;
        public static bool Paused;

        static TableInspectorLoader()
        {
            if (Started)
            {
                return;
            }

            foreach (var tableType in TableTypes)
            {
                var satsType = tableType.BaseType?.GenericTypeArguments?.FirstOrDefault();
                if (satsType == null)
                {
                    Debug.LogError($"Type {tableType} doesn't have a SATS type in its generic params. Skipping.");
                    continue;
                }

                var tableInspectorType = typeof(TableInspector<,>).MakeGenericType(tableType, satsType);
                var tableInspector = Activator.CreateInstance(tableInspectorType);
                var data = new LoadData(tableInspector as ITableInspector);
                AllLoads.Add(tableType, data);
            }

            Started = true;
        }

        private static void SubscribeIfNeeded()
        {
            if (IsSubscribedToUpdate || ActiveLoads.Count == 0)
            {
                return;
            }

            EditorApplication.update += Update;
            IsSubscribedToUpdate = true;
        }

        private static void UnsubscribeIfIdle()
        {
            if (!IsSubscribedToUpdate || ActiveLoads.Count > 0)
            {
                return;
            }

            EditorApplication.update -= Update;
            IsSubscribedToUpdate = false;
        }

        public static LoadData EnqueueLoad(ITableInspector tableInspector)
        {
            var data = AllLoads[tableInspector.SOType];
            if (data.Guids == null)
            {
                data.RestartLoad();
            }
            if (data.LoadProgress < 1 && !ActiveLoads.Contains(data))
            {
                ActiveLoads.AddLast(data);
            }
            else if (data.Guids.Length == 0)
            {
                tableInspector.SetLoadProgress(1);
            }
            SubscribeIfNeeded();
            return data;
        }

        public static void LoadNow(ITableInspector tableInspector)
        {
            var data = EnqueueLoad(tableInspector);
            if (data.LoadProgress >= 1)
            {
                return;
            }
            ActiveLoads.Remove(data);
            ActiveLoads.AddFirst(data);
            Paused = false;
        }

        public static void ClearLoadData(ITableInspector tableInspector)
        {
            var data = AllLoads[tableInspector.SOType];
            data.Guids = null;
            data.CurrentIndex = 0;
            tableInspector.ClearData();
            if (ActiveLoads.Contains(data))
            {
                ActiveLoads.Remove(data);
            }
            UnsubscribeIfIdle();
        }

        public static void ReloadAll()
        {
            foreach (var loadData in AllLoads.Values)
            {
                ClearLoadData(loadData.TableInspector);
                EnqueueLoad(loadData.TableInspector);
            }
            Paused = false;
            SubscribeIfNeeded();
        }

        private static void Update()
        {
            if (Paused || (!SdeOptions.AutoLoad && EditorWindow.focusedWindow is not StaticDataEditor))
            {
                return;
            }

            var data = ActiveLoads.First?.Value;
            if (data == null)
            {
                return;
            }

            var stopwatch = Stopwatch.StartNew();
            var budgetMilliseconds = SdeOptions.LoadBudgetMilliseconds;
            while (data.CurrentIndex < data.Guids.Length)
            {
                var guid = data.Guids[data.CurrentIndex];
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var entry = AssetDatabase.LoadAssetAtPath<StaticDataScriptableObject>(path);
                data.TableInspector.OnEntryLoaded(entry);
                data.CurrentIndex++;

                // Always make progress, even when a single asset exceeds the budget.
                if (stopwatch.Elapsed.TotalMilliseconds >= budgetMilliseconds)
                {
                    break;
                }
            }

            data.TableInspector.SetLoadProgress(data.LoadProgress);
            if (data.CurrentIndex >= data.Guids.Length)
            {
                ActiveLoads.RemoveFirst();
                UnsubscribeIfIdle();
            }
        }
    }
}
#endif
