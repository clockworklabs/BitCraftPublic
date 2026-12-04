using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft
{
    [Serializable]
    public abstract class MappingEntry : ISearchFilterable
    {
        [HideInInspector]
        public string Key;

        [HideInInspector]
        public bool IsOrphan;

        [PureLabel, HorizontalGroup("Orphan", VisibleIf = "IsOrphan", Order = 1), PropertyOrder(-1), EnableGUI]
        public string OrphanMessage
        {
            get { return parentMap == null ? "" : $"<color=red>{parentMap.GetOrphanMessage(Key)}</color>"; }
        }

        [PureLabel, ShowIf(nameof(HasPartialValue)), PropertyOrder(1), EnableGUI]
        public string PartialValMessage
        {
            get { return "<color=yellow>This entry is only partially filled out.</color>"; }
        }

        public IMappingObject parentMap { get; private set; }

        public abstract bool IsMatch(string searchString);
        public abstract bool HasNoValue();
        public abstract bool HasCompleteValue();

        protected virtual string GetLabel()
        {
            return Key;
        }

        private bool HasPartialValue => !HasNoValue() && !HasCompleteValue();

        #region Editor

#if UNITY_EDITOR && ODIN_INSPECTOR
        [Button("Delete", Icon = SdfIconType.Trash, DisplayParameters = false), HorizontalGroup("Orphan", width: 70)]
        private void DeleteEntry(InspectorProperty property)
        {
            parentMap.DeleteEntriesWithKey(Key);
        }

        [OnInspectorInit]
        private void InspectorInit(InspectorProperty prop)
        {
            if (parentMap == null)
            {
                var parentProp = prop.FindParent(p => p.ValueEntry?.WeakSmartValue is IMappingObject, false);
                parentMap = parentProp.ValueEntry.WeakSmartValue as IMappingObject;
            }
        }
#endif

        #endregion
    }

    public interface IMappingObject
    {
        public string GetOrphanMessage(string key);
        public void DeleteEntriesWithKey(string key);
    }

    public abstract class MappingObject<TEntry> : ScriptableObject, IMappingObject
        where TEntry : MappingEntry, new()
    {
        [SerializeField, Searchable(FilterOptions = SearchFilterOptions.ISearchFilterableInterface)]
        [VerticalGroup("Entries"), PropertyOrder(5)]
        [ListDrawerSettings(ShowFoldout = false, IsReadOnly = true, ElementColor = "GetColor", ListElementLabelName = "GetLabel")]
        protected List<TEntry> entries;

        private Dictionary<string, TEntry> dictionary;

        protected readonly Color red = new Color(1.0f, 0.8f, 0.8f);
        protected readonly Color green = new Color(0.8f, 1.0f, 0.8f);
        protected readonly Color yellow = new Color(1.0f, 1.0f, 0.8f);
        protected readonly Color noTint = Color.white;

        public bool GetEntry(string key, out TEntry entry)
        {
            if (dictionary == null)
                RebuildDictionary();

            return dictionary.TryGetValue(key, out entry);
        }

        public void RebuildDictionary()
        {
            dictionary = entries.ToDictionary(entry => entry.Key, entry => entry);
        }

        public virtual string GetOrphanMessage(string key)
        {
            return $"No entry with a key of '{key}' was found. You may want to delete this entry.";
        }

        public void DeleteEntriesWithKey(string key)
        {
            entries.RemoveAll(entry => entry.Key.Equals(key));
        }

        protected virtual Color GetElementTint(TEntry entry)
        {
            if (entry.IsOrphan)
                return red;

            if (entry.HasNoValue())
                return noTint;

            if (entry.HasCompleteValue())
                return green;

            // Partially filled out.
            return yellow;
        }

        #region Editor

#if UNITY_EDITOR
        private Color GetColor(int index, Color current)
        {
            return current * GetElementTint(entries.ElementAt(index));
        }

        protected virtual void Editor_OnBeforeRefresh() { }
        protected virtual void Editor_OnAfterRefresh() { }

        protected abstract List<string> Editor_GetKeys();

        [Button("Refresh", Icon = SdfIconType.ArrowClockwise, ButtonHeight = 30, ButtonAlignment = 0, Stretch = false),
         HorizontalGroup("Entries/Buttons")]
        private void Refresh()
        {
            if (entries == null)
                entries = new();

            Editor_OnBeforeRefresh();

            var keys = Editor_GetKeys();
            if (keys == null)
            {
                return;
            }

            foreach (var key in keys)
            {
                if (entries.All(e => e.Key != key))
                {
                    entries.Add(new TEntry() { Key = key });
                }
            }

            foreach (var entry in entries)
            {
                entry.IsOrphan = keys.All(k => k != entry.Key);;
            }
            
            RebuildDictionary();

            Editor_OnAfterRefresh();
        }

        [HorizontalGroup("Entries/Buttons")]
        [Button("Clear", Icon = SdfIconType.Trash, Stretch = false, ButtonHeight = 30, ButtonAlignment = 1)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members",
            Justification = "Odin button")]
        private void Clear()
        {
            var confirm = EditorUtility.DisplayDialog("Clear",
                "Are you sure you want to clear out all data in this list?", "OK", "Cancel");
            if (!confirm)
                return;
            entries = new();
            Refresh();
        }
#endif

        #endregion
    }
}