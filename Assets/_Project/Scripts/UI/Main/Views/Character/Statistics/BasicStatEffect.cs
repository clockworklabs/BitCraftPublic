using System.Linq;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CharacterModal
    {
        public partial class BasicStatEffect : RishElement<BasicStatEffectProps, BasicStatEffectState>, IMountingListener, IPropsListener
        {
            private CountdownId Countdown { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ActiveBuffState.OnUpdate += OnActiveBuffUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ActiveBuffState.OnUpdate -= OnActiveBuffUpdate;

                Countdown.Stop();
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(ActiveBuffState.Get(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => State.remainingTime > 0
                ? HStack.Create(
                    className: "align-items-center",
                    gap: 2,
                    children: new Children
                    {
                        Div.Create(className: "flex-grow-1", children:  BuffDebuffLabel.Create(id: Props.buffId)),
                        P.Create(
                            className: new ClassName
                            {
                                "text-nowrap",
                                "text-right",
                                "themed",
                                "text-azure"
                            },
                            text: TimeFormat.Short(State.remainingTime))
                    })
                : Element.Null;

            private void OnActiveBuffUpdate(EventContext ctx, ActiveBuffState oldValue, ActiveBuffState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            private void Setup(ActiveBuffState state)
            {
                float remainingTime;
                if (state != null)
                {
                    var activeBuff = state.ActiveBuffs.FirstOrDefault(ab => ab.BuffId == Props.buffId);
                    remainingTime = ActiveBuffState.BuffRemainingTime(activeBuff);
                }
                else
                {
                    remainingTime = 0;
                }

                SetupRemainingTime(remainingTime);
            }

            private void SetupRemainingTime(float value)
            {
                SetRemainingTime(value);

                Countdown.Stop();
                Countdown = DoMotion.Countdown(value, null).OnStep(SetRemainingTime);
            }
        }

        [RishValueType]
        public struct BasicStatEffectProps
        {
            public ulong entityId;
            public int buffId;
        }

        [RishValueType]
        public struct BasicStatEffectState
        {
            public float remainingTime;
        }
    }
}