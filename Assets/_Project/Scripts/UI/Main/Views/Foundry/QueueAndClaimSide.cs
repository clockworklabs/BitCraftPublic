using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class FoundryModal
    {
        public partial class QueueAndClaimSide : RishElement<QueueAndClaimSideProps, QueueAndClaimSideState>, IMountingListener, IPropsListener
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

            protected override Element Render() => VStack.Create(
                className: Props.wholeScreen ? "flex-grow-1" : "flex-basis-50",
                gap: 2,
                children: new Children
                {
                    HStack.Create(
                        className: "align-items-center",
                        children: new Children
                        {
                            H4.Create(className: "flex-grow-1", text: "Queue & Claim"),
                            SimpleInfo.Create(
                                side: Info.TooltipSide.Right,
                                title: "What are Hexite Capsules?",
                                text: "Crafted at this Foundry, Hexite Capsules can be then claimed and delivered to nodes throughout your empire to maintain influence over Watchtowers.")
                        }),
                    ComplexContainer.Create(
                        className: "flex-grow-1",
                        borderDetails: 2,
                        content: VStack.Create(
                            className: "p-5",
                            gap: 2,
                            children: new Children
                            {
                                Queue.Create(entityId: Props.entityId),
                                HStack.Create(
                                    gap: 3,
                                    children: new Children
                                    {
                                        FlexibleRTL.Create(className: "flex-grow-1"),
                                        Icon.Create(size: 3, symbol: BasicIcons.ArrowDown),
                                        FlexibleRTL.Create(className: "flex-grow-1")
                                    }),
                                Image.Create(
                                    className: new ClassName
                                    {
                                        "foundry-claimable-background",
                                        "flex-grow-1",
                                        "align-items-center",
                                        "justify-content-center",
                                        "themed",
                                        "tint-sand"
                                    },
                                    spriteAddress: "UI/foundry-claimable-background",
                                    scaleMode: ScaleMode.ScaleAndCrop,
                                    children: CargoInstance.Create(id: EmpireSuppliesId, quantity: State.readyToBeClaimed, action: CollectSupplies)),
                                LargeButton.Create(action: CollectSupplies, disabled: State.readyToBeClaimed <= 0 || !Props.canClaim, label: "Claim A Capsule")
                            }))
                });

            private void CollectSupplies()
            {
                if (State.readyToBeClaimed <= 0 || !Props.canClaim)
                {
                    return;
                }

                RequestManager.Shared.EmpireCollectCraft(Props.entityId);
            }

            private void OnEmpireFoundryUpdate(Global.EventContext dbEvent, Global.EmpireFoundryState oldValue, Global.EmpireFoundryState newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }

                SetupReadyToBeClaimed(newValue);
            }

            private void SetupReadyToBeClaimed(Global.EmpireFoundryState empireFoundry) => SetReadyToBeClaimed(empireFoundry?.HexiteCapsules ?? 0);
        }

        [RishValueType]
        public struct QueueAndClaimSideProps
        {
            public ulong entityId;
            public bool wholeScreen;
            public bool canClaim;
        }

        [RishValueType]
        public struct QueueAndClaimSideState
        {
            public int readyToBeClaimed;
        }
    }
}