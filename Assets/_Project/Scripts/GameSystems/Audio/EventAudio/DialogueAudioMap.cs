using Sirenix.OdinInspector;
using System;
using BitCraft.UI.Randy;
using UnityEngine;

namespace BitCraft.Audio
{
    public class DialogueAudioMap : ScriptableObject
    {
        [Serializable]
        public struct DialogueAudioMapEntry
        {
            public DialogueSource Speaker;
            public AudioReference StartConversation;
            public AudioReference NextDialogue;
            public AudioReference EndDialogue;
        }

        [ListDrawerSettings(ListElementLabelName = "Speaker")]
        public DialogueAudioMapEntry[] Entries;

        public bool TryGetEntryForSpeaker(DialogueSource speaker, out DialogueAudioMapEntry entry)
        {
            for (int i = 0; i < Entries.Length; i++)
            {
                if (Entries[i].Speaker == speaker)
                {
                    entry = Entries[i];
                    return true;
                }
            }

            entry = default;
            return false;
        }
    }
}