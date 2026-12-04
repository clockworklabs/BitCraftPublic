using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class Research
    {
        public partial class NodeInspection : RishElement<NodeInspectionProps, NodeInspectionState>, IMountingListener, IPropsListener<NodeInspectionProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate += ClaimTechState_OnUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate -= ClaimTechState_OnUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryState_OnUpdate;
            }

            void IPropsListener<NodeInspectionProps>.PropsDidChange(NodeInspectionProps? prev)
            {
                if (prev.HasValue && prev.Value.nodeId == Props.nodeId && prev.Value.claimEntityId == Props.claimEntityId) return;

                if (Props.nodeId > 0)
                {
                    Setup(ClaimTechDesc.Get(Props.nodeId));
                    Setup(ClaimTechState.Get(Props.claimEntityId));
                    Setup(InventoryState.GetAllByOwner(Player.LocalEntityId));
                }
            }
            void IPropsListener<NodeInspectionProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var isInaccessible = State.isTierUpgrade ? State.tier > ClaimTechDesc.GetMinTier() && State.tier - 1 > Props.claimTier : State.tier > Props.claimTier;
                var researchState = State.researched
                    ? NodeResearchState.Researched
                    : isInaccessible
                        ? NodeResearchState.Inaccessible
                        : State.dependencies.Count <= 0 || State.dependenciesResearched
                            ? NodeResearchState.Unlocked
                            : NodeResearchState.Locked;

                return MotionDiv.Create(
                    className: "my-5",
                    animate: new Target
                    {
                        minWidth = Props.nodeId > 0 ? InspectionWidth : 0,
                        maxWidth = Props.nodeId > 0 ? InspectionWidth : 0,
                        width = Props.nodeId > 0 ? InspectionWidth : 0,
                        opacity = Props.nodeId > 0 ? 1f : 0f,
                        transition = new Transition(Spring.Fast) { opacity = FastTweenTransition }
                    },
                    children: Square.Create(
                        className: new ClassName
                        {
                            "research-inspection",
                            "position-absolute",
                            "top-0",
                            "bottom-0",
                            "left-0",
                            "themed",
                            "tint-paper"
                        },
                        radius: 3,
                        children: ComplexContainer.Create(
                            className: "absolute-fill",
                            borderDetails: 3,
                            content: VStack.Create(
                                className: new ClassName { "flex-grow-1", "p-5", "text-center" },
                                gap: 5,
                                children: new Children
                                {
                                    VStack.Create(
                                        gap: 4,
                                        children: new Children
                                        {
                                            H5.Create(text: TierFormat.LongName(State.tier)),
                                            H3.Create(text: State.name)
                                        }),
                                    RTL.Create(size: RTL.Size.S400),
                                    P.Create(className: "flex-grow-1", text: State.description, forceIfEmpty: true),
                                    State.hasStats
                                        ? VStack.Create(
                                            gap: 4,
                                            children: new Children
                                            {
                                                H5.Create(text: "Stats"),
                                                VStack.Create(
                                                    gap: 2,
                                                    children: new Children
                                                    {
                                                        State.members > 0
                                                            ? Stat.Create(name: "Max Members",
                                                                current: State.researched ? State.members : State.prevMembers,
                                                                value: State.researched ? State.members : System.Math.Max(State.prevMembers, State.members))
                                                            : Element.Null,
                                                        State.supplies > 0
                                                            ? Stat.Create(name: "Max Supplies",
                                                                current: State.researched ? State.supplies : State.prevSupplies,
                                                                value: State.researched ? State.supplies : System.Math.Max(State.prevSupplies, State.supplies))
                                                            : Element.Null,
                                                        State.area > 0
                                                            ? Stat.Create(name: "Max Tiles",
                                                                current: State.researched ? State.area : State.prevArea,
                                                                value: State.researched ? State.area : System.Math.Max(State.prevArea, State.area))
                                                            : Element.Null,
                                                        State.destroyMultiplier > 1f
                                                            ? Stat.Create(name: "Destroy Multiplier",
                                                                current: State.researched ? State.destroyMultiplier : State.prevDestroyMultiplier,
                                                                value: State.researched ? State.destroyMultiplier : System.Math.Max(State.prevDestroyMultiplier, State.destroyMultiplier),
                                                                multiplier: true)
                                                            : Element.Null,
                                                    })
                                            })
                                        : Element.Null,
                                    RTL.Create(size: RTL.Size.S400),
                                    VStack.Create(
                                        gap: 4,
                                        children: new Children
                                        {
                                            H5.Create(text: "Requirements"),
                                            VStack.Create(
                                                className: new ClassName { "align-items-center", "text-gold" },
                                                gap: 3,
                                                children: new Children
                                                {
                                                    State.inputs.Count > 0
                                                        ? Grid.Create(gap: 1, alignment: Grid.Alignment.Center,
                                                            children: State.inputsChildren)
                                                        : Element.Null,
                                                    State.inputs.Count > 0 && State.suppliesCost > 0
                                                        ? HStack.Create(
                                                            className: "align-self-stretch",
                                                            gap: 2,
                                                            children: new Children
                                                            {
                                                                FlexibleRTL.Create(className: "flex-grow-1"),
                                                                H5.Create(text: "&"),
                                                                FlexibleRTL.Create(className: "flex-grow-1"),
                                                            })
                                                        : Element.Null,
                                                    State.suppliesCost > 0
                                                        ? HStack.Create(
                                                            gap: 2,
                                                            children: new Children
                                                            {
                                                                Icon.Create(size: 3, symbol: BasicIcons.Supplies),
                                                                H4.Create(text: $"{State.suppliesCost}"),
                                                            })
                                                        : Element.Null,
                                                })
                                        }),
                                    Props.hasPermissions
                                        ? LargeButton.Create(
                                            action: Sappy.Research,
                                            label: "Start Research",
                                            disabled: State.cannotBeResearched || State.blocked ||
                                                      researchState is not NodeResearchState.Unlocked ||
                                                      Props.availableSupplies < State.suppliesCost ||
                                                      !State.playerHasRequiredInputs)
                                        : Element.Null
                                }))));
            }

            [SapTarget]
            private void Research() => RequestManager.Shared.ClaimTechLearn(Props.nodeId, Props.claimEntityId);

            private void ClaimTechState_OnUpdate(EventContext context, ClaimTechState oldRow, ClaimTechState newRow)
            {
                if (newRow.EntityId != Props.claimEntityId) return;

                Setup(newRow);
            }

            private void InventoryState_OnUpdate(EventContext context, InventoryState oldRow, InventoryState newRow)
            {
                if (newRow.OwnerEntityId != Player.LocalEntityId) return;

                Setup(InventoryState.GetAllByOwner(Player.LocalEntityId));
            }

            private void Setup(ClaimTechDesc desc)
            {
                SetTier(desc.Tier);
                SetName(desc.Name);
                SetDescription(desc.Description);
                SetIsTierUpgrade(desc.IsTierUpgrade());
                SetMembers(desc.Members);
                SetSupplies(desc.Supplies);
                SetArea(desc.Area);
                SetDestroyMultiplier(desc.DestroyMultiplier);
                SetCannotBeResearched(desc.CannotBeResearched);
                SetSuppliesCost(desc.SuppliesCost);
                using (ManagedContext.New())
                {
                    var inputs = new RishList<UIItemStack>();
                    var inputsChildren = new Children();
                    foreach (var input in desc.Input)
                    {
                        if (input.ItemId <= 0) continue;
                        inputs.Add(input);
                        inputsChildren.Add(input.ItemType == ItemType.Item
                            ? ItemInstance.Create(key: (ulong)inputsChildren.Count, id: input.ItemId, quantity: input.Quantity)
                            : CargoInstance.Create(key: (ulong)inputsChildren.Count, id: input.ItemId, quantity: input.Quantity));
                    }
                    SetInputs(inputs);
                    SetInputsChildren(inputsChildren);
                }
                using (ManagedContext.New())
                {
                    SetDependencies(desc.Requirements);
                    SetBlockingClaimTechs(desc.BlockingClaimTechs ?? new List<int>());
                }
            }

            private void Setup(ClaimTechState state)
            {
                SetPrevMembers(state.MaxMembers);
                SetPrevSupplies(state.MaxSupplies);
                SetPrevArea(state.MaxTiles);
                SetPrevDestroyMultiplier(state.DestroyMultiplier);
                SetDependenciesResearched(State.dependencies.Count <= 0 || State.dependencies.All(state.HasResearched));
                SetBlocked(State.blockingClaimTechs.Any(state.HasResearched));
                SetResearched(state.HasResearched(Props.nodeId));
            }
            private void Setup(List<InventoryState> inventories)
            {
                if (State.inputs.Count <= 0)
                {
                    SetPlayerHasRequiredInputs(true);
                    return;
                }

                SetPlayerHasRequiredInputs(
                    State.inputs.All(input => inventories.Sum(inv => inv.QuantityOf(input.type, input.id)) >= input.quantity)
                );
            }
        }

        [RishValueType]
        public struct NodeInspectionProps
        {
            public ulong claimEntityId;
            public Tier claimTier;
            public int nodeId;
            public int availableSupplies;
            public bool hasPermissions;
        }

        [RishValueType]
        public struct NodeInspectionState
        {
            public Tier tier;
            public RishString name;
            public RishString description;
            public bool isTierUpgrade;
            public int members;
            public int prevMembers;
            public int supplies;
            public int prevSupplies;
            public int area;
            public int prevArea;
            public float destroyMultiplier;
            public float prevDestroyMultiplier;
            public int suppliesCost;
            public bool cannotBeResearched;
            public RishList<UIItemStack> inputs;
            public Children inputsChildren;
            public RishList<int> dependencies;
            public RishList<int> blockingClaimTechs;

            public bool dependenciesResearched;
            public bool blocked;
            public bool researched;

            public bool playerHasRequiredInputs;

            public bool hasStats => members > 0 || supplies > 0 || area > 0 || destroyMultiplier > 1f;
        }
    }
}
