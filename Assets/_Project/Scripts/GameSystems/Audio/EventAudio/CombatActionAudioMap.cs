using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Audio
{
    [Serializable]
    public class CombatActionAudioEntry : MappingEntry
    {
        public AudioReference impactAudio;

        [HideInInspector]
        public string DisplayName;

        public override bool IsMatch(string searchString)
        {
            if (DisplayName.Contains(searchString, StringComparison.InvariantCultureIgnoreCase))
                return true;

            return false;
        }

        public override bool HasNoValue()
        {
            return impactAudio.IsNull;
        }

        public override bool HasCompleteValue()
        {
            return !impactAudio.IsNull;
        }

        protected override string GetLabel()
        {
            return DisplayName;
        }
    }

    public class CombatActionAudioMap : StaticDataAudioMap<CombatActionAudioEntry, CombatAction>
    {
#if UNITY_EDITOR
        protected override void Editor_UpdateEntry(CombatActionAudioEntry entry, CombatAction data)
        {
            base.Editor_UpdateEntry(entry, data);
            entry.DisplayName = data.DisplayName;
        }
#endif

        protected override string GetKey(CombatAction row)
        {
            return row.id.ToString();
        }
    }
}