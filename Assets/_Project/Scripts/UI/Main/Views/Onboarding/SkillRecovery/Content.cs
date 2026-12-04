using System;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class SkillRecoveryModal
    {
        public partial class Content : RishElement<ContentProps>
        {
            protected override Element Render() => VStack.Create(
                gap: 3,
                children:
                    new Children
                    {
                        H6.Create(className: "text-center", text: "Would you like to load your experience from the previous world? This will permanently raise your experience in all professions and skills to the values you had in the previous world. If you're currently at a higher experience in a skill, you will not go down in experience when loading. If you choose not to do this now, you cannot do it later."),
                        HStack.Create(
                            className: "align-items-center",
                            gap: 2,
                            children: new Children
                            {
                                SmallButton.Create(
                                    className: "flex-basis-50",
                                    label: "Don't Load",
                                    irreversible: true,
                                    action: SappyProps.OnDismiss),
                                SmallButton.Create(
                                    className: "flex-basis-50",
                                    label: "Load Experience",
                                    irreversible: true,
                                    action: Sappy.LoadExperience)
                            }),
                    });

            [SapTarget]
            private void LoadExperience()
            {
                SpacetimeService.global.Reducers.PlayerRestoreSkills(Player.LocalEntityId);
                OnDismiss();
            }
        }

        [RishValueType]
        public struct ContentProps
        {
            public Action onDismiss;
        }

    }
}