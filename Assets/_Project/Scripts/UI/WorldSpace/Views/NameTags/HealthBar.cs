using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class NameTags
    {
        public partial class HealthBar : RishElement<HealthBarProps, HealthBarState>, IMountingListener, IPropsListener<HealthBarProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.HealthState.OnUpdate += Sappy.HealthState_OnUpdate;
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate += Sappy.CharacterStatsState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.HealthState.OnUpdate -= Sappy.HealthState_OnUpdate;
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate -= Sappy.CharacterStatsState_OnUpdate;
            }

            void IPropsListener<HealthBarProps>.PropsDidChange(HealthBarProps? prev)
            {
                if (!prev.HasValue || prev.Value.entityId != Props.entityId)
                {
                    Setup(HealthState.Get(Props.entityId));
                    Setup(EnemyState.Get(Props.entityId));
                }
                if (!prev.HasValue)
                {
                    Setup(SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(Props.entityId));
                }
            }
            void IPropsListener<HealthBarProps>.PropsWillChange() { }

            protected override Element Render() => State.visible
                ? EffortProgressBar.Create(
                    className: new ClassName
                    {
                        "name-tag-health-bar",
                        "mt-2"
                    },
                    context: UIContext.HUD,
                    value: State.health,
                    total: State.maxHealth,
                    barStyle: ProgressBar.BarStyle.Small,
                    color: Props.color ?? ProgressBar.Color.Green,
                    borderColor: Props.borderColor,
                    steps: Props.steps ?? 4)
                : Element.Null;

            [SapTarget(typeof(RemoteTableHandle<EventContext, HealthState>.UpdateEventHandler))]
            private void HealthState_OnUpdate(EventContext dbEvent, HealthState oldValue, HealthState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, CharacterStatsState>.UpdateEventHandler))]
            private void CharacterStatsState_OnUpdate(EventContext dbEvent, CharacterStatsState oldValue, CharacterStatsState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            private void Setup(HealthState state) => SetHealth(Mathf.CeilToInt(state?.Health ?? 0));
            private void Setup(CharacterStatsState state) => SetMaxHealth(Mathf.CeilToInt(state?.GetStat(CharacterStatType.MaxHealth) ?? 0));
            private void Setup(EnemyState state) => SetMaxHealth(EnemyDesc.TryGet(state?.EnemyType ?? EnemyType.None, out var desc) ? desc.MaxHealth : 0);
        }

        [RishValueType]
        public struct HealthBarProps
        {
            public ulong entityId;
            public ProgressBar.Color? color;
            public ProgressBar.BorderColor borderColor;
            public int? steps;
        }

        [RishValueType]
        public struct HealthBarState
        {
            public int health;
            public int maxHealth;

            public bool visible => health < maxHealth && health > 0;
        }
    }
}