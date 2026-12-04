#if ODIN_INSPECTOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities.Editor;
using SpacetimeDB;
using SpacetimeDB.BSATN;
using Unity.EditorCoroutines.Editor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BitCraft.StaticData
{
    public interface ITableInspector
    {
        public ScriptableObject FirstEntry { get; }
        public Type SOType { get; }
        public void OnEntryLoaded(StaticDataScriptableObject entry);
        public void SetLoadProgress(float progress);
        public void ClearData();
    }

    [Serializable]
    public partial class TableInspector<TObj, TSats> : ITableInspector where TSats : IStructuralReadWrite
        where TObj : MultiStaticDataScriptableObject<TSats>
    {
        [ListDrawerSettings(HideAddButton = true, HideRemoveButton = true, ShowFoldout = false,
            ListElementLabelName = "DisplayName")]
        [InlineEditor, PropertyOrder(1)]
        [ListElementInlineButton(nameof(DeleteRow), "", SdfIconType.Trash)]
        [ListElementInlineButton(nameof(Duplicate), "", SdfIconType.Files)]
        public List<TObj> entries = new();

        public ScriptableObject FirstEntry => _allEntries?.FirstOrDefault();
        public Type SOType => typeof(TObj);

        private List<TObj> _allEntries = new();
        private string SelectButtonLabel => $"Select {entries.Count} items";
        private float _loadProgress;

        public TableInspector()
        {
            SetupFilters();
        }

        [OnInspectorInit]
        private void OnViewed()
        {
            // Discover and load table assets only when this inspector is first viewed.
            if (_loadProgress >= 1)
            {
                return;
            }

            TableInspectorLoader.LoadNow(this);
        }

        public void OnEntryLoaded(StaticDataScriptableObject entry)
        {
            _allEntries.Add(entry as TObj);
        }

        public void SetLoadProgress(float progress)
        {
            _loadProgress = progress;
            RefreshView();
            if (StaticDataEditor.Instance != null)
            {
                StaticDataEditor.Instance.UpdateLabelLoadPercent(GetType(), typeof(TObj).Name, progress);
            }
        }

        [Button("New", ButtonHeight = 30, Icon = SdfIconType.FileEarmark)]
        [PropertyOrder(-1), HorizontalGroup("Buttons", width: 80)]
        public void NewEntry()
        {
            CreateNewRowWindow.Open(ScriptableObject.CreateInstance<TObj>(), OnNewObject);
        }

        [Button("Upload (Runtime only)", ButtonHeight = 30, Icon = SdfIconType.ArrowUp)]
        [EnableIf("@UnityEngine.Application.isPlaying"), HorizontalGroup("Buttons", width: 190)]
        public void UploadTable()
        {
            if (!Application.isPlaying || entries is not { Count: > 0 })
            {
                return;
            }

            if (_allEntries[0] is ICustomTableUploader<TObj, TSats> customUploader && customUploader.UploadTable(_allEntries))
            {
                return;
            }

            var satsTable = _allEntries.SelectMany(e => e.AllToSats()).ToList();
            var reducerAction = _allEntries[0].GetUploadReducer();

            reducerAction?.Invoke(satsTable);
        }

        [Button("Reload All", ButtonHeight = 30, Icon = SdfIconType.ArrowClockwise)]
        [HorizontalGroup("Buttons", width: 100)]
        public void ReloadAll()
        {
            TableInspectorLoader.ReloadAll();
        }

        [Button("Batch Actions", ButtonHeight = 30, Icon = SdfIconType.CodeSlash, ButtonAlignment = 1, Stretch = false)]
        [HorizontalGroup("Buttons")]
        public void OpenBatchActions()
        {
            BatchActionWindow.Open();
        }

        public void ClearData()
        {
            _allEntries.Clear();
            SetLoadProgress(0);
        }

        private void RefreshView()
        {
            entries = ApplyFiltersAndOrdering(_allEntries).ToList();
        }

        [Button("", Icon = SdfIconType.ArrowCounterclockwise, ButtonAlignment = 0)]
        [HorizontalGroup("UtilityButtons", width: 30)]
        private void ReloadData()
        {
            TableInspectorLoader.ClearLoadData(this);
            TableInspectorLoader.LoadNow(this);
        }

        [Button("@this.SelectButtonLabel", Stretch = false, Icon = SdfIconType.Cursor, ButtonAlignment = 0)]
        [HorizontalGroup("UtilityButtons")]
        private void SelectFiltered()
        {
            if (entries == null || entries.Count == 0)
            {
                return;
            }

            Selection.objects = entries.ToArray();
            GUIHelper.PingObject(entries[0]);
        }

        private void Duplicate(TObj element)
        {
            CreateNewRowWindow.Open(Object.Instantiate(element), OnNewObject);
        }

        private void OnNewObject(StaticDataScriptableObject obj)
        {
            _allEntries.Add(obj as TObj);
            RefreshView();
        }

        private void DeleteRow(int index)
        {
            var obj = entries[index];
            var confirm = EditorUtility.DisplayDialog("Delete", $"Are you sure you want to delete {obj.DisplayName}?",
                "OK", "Cancel");
            if (!confirm)
                return;

            _allEntries.Remove(obj);
            RefreshView();
            var path = AssetDatabase.GetAssetPath(obj);
            AssetDatabase.DeleteAsset(path);
        }
    }
}
#endif
