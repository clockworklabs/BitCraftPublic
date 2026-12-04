using System.Collections;
using UnityEngine;
using BitCraft.UI.Randy;

namespace BitCraft
{
    public class Trader : TravelerEntity
    {
        [SerializeField]
        private Vector2 _readTimeMinMax = new Vector2(15f, 20f);

        [SerializeField]
        private float _idleVariationChances = 0.15f;

        protected override DialogueSource DialogueSource => DialogueSource.Rumbagh;
        protected override string TravellerName => "Rumbagh";

        protected override string WelcomeDialogue =>
            "Welcome to my camp, I am resting here a while. I have been traveling the land, doing what I know.\nAre you interested in what I have to offer?";

        protected override string[] LoreDialogue => _loreDialogue;

        private static readonly string[] _loreDialogue =
        {
            "I've been collecting things I've found in my search for information, do you see anything you like?"
        };

        private static readonly int IdleRandom2Hash = Animator.StringToHash("IdleRandom2");
        private static readonly int IdleRandom1Hash = Animator.StringToHash("IdleRandom1");

        // LoreDialogue1 has been unused for a while, but I'm keeping it here because it seems interesting.
        private const string LoreDialogue1 =
            "Rumbagh, the Scholar, they call me. I'm trying to understand the secrets of this world by collecting knowledge.\nI am a Mak, like you.";

        protected override IEnumerator Idle()
        {
            while (true)
            {
                float readTime = Random.Range(_readTimeMinMax.x, _readTimeMinMax.y);
                yield return new WaitForSeconds(readTime);
                if (Random.Range(0f, 1f) <= _idleVariationChances)
                {
                    DoToAnimator(a => a.SetTrigger(IdleRandom2Hash));
                }
                else
                {
                    DoToAnimator(a => a.SetTrigger(IdleRandom1Hash));
                }
            }
        }

        protected override void OnResetIdle()
        {
            DoToAnimator(a => a.ResetTrigger(IdleRandom1Hash));
            DoToAnimator(a => a.ResetTrigger(IdleRandom2Hash));
        }
    }
}