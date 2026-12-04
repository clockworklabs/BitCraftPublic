using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Audio
{
    [Serializable]
    public class DeathAudioMapEntry : MappingEntry
    {
        [EmbeddedProperty]
        public AudioReference deathAudio;

        public override bool IsMatch(string searchString)
        {
            if (Key.Contains(searchString, StringComparison.InvariantCultureIgnoreCase))
                return true;

            return false;
        }

        public override bool HasNoValue()
        {
            return deathAudio.IsNull;
        }

        public override bool HasCompleteValue()
        {
            return !deathAudio.IsNull;
        }
    }

    [TypeInfoBox("This is used to decide which audio to play when an Enemy dies. We can't use the Animations SFX system " +
                 "because dropping a cargo would result in that enemy playing its death sound.")]
    public class DeathAudioMap : StaticDataAudioMap<DeathAudioMapEntry, Enemy>
    {
        protected override string GetKey(Enemy row)
        {
            return row.type.ToString();
        }
    }
}