using BitCraft.Internationalization;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class WatchtowerModal
    {
        public partial class SiegeCallToAction : RishElement<SiegeCallToActionProps>
        {
            public enum Side { Defender, Attacker }
            public enum State { Clashing, AboutToWin, AboutToLose }

            protected override Element Render()
            {
                var playerIsMemberOfEmpire = Props.playerEmpireEntityId == Props.empireEntityId;

                return Div.Create(
                    key: Props.state switch
                    {
                        State.Clashing => 1,
                        State.AboutToWin => 2,
                        State.AboutToLose => 3
                    },
                    children: new Children
                    {
                        SimpleContainer.Create(
                            content: VStack.Create(
                                className: new ClassName
                                {
                                    "p-4",
                                    "pt-5",
                                    "text-center"
                                },
                                gap: 3,
                                children: new Children
                                {
                                    H6.Create(text: Props.empireName, skipI18N: true),
                                    H4.Create(text: Props.side switch
                                    {
                                        SiegeSide.Defender => "Defending",
                                        SiegeSide.Attacker => "Attacking"
                                    }),
                                    FlexibleRTL.Create(className: "flex-grow-1"),
                                    Props.state != State.Clashing
                                        ? Square.Create(
                                            className: new ClassName
                                            {
                                                "p-3",
                                                "tint-sand--2",
                                                "align-items-center",
                                                "text-center"
                                            },
                                            radius: 2,
                                            children: playerIsMemberOfEmpire
                                                ? BadgeLabel.Create(
                                                    badge: BasicIcons.Exclaim,
                                                    label: Props.state switch
                                                    {
                                                        State.AboutToWin => "Your empire will win in the next battle! Keep it up!",
                                                        State.AboutToLose => "Your empire will lose in the next battle! Immediately add more energy!"
                                                    })
                                                : P.Create(text: Props.state switch
                                                {
                                                    State.AboutToWin => $"{{0}} will win in the next battle! Donate energy to ensure conquest.|~{I18N.DontLocalize(Props.empireName)}",
                                                    State.AboutToLose => $"{{0}} will lose in the next battle! Donate energy to continue conquest.|~{I18N.DontLocalize(Props.empireName)}"
                                                }))
                                        : Element.Null,
                                    P.Create(
                                        text: Props.side switch
                                        {
                                            SiegeSide.Defender => playerIsMemberOfEmpire
                                                ? "Charge the shield with <style=highlight>Hexite Capsules</style> to defend this Watchtower."
                                                : "Charge the shield with <style=highlight>Hexite Capsules</style> to help defend this Watchtower.",
                                            SiegeSide.Attacker => playerIsMemberOfEmpire
                                                ? "Charge the attack with <style=highlight>Hexite Capsules</style> to conquer this Watchtower."
                                                : "Charge the attack with <style=highlight>Hexite Capsules</style> to help conquer this Watchtower."
                                        },
                                        enableRichText: true),
                                    LargeButton.Create(action: AddEnergy, label: "Add Energy")
                                })),
                        Square.Create(
                            className: new ClassName
                            {
                                "siege-cta-badge",
                                Props.side switch
                                {
                                    SiegeSide.Defender => "tint-sea",
                                    SiegeSide.Attacker => "tint-red"
                                },
                                "position-absolute",
                                "left-50",
                                "translate-middle",
                                "text-white",
                                "justify-content-center",
                                "align-items-center"
                            },
                            radius: 2,
                            children: Icon.Create(
                                size: 3,
                                symbol: Props.side switch
                                {
                                    SiegeSide.Defender => BasicIcons.Armor,
                                    SiegeSide.Attacker => BasicIcons.Weapon
                                }))
                    });
            }

            private void AddEnergy()
            {
                if (Props.playerEmpireEntityId == Props.empireEntityId)
                {
                    RequestManager.Shared.EmpireAddSiegeSupplies(Props.entityId);
                }
                else
                {
                    RequestManager.Shared.EmpireAddSiegeSupplies(Props.entityId, Props.empireEntityId);
                }
            }

            private void ViewEmpire() => OnEmpireInspection?.Invoke(Props.entityId, Props.empireEntityId);
        }

        [RishValueType]
        public struct SiegeCallToActionProps
        {
            public ulong entityId;

            public SiegeSide side;
            public SiegeCallToAction.State state;

            public ulong playerEmpireEntityId;

            public ulong empireEntityId;
            public RishString empireName;
        }
    }
}