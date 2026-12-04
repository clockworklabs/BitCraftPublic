using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ClaimModalView
    {
        public partial class ClaimStatus : RishElement<ClaimStatusProps, ClaimStatusState>, IMountingListener, IPropsListener<ClaimStatusProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate += ClaimTechState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate -= ClaimTechState_OnUpdate;
            }

            void IPropsListener<ClaimStatusProps>.PropsDidChange(ClaimStatusProps? prev)
            {
                if (prev.HasValue && Props.entityId == prev.Value.entityId) return;

                Setup(ClaimTechState.Get(Props.entityId));
            }
            void IPropsListener<ClaimStatusProps>.PropsWillChange() { }

            protected override Element Render() => HStack.Create(
                className: "align-items-center",
                children: new Children
                {
                    ClaimStatusResearch.Create(entityId: Props.entityId, tier: Props.tier, canInteract: Props.canInteract),
                    VStack.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "align-items-center"
                        },
                        gap: 2,
                        children: new Children
                        {
                            Square.Create(
                                className: new ClassName
                                {
                                    "p-1",
                                    "themed",
                                    "tint-azure",
                                    "text-paper"
                                },
                                children: Icon.Create(size: 5, symbol: Props.tier.GetIcon())),
                            H5.Create(text: State.isTown ? "Town" : "Outpost")
                        }),
                    ClaimStatusEmpire.Create(
                        entityId: Props.entityId,
                        empireResearched: Props.empireResearched,
                        localPlayerPermissions: Props.localPlayerPermissions,
                        onOverlay: SappyProps.OnOverlay,
                        onEmpireInspection: SappyProps.OnEmpireInspection,
                        canInteract: Props.canInteract)
                });

            private void ClaimTechState_OnUpdate(EventContext context, ClaimTechState oldRow, ClaimTechState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            private void Setup(ClaimTechState state) => SetIsTown(state?.HasResearched(ClaimTechDesc.GetTownshipUpgrade(state.Tier)) ?? false);
        }

        [RishValueType]
        public struct ClaimStatusProps
        {
            public ulong entityId;
            public Tier tier;
            public bool empireResearched;
            public ClaimMemberPermissionsCode localPlayerPermissions;
            public bool canInteract;

            public Action<Element> onOverlay;
            public EmpireInspectionEvent onEmpireInspection;
        }

        [RishValueType]
        public struct ClaimStatusState
        {
            public bool isTown;
        }
    }
}