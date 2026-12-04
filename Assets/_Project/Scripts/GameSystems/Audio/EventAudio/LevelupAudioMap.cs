using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.StaticData;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.Audio
{
    [Serializable]
    public class LevelupAudioMapEntry : MappingEntry
    {
        [EmbeddedProperty]
        public AudioReference Audio;

        public override bool IsMatch(string searchString)
        {
            return Key.Contains(searchString, StringComparison.InvariantCultureIgnoreCase);
        }

        public override bool HasNoValue()
        {
            return Audio.IsNull;
        }

        public override bool HasCompleteValue()
        {
            return !Audio.IsNull;
        }

        protected override string GetLabel()
        {
            return $"UI LevelUp {Key}";
        }
    }

    public class LevelupAudioMap : StaticDataAudioMap<LevelupAudioMapEntry, Skill>
    {
        public AudioReference levelUpWorldspaceSfx;

        protected override string GetKey(Skill row)
        {
            return row.skillName;
        }
    }
}