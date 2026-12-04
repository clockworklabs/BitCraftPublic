using System;
using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    [Serializable]
    public class ShowHeroAlert : AtomicAction
    {
        [SerializeField]
        private string subtitle;
        [SerializeField]
        private string title;

        [SerializeField, InlineProperty]
        private OnboardingRichTextbox text;

        [SerializeField]
        private string backgroundSpriteAddress;
        [SerializeField]
        private string foregroundSpriteAddress;

        [SerializeField]
        private string actionText;

        public override string Description => "Shows a hero alert, with a background image, a foreground image a title (subtitle + title) and some text explaining.";

        private int ID { get; set; }

        public override void Execute()
        {
            ID = HeroAlert.Show(new HeroAlertData
            {
                subtitle = subtitle,
                title = title,
                body = text.GetParsedText(),
                backgroundSpriteAddress = backgroundSpriteAddress,
                foregroundSpriteAddress = foregroundSpriteAddress,
                actionText = actionText,
                action = Done
            });
        }

        public override void Tick() { }

        public override void SkipState()
        {
            HeroAlert.Dequeue(ID);
        }

        public override void Cleanup() { }
    }
}