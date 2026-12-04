using System.Collections;
using DialogueSource = BitCraft.UI.Randy.DialogueSource;

namespace BitCraft
{
    public class Tamer : TravelerEntity
    {
        protected override DialogueSource DialogueSource => DialogueSource.Tamer;
        protected override string TravellerName => "Alesi";
        protected override string WelcomeDialogue => "Hello, little one.";
        protected override string[] LoreDialogue => _loreDialogue;

        private static readonly string[] _loreDialogue =
        {
            "I am Alesi, the keeper of what remained, and the guardian of those who call this place home.",
            "The halls are mine to guard, and yours to tread...if you tread with care."
        };

        protected override IEnumerator Idle()
        {
            yield return null;
        }
    }
}