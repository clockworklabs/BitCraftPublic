using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class PlayerStatusHUD
    {
        public partial class TeleportBar : RishElement<NoProps, TeleportBarState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.TeleportationEnergyState.OnUpdate += OnTeleportationEnergyUpdate;
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate += OnCharacterStatsUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.TeleportationEnergyState.OnUpdate -= OnTeleportationEnergyUpdate;
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate -= OnCharacterStatsUpdate;
            }

            protected override Element Render()
            {
                var value = State.value / (float)State.maxValue;

                return SmallTooltip.Create(
                    content: HStack.Create(
                        className: new ClassName
                        {
                            "satiation-and-teleport-width",
                            "align-items-center",
                            "pointer-detection"
                        },
                        gap: 2,
                        reversed: true,
                        children: new Children
                        {
                            Icon.Create(size: 2, symbol: BasicIcons.Teleport),
                            SimpleProgressBar.Create(
                                className: "flex-grow-1",
                                value: value,
                                context: UIContext.HUD,
                                size: SimpleProgressBar.Size.Size2,
                                color: value <= 0.2f ? SimpleProgressBar.Color.Red : SimpleProgressBar.Color.Default)
                        }),
                    tooltipContent: StatTooltip.Create(CharacterStatType.MaxTeleportationEnergy));
            }

            private void OnTeleportationEnergyUpdate(EventContext ctx, TeleportationEnergyState oldValue, TeleportationEnergyState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                SetValue(Mathf.FloorToInt(newValue.Energy));
            }

            private void OnCharacterStatsUpdate(EventContext dbEvent, CharacterStatsState oldValue, CharacterStatsState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                SetMaxValue(Mathf.FloorToInt(newValue.GetStat(CharacterStatType.MaxTeleportationEnergy)));
            }
        }

        [RishValueType]
        public struct TeleportBarState
        {
            public int value;
            public int maxValue;

            [Default]
            private static TeleportBarState Default => new()
            {
                value = Mathf.FloorToInt(TeleportationEnergyState.Get(Player.LocalEntityId).Energy),
                maxValue = Mathf.FloorToInt(CharacterStatsState.Stat(Player.LocalEntityId, CharacterStatType.MaxTeleportationEnergy))
            };
        }
    }
}