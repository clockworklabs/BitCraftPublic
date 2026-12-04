using Sirenix.OdinInspector;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Audio
{
    public class InputFieldAudio : ScriptableObject
    {
        [InlineProperty, HideLabel, BoxGroup("Sound per keystroke")]
        public AudioReference SoundPerKeystroke;
    }
}