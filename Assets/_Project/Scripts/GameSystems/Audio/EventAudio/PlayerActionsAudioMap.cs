using Sirenix.OdinInspector;
using System.Collections;
using UnityEngine;

namespace BitCraft.Audio
{
    public class PlayerActionsAudioMap : ScriptableObject
    {
        [InfoBox("This happens whenever the player clicks on an object in the world to perform an action on it. For example, right clicking a tree once will play this sound, and the player will go chop.")]
        public AudioReference DefaultAction;
    }
}