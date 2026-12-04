using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using UnityEngine;

namespace BitCraft.Audio
{
    [Serializable]
    public class ExtractDepletionEntry : MappingEntry
    {
        public string Label => $"{Name} [{Skill}]";

        [HideInInspector]
        public string Name, Skill;

        [EmbeddedProperty]
        public AudioReference DepletionAudio;

        public override bool IsMatch(string searchString)
        {
            bool tagMatch = Label.Contains(searchString, StringComparison.InvariantCultureIgnoreCase);
            bool eventPathMatch = false;

#if UNITY_EDITOR
            eventPathMatch = DepletionAudio.Event.IsNull ? false : DepletionAudio.Event.Path.Contains(searchString, StringComparison.InvariantCultureIgnoreCase);
#endif
            return tagMatch || eventPathMatch;
        }

        protected override string GetLabel()
        {
            return Label;
        }

        public override bool HasNoValue()
        {
            return DepletionAudio.IsNull;
        }

        public override bool HasCompleteValue()
        {
            return !DepletionAudio.IsNull;
        }
    }

    [TypeInfoBox("Whenever the player has fully extracted materials from an object, the sound listed for that resource will play. This is for when a resource is fully depleted, or an item of cargo on the ground has been fully harvested.")]
    public class ExtractDepletionAudioMap : StaticDataAudioMap<ExtractDepletionEntry, Extraction>
    {
        protected override string GetKey(Extraction row)
        {
            return row.id.ToString();
        }

#if UNITY_EDITOR
        protected override void Editor_UpdateEntry(ExtractDepletionEntry entry, Extraction data)
        {
            base.Editor_UpdateEntry(entry, data);
            entry.Name = data.DisplayName;
            entry.Skill = data.levelRequirements?[0] != null && data.levelRequirements[0].Valid
                ? data.levelRequirements[0].Skill.DisplayName
                : "Null Skill";
        }
#endif
    }
}