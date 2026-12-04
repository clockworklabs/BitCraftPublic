using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class PlayerStatusHUD
    {
        public partial class StaminaBar : RishElement<NoProps, StaminaBarState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.StaminaState.OnUpdate += OnStaminaUpdate;
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate += OnCharacterStatsUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.StaminaState.OnUpdate -= OnStaminaUpdate;
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate -= OnCharacterStatsUpdate;
            }

            protected override Element Render() => SmallTooltip.Create(
                content: HStack.Create(
                    className: new ClassName
                    {
                        "health-and-stamina-width",
                        "align-items-center",
                        "pointer-detection"
                    },
                    gap: 1,
                    reversed: true,
                    children: new Children
                    {
                        Icon.Create(size: 2, symbol: BasicIcons.Stamina),
                        EffortProgressBar.Create(
                            className: "flex-grow-1",
                            context: UIContext.HUD,
                            value: State.value,
                            total: State.maxValue,
                            color: ProgressBar.Color.Yellow)
                    }),
                tooltipContent: StatTooltip.Create(CharacterStatType.MaxStamina));

            private void OnStaminaUpdate(EventContext ctx, StaminaState oldValue, StaminaState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                SetValue(Mathf.RoundToInt(newValue.Stamina));
            }

            private void OnCharacterStatsUpdate(EventContext ctx, CharacterStatsState oldValue, CharacterStatsState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                SetMaxValue(Mathf.RoundToInt(newValue.GetStat(CharacterStatType.MaxStamina)));
            }
        }

        [RishValueType]
        public struct StaminaBarState
        {
            public int value;
            public int maxValue;

            [Default]
            private static StaminaBarState Default => new()
            {
                value = Mathf.RoundToInt(StaminaState.Get(Player.LocalEntityId).Stamina),
                maxValue = Mathf.RoundToInt(CharacterStatsState.Stat(Player.LocalEntityId, CharacterStatType.MaxStamina))
            };
        }
    }
}