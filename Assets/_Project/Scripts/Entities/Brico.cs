using System.Collections;
using DialogueSource = BitCraft.UI.Randy.DialogueSource;

namespace BitCraft
{
    public class Brico : TravelerEntity
    {
        protected override DialogueSource DialogueSource => DialogueSource.Brico;
        protected override string TravellerName => "Brico";
        protected override string WelcomeDialogue => "Hello there!\nIf you have an interest in construction, you've come to the right place!";
        protected override string[] LoreDialogue => _loreDialogue;

        private static readonly string[] _loreDialogue =
        {
            "Name's Brico!\nI've been building stuff for centuries and I ain't about to stop now!"
        };

        protected override IEnumerator Idle()
        {
            yield return null;
        }
    }
}