using System.Collections;
using UnityEngine;
using BitCraft.UI.Randy;

namespace BitCraft
{
    public class Slayer : TravelerEntity
    {
        protected override DialogueSource DialogueSource => DialogueSource.Slayer;
        protected override string TravellerName => "Ramparte";

        protected override string WelcomeDialogue =>
            "Hello, little one.";

        protected override string[] LoreDialogue => _loreDialogue;

        private static readonly string[] _loreDialogue =
        {
            "Who am I? Hmph.",
            "Name's Ramparte. I was built for war... and left behind when it ended.",
            "That's all you need to know."
        };

        protected override IEnumerator Idle()
        {
            yield return null;
        }
    }
}