using BitCraft.Audio.Params;
using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static BitCraft.Audio.Params.GroundMaterial;
using System.Linq;

#if UNITY_EDITOR
using BitCraft.StaticData;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.Audio
{
    [TypeInfoBox("Here you can give each type of paving tile its own audio material. Any audio with a GroundMaterial ParamProvider will then supply " +
        "the correct ground material when the entity walks onto paving. Type 'unset' into the search box to show only values that haven't been set yet.")]
    public class PavingAudioMap : ScriptableObject
    {
        [Serializable]
        public struct Entry : ISearchFilterable
        {
            [DisplayAsString(false), HideLabel, HorizontalGroup("Renamed", VisibleIf = "HasBeenRenamed"), ShowInInspector]
            public string RenamedWarning => $"This name has gone from '{Name}' to '{NewName}'. Ensure that the material is still correct.";

            [DisplayAsString(false), HideLabel, HorizontalGroup("Orphan", VisibleIf = "IsOrphan"), ShowInInspector]
            public string OrphanError => $"No paving tile with id {TileId} was found in static data. You should probably delete this.";

            [ReadOnly, HorizontalGroup(40), HideLabel]
            public int TileId;

            [ReadOnly, HorizontalGroup(240), HideLabel]
            public string Name;

            [HorizontalGroup, HideLabel, OnValueChanged("OnValueChanged")]
            public GroundMaterialType Material;

            [HideInInspector]
            public string NewName;
            [HideInInspector]
            public bool IsOrphan;
            [HideInInspector]
            public bool ValueSet;

            public bool HasBeenRenamed => Name != NewName;

            public bool IsMatch(string searchString)
            {
                if (searchString == "unset")
                {
                    return !ValueSet;
                }

                return Name.Contains(searchString, StringComparison.InvariantCultureIgnoreCase) ||
                        Material.ToString().Contains(searchString, StringComparison.InvariantCultureIgnoreCase) ||
                        TileId.ToString().Contains(searchString, StringComparison.InvariantCultureIgnoreCase);
            }

            #region Editor
#if UNITY_EDITOR && ODIN_INSPECTOR
            [Button("Dismiss", Icon = SdfIconType.Check), HorizontalGroup("Renamed", width: 70)]
            [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
            private void DismissRenamedWarning()
            {
                Name = NewName;
            }

            [Button("Delete", Icon = SdfIconType.Trash, DisplayParameters = false), HorizontalGroup("Orphan", width: 70)]
            [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
            private void DeleteEntry(InspectorProperty property)
            {
                var parentMap = (ExtractionMaterialMap)property.FindParent(prop => prop?.ValueEntry?.WeakSmartValue is ExtractionMaterialMap, false).ValueEntry.WeakSmartValue;
                int thisRecipeId = TileId;
                parentMap.Entries.RemoveAll(entry => entry.RecipeId == thisRecipeId);
            }
            
            private void OnValueChanged()
            {
                ValueSet = true;
            }
#endif
            #endregion
        }

        [Searchable(FilterOptions = SearchFilterOptions.ISearchFilterableInterface)]
        [ListDrawerSettings(ShowFoldout = false, IsReadOnly = true, ElementColor = "GetColor")]
        public List<Entry> Entries = new();

        private Dictionary<int, GroundMaterialType> materialDictionary;

        public bool TryGetMaterial(int tileId, out GroundMaterialType material)
        {
            if (materialDictionary == null)
                RebuildDictionary();

            return materialDictionary.TryGetValue(tileId, out material);
        }

        public void RebuildDictionary()
        {
            materialDictionary = Entries.ToDictionary(entry => entry.TileId, entry => entry.Material);
        }

        #region Editor
#if UNITY_EDITOR
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private Color GetColor(int index, Color defaultColor)
        {
            var entry = Entries[index];
            Color tint = new Color(0.8f, 1.0f, 0.8f);

            bool shouldntExist = entry.IsOrphan;
            bool hasProblem = entry.HasBeenRenamed || !entry.ValueSet;

            if (shouldntExist)
                tint = new Color(1.0f, 0.7f, 0.7f);
            else if (hasProblem)
                tint = new Color(1.0f, 1.0f, 0.7f);

            return tint * defaultColor;
        }

        [Button("Refresh", Icon = SdfIconType.ArrowClockwise, ButtonHeight = 30), HorizontalGroup("Buttons", width: 90), PropertyOrder(-1)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private void Refresh()
        {
            var rows = StaticDataCache<Paving>.Get().ToList();
            foreach (var row in rows)
                AddOrUpdateEntry(row);

            var ids = rows.Select(row => row.id).ToList();
            for (int i = 0; i < Entries.Count; i++)
                CheckIfOrphan(Entries[i], ids);
        }

        private void CheckIfOrphan(Entry entry, List<int> ids)
        {
            bool isOrphan = !ids.Contains(entry.TileId);
            int index = Entries.FindIndex(e => e.TileId == entry.TileId);

            entry.IsOrphan = isOrphan;
            Entries[index] = entry;
        }

        private void AddOrUpdateEntry(Paving row)
        {
            bool exists = Entries.Any(entry => entry.TileId == row.id);
            if (exists)
                UpdateExisting(row.id, row.pavingName);
            else
                AddEntry(row.id, row.pavingName);
        }

        private void UpdateExisting(int id, string newName)
        {
            int index = Entries.FindIndex(entry => entry.TileId == id);

            var entry = Entries[index];
            entry.NewName = newName;

            Entries[index] = entry;
        }

        private void AddEntry(int id, string name)
        {
            var entry = new Entry { Name = name, NewName = name, TileId = id, Material = GroundMaterialType.Grass };
            Entries.Add(entry);
            Entries = Entries.OrderBy(entry => entry.TileId).ToList();
        }
#endif
        #endregion
    }
}