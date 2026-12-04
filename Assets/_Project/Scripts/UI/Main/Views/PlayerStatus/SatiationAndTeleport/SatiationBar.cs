using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class PlayerStatusHUD
    {
        public partial class SatiationBar : RishElement<NoProps, SatiationBarState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.SatiationState.OnUpdate += OnSatiationUpdate;
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate += OnCharacterStatsUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.SatiationState.OnUpdate -= OnSatiationUpdate;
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
                        children: new Children
                        {
                            Icon.Create(size: 2, symbol: BasicIcons.SmallStomach),
                            SimpleProgressBar.Create(
                                className: "flex-grow-1",
                                value: value,
                                context: UIContext.HUD,
                                invertedFill: true,
                                size: SimpleProgressBar.Size.Size2,
                                color: value <= 0.2f ? SimpleProgressBar.Color.Red : SimpleProgressBar.Color.Default)
                        }),
                    tooltipContent: StatTooltip.Create(CharacterStatType.MaxSatiation));
            }

            private void OnSatiationUpdate(EventContext ctx, SatiationState oldValue, SatiationState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;
                SetValue(Mathf.CeilToInt(newValue.Satiation));
            }

            private void OnCharacterStatsUpdate(EventContext ctx, CharacterStatsState oldValue, CharacterStatsState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                SetMaxValue(Mathf.CeilToInt(newValue.GetStat(CharacterStatType.MaxSatiation)));
            }
        }

        [RishValueType]
        public struct SatiationBarState
        {
            public int value;
            public int maxValue;

            [Default]
            private static SatiationBarState Default => new()
            {
                value = Mathf.CeilToInt(SatiationState.Get(Player.LocalEntityId)?.Satiation ?? 0),
                maxValue = Mathf.CeilToInt(CharacterStatsState.Stat(Player.LocalEntityId, CharacterStatType.MaxSatiation))
            };
        }
    }
}