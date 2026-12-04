using BitCraft.UI.Randy;

namespace BitCraft.Audio
{
    public class DialogueAudio
    {
        private DialogueAudioMap map;

        public DialogueAudio(DialogueAudioMap map)
        {
            this.map = map;

            DialogueContext.OnShow += DialogueShow;
            DialogueContext.OnNext += DialogueNext;
            DialogueContext.OnHide += DialogueEnd;
        }

        private void DialogueShow(DialogueSource speaker)
        {
            if (map.TryGetEntryForSpeaker(speaker, out var entry) && !entry.StartConversation.IsNull)
                Audio.PlayOneShot(entry.StartConversation);
        }

        private void DialogueNext(DialogueProps props)
        {
            if (map.TryGetEntryForSpeaker(props.speaker, out var entry) && !entry.NextDialogue.IsNull)
                Audio.PlayOneShot(entry.NextDialogue);
        }

        private void DialogueEnd(DialogueSource speaker)
        {
            if (map.TryGetEntryForSpeaker(speaker, out var entry) && !entry.EndDialogue.IsNull)
                Audio.PlayOneShot(entry.EndDialogue);
        }
    }
}