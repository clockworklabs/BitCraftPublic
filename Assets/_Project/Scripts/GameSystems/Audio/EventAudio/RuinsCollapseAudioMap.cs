using Sirenix.OdinInspector;
using System.Collections;
using UnityEngine;

namespace BitCraft.Audio
{
    public class RuinsCollapseAudioMap : ScriptableObject
    {
        [InfoBox("This plays on loop while the ruins are caving in (i.e. when the cave-in timer is ticking down.)")]
        public AudioReference CollapsingLoop;

        [InfoBox("This plays once when the cave-in timer expires, or the player exits the ruins while it's caving in.")]
        public AudioReference FinalCollapse;
    }
}