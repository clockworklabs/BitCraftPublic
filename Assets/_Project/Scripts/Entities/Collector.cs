using System.Collections;
using BitCraft.UI.Randy;

namespace BitCraft
{
    public class Collector : TravelerEntity
    {
        protected override DialogueSource DialogueSource => DialogueSource.Heimlich;
        protected override string TravellerName => "Heimlich";
        protected override string WelcomeDialogue => "Welcome!\nCome to see my collection, have you?";
        protected override string[] LoreDialogue => _loreDialogue;

        private static readonly string[] _loreDialogue =
        {
            "I've been collecting trinkets and doodads for a long time. I'd be willing to part with some of them... if you have something to offer.\n"
        };

        protected override IEnumerator Idle()
        {
            yield return null;
        }
    }
}