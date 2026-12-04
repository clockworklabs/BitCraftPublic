using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft.Audio
{
    [Serializable]
    public struct TagAudioEntry : ISearchFilterable
    {
        public string Tag;

        [HideLabel, InlineProperty]
        public AudioReference Audio;

        public bool IsMatch(string searchString)
        {
            return Tag != null && Tag.Contains(searchString, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Serializable]
    public struct RarityAudioEntry
    {
        public Rarity Rarity;
        [HideLabel, InlineProperty]
        public AudioReference Audio;
    }

    [TypeInfoBox("Whenever a new item is acquired, the audio system will play a sound according to the tag of the item, and a sound according to the rarity of the item simultaneously.")]
    public class ItemGainMap : ScriptableObject
    {
        [ListDrawerSettings(ListElementLabelName = "Tag", ElementColor = "GetTagEntryColor"), Searchable(FilterOptions = SearchFilterOptions.ISearchFilterableInterface)]
        [ValidateInput("ValidateTags")]
        public List<TagAudioEntry> TagEntries;

        [ListDrawerSettings(ListElementLabelName = "Rarity")]
        public List<RarityAudioEntry> RarityEntries;

        #region Editor helpers
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private bool ValidateTags(ref string errorMessage)
        {
            if (TagEntries == null)
                return true;

            var duplicateTag = TagEntries
                .Where(entry => entry.Tag != null && entry.Tag.Length > 0)
                .GroupBy(entry => entry.Tag)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key).FirstOrDefault();
            if (duplicateTag != null)
            {
                errorMessage = $"A duplicate entry for {duplicateTag} was found.";
                return false;
            }

            if (TagEntries.Any(entry => entry.Tag == null || entry.Tag.Length == 0))
            {
                errorMessage = "Blank tags are not allowed.";
                return false;
            }

            return true;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private Color GetTagEntryColor(int index, Color defaultColor)
        {
            Color tint = TagEntries[index].Audio.IsNull ? Color.white : new Color(0.7f, 1.0f, 0.7f);
            return defaultColor * tint;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private Color GetRarityEntryColor(int index, Color defaultColor)
        {
            Color tint = RarityEntries[index].Audio.IsNull ? Color.white : new Color(0.7f, 1.0f, 0.7f);
            return defaultColor * tint;
        }
        #endregion
    }
}