using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Audio
{
    public class PopupAudio
    {
        private PopupAudioMap map;
        private Dictionary<PopupType, PopupAudioSet> dictionary;

        public PopupAudio(PopupAudioMap map)
        {
            this.map = map;

            dictionary = map.Entries.ToDictionary(entry => entry.Key, entry => entry.Value);
            PopupEvents.OnPopupOpen += PopupOpen;
            PopupEvents.OnPopupClose += PopupClose;
        }

        private void PopupOpen(PopupType type)
        {
            if (!dictionary.TryGetValue(type, out var audioSet))
                return;

            if (audioSet.Open.IsNull)
                return;

            Audio.PlayOneShot(audioSet.Open);
        }

        private void PopupClose(PopupType type)
        {
            if (!dictionary.TryGetValue(type, out var audioSet))
                return;

            if (audioSet.Close.IsNull)
                return;

            Audio.PlayOneShot(audioSet.Close);
        }

#if UNITY_EDITOR
        [DisplayAsString, ShowInInspector]
        [PropertyOrder(-2), FoldoutGroup("Debugging"), HorizontalGroup("Debugging/Queues")]
        [ListDrawerSettings(IsReadOnly = true, ShowFoldout = false)]
        private List<PopupType> RecentlyOpenedPopups = new();

        [DisplayAsString, ShowInInspector]
        [HorizontalGroup("Debugging/Queues")]
        [ListDrawerSettings(IsReadOnly = true, ShowFoldout = false)]
        private List<PopupType> RecentlyClosedPopups = new();

        public void DebugRegisterPopupOpen(PopupType popupType)
        {
            RecentlyOpenedPopups.Insert(0, popupType);
            if (RecentlyOpenedPopups.Count > 5)
                RecentlyOpenedPopups.RemoveAt(5);
        }

        public void DebugRegisterPopupClose(PopupType popupType)
        {
            RecentlyClosedPopups.Insert(0, popupType);
            if (RecentlyClosedPopups.Count > 5)
                RecentlyClosedPopups.RemoveAt(5);
        }

        [InfoBox("If you've made a change while the game is running, click this and the change will reflect ingame.")]
        [Button("Runtime Update", ButtonHeight = 30, Icon = SdfIconType.Upload)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        public void RebuildDictionary()
        {
            dictionary = map.Entries.ToDictionary(entry => entry.Key, entry => entry.Value);
        }
#endif
    }
}