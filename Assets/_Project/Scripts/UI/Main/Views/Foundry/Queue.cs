using BitCraft.Spacetime;
using Motion;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class FoundryModal
    {
        public partial class Queue : RishElement<QueueProps, QueueState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireFoundryState.OnUpdate += OnEmpireFoundryUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireFoundryState.OnUpdate -= OnEmpireFoundryUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupReadyToBeClaimed(Global.EmpireFoundryState.Get(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                return SimpleContainer.Create(content: HStack.Create(
                    className: new ClassName {
                        "p-3",
                        "align-items-center"
                    },
                    gap: 2,
                    children: new Children
                    {
                        CargoConcept.Create(id: EmpireSuppliesId),
                        VStack.Create(
                            className: "flex-grow-1",
                            gap: 1,
                            children: new Children
                            {
                                H6.Create(text: "Hexite Capsules"),
                                P.Create(
                                    text: State.count > 0
                                        ? $"{{0}} queue time|~{TimeFormat.Medium(State.count * ParametersDesc.Values.HexiteCapsuleCraftTimeSeconds)}"
                                        : "No queue"),
                                State.count > 0
                                    ? TimerBar.Create(key: (ulong) State.count, startTimeMs: State.startTimeMs, duration: ParametersDesc.Values.HexiteCapsuleCraftTimeSeconds)
                                    : Element.Null
                            }),
                        VStack.Create(
                            className: "pl-4",
                            children: new Children
                            {
                                MotionDiv.Create(
                                    initial: new Initial
                                    {
                                        rotate = 0
                                    },
                                    animate: new Target
                                    {
                                        rotate = State.cogRotationTarget,
                                        transition = new Transition
                                        {
                                            rotate = new TransitionDetails(new Tween { duration = 5f, ease = Ease.Linear })
                                            {
                                                repeat = State.count > 0
                                            }
                                        }
                                    },
                                    children: Icon.Create(size: 4, symbol: BasicIcons.Cog)),
                                FlexibleRTL.Create(),
                                Div.Create(
                                    className: new ClassName
                                    {
                                        "foundry-queue-count",
                                        "justify-content-center",
                                        "align-items-center"
                                    },
                                    children: H5.Create(text: $"{State.count}"))
                            })
                    }));
            }

            private void OnEmpireFoundryUpdate(Global.EventContext dbEvent, Global.EmpireFoundryState oldValue, Global.EmpireFoundryState newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }

                SetupReadyToBeClaimed(newValue);
            }

            private void SetupReadyToBeClaimed(Global.EmpireFoundryState empireFoundry)
            {
                if (empireFoundry == null)
                {
                    ResetState();
                    return;
                }

                SetStartTimeMs((long)(empireFoundry.Started.MicrosecondsSinceUnixEpoch / 1000));

                var queued = empireFoundry.Queued;
                if (queued > 0 && State.count <= 0)
                {
                    SetCogRotationTarget(State.cogRotationTarget + 360);
                }

                SetCount(queued);
            }
        }

        [RishValueType]
        public struct QueueProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct QueueState
        {
            public long startTimeMs;
            public int count;

            public int cogRotationTarget;
        }
    }
}