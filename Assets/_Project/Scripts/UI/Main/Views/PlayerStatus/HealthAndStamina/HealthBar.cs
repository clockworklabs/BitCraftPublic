using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class PlayerStatusHUD
    {
        public partial class HealthBar : RishElement<NoProps, HealthBarState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.HealthState.OnUpdate += OnHealthUpdate;
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate += OnCharacterStatsUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.HealthState.OnUpdate -= OnHealthUpdate;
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
                    children: new Children
                    {
                        Icon.Create(size: 2, symbol: BasicIcons.Health),
                        HealthProgressBar.Create(
                            className: "flex-grow-1",
                            context: UIContext.HUD,
                            invertedFill: true,
                            value: State.value,
                            total: State.maxValue)
                    }),
                tooltipContent: StatTooltip.Create(CharacterStatType.MaxHealth));

            private void OnHealthUpdate(EventContext ctx, HealthState oldValue, HealthState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                SetValue(Mathf.CeilToInt(newValue.Health));
            }

            private void OnCharacterStatsUpdate(EventContext ctx, CharacterStatsState oldValue, CharacterStatsState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                SetMaxValue(Mathf.CeilToInt(newValue.GetStat(CharacterStatType.MaxHealth)));
            }
        }

        [RishValueType]
        public struct HealthBarState
        {
            public int value;
            public int maxValue;

            [Default]
            private static HealthBarState Default => new()
            {
                value = Mathf.CeilToInt(HealthState.Get(Player.LocalEntityId).Health),
                maxValue = Mathf.CeilToInt(CharacterStatsState.Stat(Player.LocalEntityId, CharacterStatType.MaxHealth))
            };
        }
    }
}