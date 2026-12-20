using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class WatchtowerModal
    {
        public partial class BattleInfo : RishElement<BattleInfoProps>
        {
            protected override Element Render()
            {
                var defendersEmpireName = H5.Create(className: "text-sea", text: Props.defenderEmpireName, skipI18N: true);
                var defendersSideInfo = VStack.Create(
                    className: new ClassName
                    {
                        "battle-side-info",
                        Props.side == SiegeSide.Attacker ? "align-items-end" : null,
                        "text-sea"
                    },
                    gap: 2,
                    children: new Children
                    {
                        HStack.Create(
                            className: "align-items-center",
                            gap: 2,
                            children: new Children
                            {
                                Icon.Create(size: 2, symbol: BasicIcons.Heart),
                                H4.Create(text: $"{Props.shieldCharge + Props.towerHealth}")
                            }),
                        P.Create(
                            className: Props.defenderSecondsLeft <= 0
                                ? "hidden"
                                : null,
                            text: $"Will last {{0}}|~{TimeFormat.Medium(Props.defenderSecondsLeft)}")
                    });
                var defendersSideDetails = H6.Create(className: "text-sea", text: "Tower Energy");

                var attackersEmpireName = H5.Create(className: "text-red", text: Props.attackerEmpireName, skipI18N: true);
                var attackersSideInfo = VStack.Create(
                    className: new ClassName
                    {
                        "battle-side-info",
                        Props.side == SiegeSide.Defender ? "align-items-end" : null,
                        "text-red"
                    },
                    gap: 2,
                    children: new Children
                    {
                        HStack.Create(
                            className: "align-items-center",
                            gap: 2,
                            children: new Children
                            {
                                Icon.Create(size: 2, symbol: BasicIcons.Weapon),
                                H4.Create(text: $"{Props.attackCharge}")
                            }),
                        P.Create(
                            className: Props.attackerSecondsLeft <= 0
                                ? "hidden"
                                : null,
                            text: $"Will last {{0}}|~{TimeFormat.Medium(Props.attackerSecondsLeft)}")
                    });
                var attackersSideDetails = H6.Create(className: "text-red", text: "Attack Charge");

                return ComplexContainer.Create(
                    content: VStack.Create(
                        className: "p-5",
                        gap: 3,
                        children: new Children
                        {
                            VStack.Create(
                                className: "text-center",
                                gap: 2,
                                children: new Children
                                {
                                    H3.Create(text: Props.side == SiegeSide.Defender ? "Under siege" : "Sieging"),
                                    P.Create(text: $"Siege ongoing for {{0}}|~{TimeFormat.Long(Props.siegeTotalSeconds)}")
                                }),
                            RTL.Create(className: "align-self-center", size: RTL.Size.S600, details: 1),
                            HStack.Create(
                                className: "justify-content-between",
                                children: Props.side switch
                                {
                                    SiegeSide.Defender => new Children
                                    {
                                        defendersEmpireName,
                                        attackersEmpireName
                                    },
                                    SiegeSide.Attacker => new Children
                                    {
                                        attackersEmpireName,
                                        defendersEmpireName
                                    }
                                }),
                            HStack.Create(
                                className: "align-items-end",
                                children: new Children
                                {
                                    Props.side switch
                                    {
                                        SiegeSide.Defender => defendersSideInfo,
                                        SiegeSide.Attacker => attackersSideInfo
                                    },
                                    VStack.Create(
                                        className: new ClassName
                                        {
                                            "flex-grow-1",
                                            "text-center"
                                        },
                                        gap: 2,
                                        children: new Children
                                        {
                                            H4.Create(text: Props.nextBattleEnergy.ToString()),
                                            P.Create(text: "Energy attack in"),
                                            H4.Create(text: TimeFormat.Numeric(Props.nextBattleInSeconds)),
                                        }),
                                    Props.side switch
                                    {
                                        SiegeSide.Defender => attackersSideInfo,
                                        SiegeSide.Attacker => defendersSideInfo
                                    }
                                }),
                            SiegeBar.Create(
                                side: Props.side,
                                towerEnergy: Props.towerHealth + Props.shieldCharge,
                                attackCharge: Props.attackCharge,
                                nextBattleEnergy: Props.nextBattleEnergy),
                            HStack.Create(
                                className: "justify-content-between",
                                children: Props.side switch
                                {
                                    SiegeSide.Defender => new Children
                                    {
                                        defendersSideDetails,
                                        attackersSideDetails
                                    },
                                    SiegeSide.Attacker => new Children
                                    {
                                        attackersSideDetails,
                                        defendersSideDetails
                                    }
                                })
                        }));
            }
        }

        [RishValueType]
        public struct BattleInfoProps
        {
            public SiegeSide side;

            public RishString defenderEmpireName;
            public RishString attackerEmpireName;

            public int shieldCharge;
            public int towerHealth;
            public int attackCharge;

            public long siegeTotalSeconds;

            public int nextBattleInSeconds;
            public int nextBattleEnergy;

            public long attackerSecondsLeft;
            public long defenderSecondsLeft;
        }
    }
}