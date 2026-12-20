using System;
using BitCraft.Internationalization;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class AddAuthorityHeader : RishElement<AddAuthorityHeaderProps>
        {
            protected override Element Render() => VStack.Create(
                className: "text-center",
                gap: 3,
                children: new Children
                {
                    HStack.Create(
                        gap: 3,
                        children: new Children
                        {
                            FlexibleRTL.Create(
                                className: new ClassName
                                {
                                    "flex-grow-1",
                                    "themed",
                                    "tint-sand"
                                },
                                customColor: true),
                            H4.Create(text: Props.rankTitle, skipI18N: true),
                            FlexibleRTL.Create(
                                className: new ClassName
                                {
                                    "flex-grow-1",
                                    "themed",
                                    "tint-sand"
                                },
                                customColor: true)
                        }),
                    H3.Create(text: "Add Authority"),
                    P.Create(text: Props.searchedPlayerEntityId == 0 ? "Search for a player by name." : $"Make this player a {{0}} in your empire?|~{I18N.DontLocalize(Props.rankTitle)}"),
                });
        }

        [RishValueType]
        public struct AddAuthorityHeaderProps
        {
            public RishString rankTitle;
            public ulong searchedPlayerEntityId;
        }
    }
}