using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CharacterModal
    {
        public partial class CombinedStat : RishElement<CombinedStatProps, CombinedStatState>, IMountingListener, IPropsListener
        {
            public enum Operation { Addition, Subtraction, Multiplication, Division }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate += OnStatsUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate -= OnStatsUpdate;
            }

            void IPropsListener.PropsDidChange() => SetupValue();
            public void PropsWillChange() { }

            protected override Element Render() => AbstractStat.Create(
                    icon: Props.icon,
                    title: Props.title,
                    value: State.value,
                    format: Props.format);

            private void OnStatsUpdate(EventContext dbEvent, CharacterStatsState oldValue, CharacterStatsState newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }

                SetupValue();
            }

            private void SetupValue()
            {
                float? value = null;
                foreach (var stat in Props.stats)
                {
                    var v = CharacterStatsState.Stat(Props.entityId, stat);
                    if (value.HasValue)
                    {
                        value = Props.operation switch
                        {
                            Operation.Addition => value.Value + v,
                            Operation.Subtraction => value.Value - v,
                            Operation.Multiplication => value.Value * v,
                            Operation.Division => value.Value / v
                        };
                    }
                    else
                    {
                        value = v;
                    }
                }

                SetValue(value ?? 0);
            }
        }

        [RishValueType]
        public struct CombinedStatProps
        {
            public ulong entityId;
            public RishString title;
            public RishString icon;
            public StatFormat format;
            public RishList<CharacterStatType> stats;
            public CombinedStat.Operation operation;
        }

        [RishValueType]
        public struct CombinedStatState
        {
            public float value;
        }
    }
}