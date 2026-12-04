using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class WatchtowerModal
    {
        public partial class SiegeBar : RishElement<BalanceBarProps>
        {
            protected override Element Render()
            {
                var totalEnergy = Props.towerEnergy + Props.attackCharge;
                var totalMultiplier = 1f / totalEnergy;

                var maxEnergy = (ParametersDesc.Values?.EmpireNodeMaxEnergy ?? 10000) * totalMultiplier; // This is for the playground to work in case ParametersDesc isn't loaded
                var towerEnergy = Props.towerEnergy * totalMultiplier;
                var attackCharge = Props.attackCharge * totalMultiplier;

                var tower = Mathf.Min(towerEnergy, maxEnergy);
                var extraTower = towerEnergy - tower;
                var attack = Mathf.Min(attackCharge, maxEnergy);
                var extraAttack = attackCharge - attack;
                var battle = Props.nextBattleEnergy * totalMultiplier;

                var towerBattleSide = Mathf.Min(tower + extraTower, battle);
                var attackerBattleSide = Mathf.Min(attack + extraAttack, battle);

                var battleWidth = attackerBattleSide + towerBattleSide;

                var attacker0 = MotionDiv.Create(
                    className: "bg-maroon",
                    initial: new Initial { width = false },
                    animate: new Target { width = Length.Percent(attack * 100) });
                var attacker1 = extraAttack > 0
                    ? MotionDiv.Create(
                        className: "bg-red",
                        initial: new Initial { width = false },
                        animate: new Target { width = Length.Percent(extraAttack * 100) })
                    : Element.Null;

                var defender1 = extraTower > 0
                    ? MotionDiv.Create(
                        className: "bg-sea",
                        initial: new Initial { width = false },
                        animate: new Target { width = Length.Percent(extraTower * 100) })
                    : Element.Null;

                return Div.Create(
                    attributes: Props.attributes + "siege-bar",
                    children: new Children
                    {
                        Div.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                Props.side switch
                                {
                                    SiegeSide.Defender => "flex-row-reverse",
                                    SiegeSide.Attacker => "flex-row"
                                },
                                "align-items-stretch",
                                "bg-azure"
                            },
                            children: new Children
                            {
                                attacker0,
                                attacker1,
                                defender1,
                                // MotionDiv.Create(
                                //     className: new ClassName
                                //     {
                                //         "position-absolute",
                                //         "top-0",
                                //         "bottom-0",
                                //         "themed"
                                //     },
                                //     initial: new Initial
                                //     {
                                //         left = false,
                                //         width = false
                                //     },
                                //     animate: new Target
                                //     {
                                //         left = Length.Percent((attack - attackerEnergySide) * 100),
                                //         width = Length.Percent(energyWidth * 100)
                                //     },
                                //     children: Div.Create(
                                //         className: new ClassName
                                //         {
                                //             "siege-bar-pattern",
                                //             "flex-grow-1",
                                //             "themed",
                                //             "tint-wine--50"
                                //         },
                                //         backgroundSpriteAddress: "UI/siegebar-pattern"))
                                Image.Create( // TODO: Above animated version fails to repeat the background for some reason
                                    className: new ClassName
                                    {
                                        "siege-bar-pattern",
                                        "position-absolute",
                                        "top-0",
                                        "bottom-0",
                                        "themed",
                                        "tint-wine--50"
                                    },
                                    style: new Style
                                    {
                                        left = Length.Percent(Props.side switch
                                        {
                                            SiegeSide.Defender => tower + extraTower - towerBattleSide,
                                            SiegeSide.Attacker => attack + extraAttack - attackerBattleSide
                                        } * 100),
                                        width = Length.Percent(battleWidth * 100)
                                    },
                                    spriteAddress: "UI/siegebar-pattern")
                            }),
                        Div.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "border-h1",
                                "themed",
                                "border-wine--2"
                            })
                    });
            }
        }

        [RishValueType]
        public struct BalanceBarProps
        {
            [Expand]
            public VisualAttributes attributes;

            public SiegeSide side;

            public int attackCharge;
            public int towerEnergy;

            public int nextBattleEnergy;
        }
    }
}