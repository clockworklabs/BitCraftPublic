using System.Collections;
using DialogueSource = BitCraft.UI.Randy.DialogueSource;

namespace BitCraft
{
    public class Svim : TravelerEntity
    {
        protected override DialogueSource DialogueSource => DialogueSource.Svim;
        protected override string TravellerName => "Svim";
        protected override string WelcomeDialogue => "Welcome!";
        protected override string[] LoreDialogue => _loreDialogue;

        private static readonly string[] _loreDialogue =
        {
            "I AM SVIM!"
        };

        protected override IEnumerator Idle()
        {
            yield return null;
        }
    }
}