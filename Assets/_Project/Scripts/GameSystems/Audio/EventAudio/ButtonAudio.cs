using System.Collections.Generic;
using System.Linq;
using BitCraft.UI.Randy;
using UnityEngine;

namespace BitCraft.Audio
{
    public class ButtonAudio
    {
        private ButtonAudioMap map;
        private Dictionary<ButtonType, ButtonAudioSet> dictionary;

        public ButtonAudio(ButtonAudioMap map)
        {
            this.map = map;

            dictionary = map.Entries.ToDictionary(entry => entry.Key, entry => entry.Value);
            AbstractButton.OnAction += ButtonClick;
            AbstractButton.OnHovered += ButtonHover;
        }

        public void RebuildDictionary()
        {
            dictionary = map.Entries.ToDictionary(entry => entry.Key, entry => entry.Value);
        }

        private void ButtonHover(ButtonType type, Rect screenSpace)
        {
            // Disabled until hover sounds get looked at.

            //if (!dictionary.TryGetValue(type, out var audioSet))
            //    return;

            //if (audioSet.Hover.IsNull)
            //    return;

            //Audio.PlayOneShot(audioSet.Hover);
        }

        private void ButtonClick(ButtonType type, Rect screenSpace)
        {
            if (!dictionary.TryGetValue(type, out var audioSet))
                return;

            if (audioSet.Click.IsNull)
                return;

            Audio.PlayOneShot(audioSet.Click);
        }
    }
}