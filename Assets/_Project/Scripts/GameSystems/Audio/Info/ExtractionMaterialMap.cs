using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;
using BitCraft.StaticData;

#if UNITY_EDITOR
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.Audio
{
    [TypeInfoBox("Here you can give each type of resource its own audio material. Whenever a player extracts a particular resource, we send " +
                 "that resource's material as a parameter to the audio event. For example, if the player is playing the harvest animation on a flint node, " +
                 "then we want to play a rocky noise. But if they play the harvest animation on a bush, we'd rather play a leafy noise. This is done by " +
                 "giving the flint node a 'Rock' material and the bush a 'Leaf' material. These will get sent to FMOD as labels. Make your own materials on the right, " +
                 "and assign them in the dropdowns on the left!")]
    public class ExtractionMaterialMap : ScriptableObject
    {
        [Serializable]
        public struct Entry : ISearchFilterable
        {
            [DisplayAsString(false), HideLabel, HorizontalGroup("Renamed", VisibleIf = "HasBeenRenamed"), ShowInInspector]
            public string RenamedWarning => $"This extraction's name has gone from '{Name}' to '{NewName}'. Please make sure that the material is still correct.";

            [DisplayAsString(false), HideLabel, HorizontalGroup("InferMat", VisibleIf = "CanInferNewMaterial"), ShowInInspector]
            public string CanInferMaterialMessage => $"'{NewName}' has been detected as having a material of {InferredMaterial}. Set the material to that?";

            [DisplayAsString(false), HideLabel, ShowInInspector, ShowIf("HasInvalidMaterialName")]
            public string InvalidMaterial => $"The material type '{Material}' doesn't exist. Please assign a valid one from the dropdown.";

            [DisplayAsString(false), HideLabel, HorizontalGroup("Orphan", VisibleIf = "IsOrphan"), ShowInInspector]
            public string OrphanError => $"No extraction recipe with id {RecipeId} was found in static data. You should probably delete this.";

            [ReadOnly, HorizontalGroup(40), HideLabel]
            public int RecipeId;

            [ReadOnly, HorizontalGroup(240), HideLabel]
            public string Name;

            [ValueDropdown("GetMaterialTypes"), HorizontalGroup, HideLabel]
            public string Material;

            [HideInInspector]
            public string NewName;
            [HideInInspector]
            public bool IsOrphan;
            [HideInInspector]
            public string InferredMaterial; // Sometimes Ids get changed - we can detect the new incoming recipe's old ID, and get its material.

            public bool HasBeenRenamed => Name != NewName;
            public bool CanInferNewMaterial => !string.IsNullOrEmpty(InferredMaterial) && InferredMaterial != Material;

            public bool IsMatch(string searchString)
            {
                return Name.Contains(searchString, StringComparison.InvariantCultureIgnoreCase) ||
                        Material.Contains(searchString, StringComparison.InvariantCultureIgnoreCase) ||
                        RecipeId.ToString().Contains(searchString, StringComparison.InvariantCultureIgnoreCase);
            }

            #region Editor
#if UNITY_EDITOR && ODIN_INSPECTOR
            [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
            private IEnumerable<string> GetMaterialTypes(InspectorProperty property)
            {
                var mapProp = property.FindParent(prop => prop?.ValueEntry?.WeakSmartValue is ExtractionMaterialMap, false);
                return ((ExtractionMaterialMap)mapProp.ValueEntry.WeakSmartValue).MaterialTypes.Prepend("None");
            }

            [Button("Dismiss", Icon = SdfIconType.X), HorizontalGroup("Renamed", width: 70)]
            [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
            private void DismissRenamedWarning()
            {
                Name = NewName;
            }
            
            [Button("Yes", Icon = SdfIconType.Check), HorizontalGroup("InferMat", width: 70)]
            [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
            private void UseInferredMaterial()
            {
                Material = InferredMaterial;
                DismissRenamedWarning();
            }

            [Button("Delete", Icon = SdfIconType.Trash, DisplayParameters = false), HorizontalGroup("Orphan", width: 70)]
            [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
            private void DeleteEntry(InspectorProperty property)
            {
                var parentMap = (ExtractionMaterialMap)property.FindParent(prop => prop?.ValueEntry?.WeakSmartValue is ExtractionMaterialMap, false).ValueEntry.WeakSmartValue;
                int thisRecipeId = RecipeId;
                parentMap.Entries.RemoveAll(entry => entry.RecipeId == thisRecipeId);
            }

            [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
            private bool HasInvalidMaterialName(InspectorProperty property)
            {
                var parentMap = (ExtractionMaterialMap)property.FindParent(prop => prop?.ValueEntry?.WeakSmartValue is ExtractionMaterialMap, false).ValueEntry.WeakSmartValue;
                return !parentMap.IsMaterialNameValid(Material);
            }
#endif
            #endregion
        }

        [Searchable(FilterOptions = SearchFilterOptions.ISearchFilterableInterface), HorizontalGroup]
        [ListDrawerSettings(ShowFoldout = false, IsReadOnly = true, ElementColor = "GetColor")]
        public List<Entry> Entries = new();

        [HorizontalGroup(200)]
        public List<string> MaterialTypes = new();

        private Dictionary<int, string> materialDictionary;

        public bool TryGetMaterial(int extractRecipeId, out string material)
        {
            if (materialDictionary == null)
                RebuildDictionary();

            if (materialDictionary.TryGetValue(extractRecipeId, out material))
            {
                if (material == "None")
                    return false;
                return true;
            }
            return false;
        }

        public void RebuildDictionary()
        {
            materialDictionary = Entries.ToDictionary(entry => entry.RecipeId, entry => entry.Material);
        }

        #region Editor
#if UNITY_EDITOR
        public bool IsMaterialNameValid(string matName)
        {
            if(matName == null || matName.Length == 0) 
                return false;

            if (MaterialTypes.Contains(matName) || matName == "None")
                return true;

            return false;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private Color GetColor(int index, Color defaultColor)
        {
            var entry = Entries[index];
            Color tint = new Color(0.8f, 1.0f, 0.8f);

            bool shouldntExist = entry.IsOrphan;
            bool hasProblem = entry.HasBeenRenamed || !IsMaterialNameValid(entry.Material);
            bool hasNoMaterial = entry.Material == "None";

            if(shouldntExist)
                tint = new Color(1.0f, 0.7f, 0.7f);
            else if (hasProblem)
                tint = new Color(1.0f, 1.0f, 0.7f);
            else if (hasNoMaterial)
                tint = Color.white;

            return tint * defaultColor;
        }

        [Button("Refresh", Icon = SdfIconType.ArrowClockwise, ButtonHeight = 30), HorizontalGroup("Buttons", width:90), PropertyOrder(-1)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private void Refresh()
        {
            var rows = StaticDataCache<Extraction>.Get().ToList();
            foreach(var row in rows)
                AddOrUpdateEntry(row);

            var ids = rows.Select(row => row.id).ToList();
            for (int i = 0; i < Entries.Count; i++)
            {
                CheckIfOrphan(Entries[i], ids);
                CheckToInferMaterial(i);
            }
        }

        private void CheckIfOrphan(Entry entry, List<int> ids)
        {
            bool isOrphan = ids.All(id => id != entry.RecipeId);
            int index = Entries.FindIndex(e => e.RecipeId == entry.RecipeId);

            entry.IsOrphan = isOrphan;
            Entries[index] = entry;
        }

        private void AddOrUpdateEntry(Extraction e)
        {
            bool exists = Entries.Any(entry => entry.RecipeId == e.id);
            if (exists)
                UpdateExisting(e.id, e.DisplayName);
            else
                AddEntry(e.id, e.DisplayName);
        }

        private void UpdateExisting(int id, string newName)
        {
            int index = Entries.FindIndex(entry => entry.RecipeId == id);

            var entry = Entries[index];
            entry.NewName = newName;
            
            Entries[index] = entry;
        }

        private void AddEntry(int id, string name)
        {
            var entry = new Entry { Name = name, NewName = name, RecipeId = id, Material = "None" };
            Entries.Add(entry);
            Entries = Entries.OrderBy(entry => entry.RecipeId).ToList();
        }

        private void CheckToInferMaterial(int entryIndex)
        {
            var entry = Entries[entryIndex];
            entry.InferredMaterial = InferMaterial(entryIndex);
            Entries[entryIndex] = entry;
        }

        private string InferMaterial(int entryIndex)
        {
            var entry = Entries[entryIndex];

            var name = entry.NewName;
            var oldEntry = Entries.FirstOrDefault(e => e.Name == name && e.Material != "None");
            if (oldEntry.Equals(default))
                return null;

            return oldEntry.Material;
        }
#endif
        #endregion
    }
}