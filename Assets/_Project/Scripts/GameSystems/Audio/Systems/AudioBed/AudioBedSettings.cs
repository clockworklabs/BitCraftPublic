using FMODUnity;
using Sirenix.OdinInspector;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Audio
{
    [TypeInfoBox("These events will all play from the start of the game to the end of the game. They're all expected to be 2D sounds.")]
    public class AudioBedSettings : ScriptableObject
    {
        public AudioReference[] Events;
    }
}