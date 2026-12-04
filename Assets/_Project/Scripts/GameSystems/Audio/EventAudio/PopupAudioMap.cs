using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using FMODUnity;

#if UNITY_EDITOR
using UnityEditor;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities;
#endif

namespace BitCraft.Audio
{
    [Serializable]
    public struct PopupAudioSet
    {
        [HideLabel, Title("Open", horizontalLine: false)]
        public AudioReference Open;

        [HideLabel, Title("Close", horizontalLine: false)]
        public AudioReference Close;
    }

    [Serializable]
    public struct PopupAudioEntry : IEqualityComparer<PopupAudioEntry>, ISearchFilterable
    {
        [HideInInspector]
        public PopupType Key;

        [InlineProperty, HideLabel]
        public PopupAudioSet Value;

        public bool Equals(PopupAudioEntry x, PopupAudioEntry y)
        {
            return x.Key == y.Key;
        }

        public int GetHashCode(PopupAudioEntry obj)
        {
            return Key.GetHashCode();
        }

        public bool IsMatch(string searchString)
        {
            bool eventPathContainsString = false;

#if UNITY_EDITOR
            // FMOD event paths are not compiled into the build, so these lines would throw errors.
            eventPathContainsString = Value.Open.Event.Path.Contains(searchString, StringComparison.OrdinalIgnoreCase) ||
                                      Value.Close.Event.Path.Contains(searchString, StringComparison.OrdinalIgnoreCase);
#endif

            return Key.ToString().Contains(searchString, StringComparison.OrdinalIgnoreCase) || eventPathContainsString;
        }
    }

    public class PopupAudioMap : ScriptableObject
    {
        [Searchable(FilterOptions = SearchFilterOptions.ISearchFilterableInterface)]
        [LabelText("Popups", Icon = SdfIconType.MenuButton)]
        [ListDrawerSettings(ShowFoldout = false, IsReadOnly = true, ListElementLabelName = "Key")]
        public List<PopupAudioEntry> Entries = new();

        #region Editor stuff
#if UNITY_EDITOR && ODIN_INSPECTOR
        [PropertyOrder(-1)]
        [HorizontalGroup("Buttons", width: 30)]
        [Button("", Icon = SdfIconType.ArrowClockwise, ButtonHeight = 30)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        private void Refresh()
        {
            if (Entries == null)
                Entries = new();

            var orphanEntries = Entries
                .Where(entry => !Enum.IsDefined(typeof(PopupType), entry.Key));

            orphanEntries.ForEach(entry => Entries.Remove(entry));

            foreach (PopupType key in Enum.GetValues(typeof(PopupType)))
            {
                if (!Entries.Any(entry => entry.Key == key))
                    Entries.Add(new PopupAudioEntry { Key = key });
            }
        }

        [HorizontalGroup("Buttons", width: 30)]
        [Button("", Icon = SdfIconType.PaintBucket, ButtonHeight = 30)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        private void AutoFill()
        {
            var autoFill = new AutoFillWindow();
            var window = OdinEditorWindow.InspectObjectInDropDown(autoFill);

            autoFill.OnFillClicked = eventRef =>
            {
                var emptyIndeces = Entries.Where(entry => entry.Value.Open.IsNull)
                .Select(entry => Entries.IndexOf(entry)).ToList();

                foreach (int index in emptyIndeces)
                {
                    var entry = Entries[index];
                    entry.Value.Open.Event = eventRef;
                    Entries[index] = entry;
                }

                window.Close();
            };
        }

        [HorizontalGroup("Buttons", width: 30)]
        [Button("", Icon = SdfIconType.Trash, ButtonHeight = 30)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        private void Clear()
        {
            var confirm = EditorUtility.DisplayDialog("Clear", "Are you sure you want to clear out all popup audio?", "OK", "Cancel");
            if (!confirm)
                return;

            Entries = new();
            Refresh();
        }

        [Serializable]
        [TypeInfoBox("This will fill any blank popup open sound with the sound you provide below.")]
        private class AutoFillWindow
        {
            [SerializeField]
            private EventReference audio;

            public Action<EventReference> OnFillClicked;

            [Button("Fill", Icon = SdfIconType.PaintBucket)]
            public void Fill()
            {
                OnFillClicked?.Invoke(audio);
            }
        }
#endif
        #endregion
    }
}