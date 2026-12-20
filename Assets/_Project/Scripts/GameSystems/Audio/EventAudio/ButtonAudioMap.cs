using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.UI.Randy;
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
    public struct ButtonAudioSet
    {
        [HideLabel, Title("Click", horizontalLine: false)]
        public AudioReference Click;

        [HideLabel, Title("Hover", horizontalLine: false)]
        public AudioReference Hover;
    }

    [Serializable]
    public struct ButtonAudioEntry : IEqualityComparer<ButtonAudioEntry>, ISearchFilterable
    {
        [HideInInspector]
        public ButtonType Key;

        [InlineProperty, HideLabel]
        public ButtonAudioSet Value;

        public bool Equals(ButtonAudioEntry x, ButtonAudioEntry y)
        {
            return x.Key == y.Key;
        }

        public int GetHashCode(ButtonAudioEntry obj)
        {
            return Key.GetHashCode();
        }

        public bool IsMatch(string searchString)
        {
            bool eventPathContainsString = false;

#if UNITY_EDITOR
            // FMOD event paths are not compiled into the build, so these lines would throw errors.
            eventPathContainsString = Value.Click.Event.Path.Contains(searchString, StringComparison.OrdinalIgnoreCase) ||
                                      Value.Hover.Event.Path.Contains(searchString, StringComparison.OrdinalIgnoreCase);
#endif

            return Key.ToString().Contains(searchString, StringComparison.OrdinalIgnoreCase) || eventPathContainsString;
        }
    }

    public class ButtonAudioMap : ScriptableObject
    {
        [Searchable(FilterOptions = SearchFilterOptions.ISearchFilterableInterface)]
        [LabelText("Buttons", Icon = SdfIconType.MenuButton)]
        [ListDrawerSettings(ShowFoldout = false, IsReadOnly = true, ListElementLabelName = "Key")]
        public List<ButtonAudioEntry> Entries = new();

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
                .Where(entry => !Enum.IsDefined(typeof(ButtonType), entry.Key));

            orphanEntries.ForEach(entry => Entries.Remove(entry));

            foreach (ButtonType key in Enum.GetValues(typeof(ButtonType)))
            {
                if (!Entries.Any(entry => entry.Key == key))
                    Entries.Add(new ButtonAudioEntry { Key = key });
            }
        }

        [HorizontalGroup("Buttons", width: 30)]
        [Button("", Icon = SdfIconType.PaintBucket, ButtonHeight = 30)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        private void AutoFill()
        {
            var autoFill = new AutoFillWindow();
            var window = OdinEditorWindow.InspectObjectInDropDown(autoFill);

            autoFill.OnFillClicked = path =>
            {
                var emptyIndeces = Entries.Where(entry => entry.Value.Click.IsNull)
                .Select(entry => Entries.IndexOf(entry)).ToList();

                foreach (int index in emptyIndeces)
                {
                    var entry = Entries[index];
                    entry.Value.Click.Event = EventReference.Find(path);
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
            var confirm = EditorUtility.DisplayDialog("Clear", "Are you sure you want to clear out all button audio?", "OK", "Cancel");
            if (!confirm)
                return;

            Entries = new();
            Refresh();
        }

        [Serializable]
        [TypeInfoBox("This will fill any blank button click sound with the sound you provide below.")]
        private class AutoFillWindow
        {
            [SerializeField]
            private string audioPath;

            public Action<string> OnFillClicked;

            [Button("Fill", Icon = SdfIconType.PaintBucket)]
            public void Fill()
            {
                OnFillClicked?.Invoke(audioPath);
            }
        }
#endif
        #endregion
    }
}