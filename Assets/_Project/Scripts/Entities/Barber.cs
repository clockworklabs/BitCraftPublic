using System;
using System.Collections;
using UnityEngine;
using DialogueSource = BitCraft.UI.Randy.DialogueSource;

namespace BitCraft
{
    public class Barber : TravelerEntity
    {
        [SerializeField]
        private Animator otherAnimator;
        
        protected override DialogueSource DialogueSource => DialogueSource.Twins;
        protected override string TravellerName => "Varu & Laru";
        protected override string WelcomeDialogue => "Welcome!\nHey There!\nWe know just what you need, making you look your best is our specialty!";
        protected override string[] LoreDialogue => _loreDialogue;

        private static readonly string[] _loreDialogue =
        {
            "Us? We're Varu and Laru. We're sisters!\nIf you need your mask swapped, I can help, and Varu can help if you need a new hairstyle!"
        };

        protected override IEnumerator Idle()
        {
            yield return null;
        }

        protected override void DoToAnimator(Action<Animator> action)
        {
            base.DoToAnimator(action);
            if (otherAnimator != null)
            {
                action.Invoke(otherAnimator);
            }
        }
    }
}