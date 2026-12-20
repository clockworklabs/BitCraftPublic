using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using RishUI.Events;
using RishUI.MemoryManagement;
using Roots;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class Research
    {
        private static SapStem<int> OnNodeHoverStem { get; } = new();
        private static SapTargets<int> OnNodeHover => OnNodeHoverStem.Targets;

        public enum NodeRelevancy { Relevant, SomewhatRelevant, Irrelevant }

        private static SapStem OnNodesDirtyStem { get; } = new();
        private static SapTargets OnNodesDirty => OnNodesDirtyStem.Targets;

        private static Dictionary<int, Node> AllActiveNodes { get; } = new();

        private static void RegisterNode(int id, Node node)
        {
            if (id <= 0 || node == null) return;
            AllActiveNodes.Add(id, node);
            OnNodesDirtyStem.Send();
        }

        private static void UnregisterNode(int id)
        {
            AllActiveNodes.Remove(id);
            OnNodesDirtyStem.Send();
        }

        private static Vector2? GetNodePosition(int nodeId)
        {
            if (AllActiveNodes.TryGetValue(nodeId, out var node))
            {
                return node.WorldBoundingBox.center;
            }

            return null;
        }
        private static bool TryGetNodePosition(int nodeId, out Vector2 position)
        {
            var pos = GetNodePosition(nodeId);
            position = pos ?? Vector2.negativeInfinity;
            return pos.HasValue;
        }

        public partial class Node : RishElement<NodeProps, NodeState>, IMountingListener, IPropsListener<NodeProps>
        {
            public enum Style { Small, Large, Claim }

            private CountdownId RelevancyCountdown { get; set; }

            public Node()
            {
                RegisterCallback<HoverStartEvent>(OnHoverStart);
                RegisterCallback<HoverEndEvent>(OnHoverEnd);
                RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            }

            void IMountingListener.ElementDidMount()
            {
                var visualElement = GetFirstAncestorOfType<VisualElement>();
                while (visualElement != null)
                {
                    visualElement.RegisterCallback(SappyGroup.OnGeometryChanged.Callback);
                    visualElement = visualElement.parent;
                }
                OnNodeHover.Add(Sappy.OnNodeHovered);
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate += ClaimTechState_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                var visualElement = GetFirstAncestorOfType<VisualElement>();
                while (visualElement != null)
                {
                    visualElement.UnregisterCallback(SappyGroup.OnGeometryChanged.Callback);
                    visualElement = visualElement.parent;
                }
                UnregisterNode(Props.nodeId);

                OnNodeHover.Add(Sappy.OnNodeHovered);
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate -= ClaimTechState_OnUpdate;

                RelevancyCountdown.Stop();
            }

            void IPropsListener<NodeProps>.PropsDidChange(NodeProps? prev)
            {
                if (prev.HasValue)
                {
                    var prevValue = prev.Value;
                    if (prevValue.nodeId == Props.nodeId) return;
                    if (prevValue.nodeId > 0)
                    {
                        UnregisterNode(prev.Value.nodeId);
                    }
                }

                if (Props.nodeId <= 0)
                {
                    ResetState();
                }
                else
                {
                    RegisterNode(Props.nodeId, this);
                    Setup(ClaimTechDesc.Get(Props.nodeId));
                    Setup(ClaimTechState.Get(Props.claimEntityId));
                }
            }
            void IPropsListener<NodeProps>.PropsWillChange() { }

            protected override Element Render()
            {
                if (Props.nodeId <= 0)
                {
                    return Div.Create(className: Props.style == Style.Small ? "research-small-node" : "research-large-node");
                }

                var opacity = State.relevancy switch
                {
                    NodeRelevancy.Relevant => 1,
                    NodeRelevancy.SomewhatRelevant => 0.65f,
                    NodeRelevancy.Irrelevant => 0.1f
                };

                Element normal, hovered, pressed;
                switch (Props.style)
                {
                    case Style.Small:
                        pressed = SmallNodeContent.Create(
                            icon: State.icon,
                            professionColor: State.professionColor,
                            opacity: opacity,
                            researchState: State.researchState,
                            inputState: InputState.Selected);
                        normal = Props.selected
                            ? pressed
                            : SmallNodeContent.Create(
                                icon: State.icon,
                                professionColor: State.professionColor,
                                opacity: opacity,
                                researchState: State.researchState,
                                inputState: InputState.Normal);
                        hovered = Props.selected
                            ? pressed
                            : SmallNodeContent.Create(
                                icon: State.icon,
                                professionColor: State.professionColor,
                                opacity: opacity,
                                researchState: State.researchState,
                                inputState: InputState.Hovered);
                        break;
                    case Style.Large:
                        pressed = LargeNodeContent.Create(
                            icon: State.icon,
                            opacity: opacity,
                            researchState: State.researchState,
                            inputState: InputState.Selected);
                        normal = Props.selected
                            ? pressed
                            : LargeNodeContent.Create(
                                icon: State.icon,
                                opacity: opacity,
                                researchState: State.researchState,
                                inputState: InputState.Normal);
                        hovered = Props.selected
                            ? pressed
                            : LargeNodeContent.Create(
                                icon: State.icon,
                                opacity: opacity,
                                researchState: State.researchState,
                                inputState: InputState.Hovered);
                        break;
                    case Style.Claim:
                        pressed = ClaimNodeContent.Create(
                            tier: State.tier,
                            opacity: opacity,
                            researchState: State.researchState,
                            inputState: InputState.Selected);
                        normal = Props.selected
                            ? pressed
                            : ClaimNodeContent.Create(
                                tier: State.tier,
                                opacity: opacity,
                                researchState: State.researchState,
                                inputState: InputState.Normal);
                        hovered = Props.selected
                            ? pressed
                            : ClaimNodeContent.Create(
                                tier: State.tier,
                                opacity: opacity,
                                researchState: State.researchState,
                                inputState: InputState.Hovered);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }

                return StopPointerDownPropagation.Create(
                    buttons: 0,
                    content: AbstractButton.Create(
                        action: Sappy.Action,
                        isDisabled: State.isTierNode,
                        normal: normal,
                        hovered: hovered,
                        pressed: pressed,
                        disabled: normal));
            }

            [SapTarget]
            private void Action() => OnInspection(Props.nodeId);

            private void OnHoverStart(HoverStartEvent evt)
            {
                RelevancyCountdown.Stop();
                RelevancyCountdown = DoMotion.Countdown(0.4f, Sappy.ReportHoverStart);
            }

            [SapTarget]
            private void ReportHoverStart() => OnNodeHoverStem.Send(Props.nodeId);

            private void OnHoverEnd(HoverEndEvent evt)
            {
                OnNodeHoverStem.Send(0);

                RelevancyCountdown.Stop();
            }

            [SapTarget(typeof(EventCallback<GeometryChangedEvent>))]
            private static void OnGeometryChanged(GeometryChangedEvent evt) => OnNodesDirtyStem.Send();

            [SapTarget]
            private void OnNodeHovered(int nodeId)
            {
                NodeRelevancy relevancy;
                if (nodeId <= 0 || nodeId == Props.nodeId || (ClaimTechDesc.TryGet(nodeId, out var otherNode) && otherNode.Requires(Props.nodeId)))
                {
                    relevancy = NodeRelevancy.Relevant;
                }
                else if (ClaimTechDesc.TryGet(Props.nodeId, out var node) && node.Requires(nodeId))
                {
                    relevancy = NodeRelevancy.SomewhatRelevant;
                }
                else
                {
                    relevancy = NodeRelevancy.Irrelevant;
                }

                SetRelevancy(relevancy);
            }

            private void ClaimTechState_OnUpdate(EventContext context, ClaimTechState oldRow, ClaimTechState newRow)
            {
                if (newRow.EntityId != Props.claimEntityId) return;

                Setup(newRow);
            }

            private void Setup(ClaimTechState state)
            {
                if (state == null)
                {
                    SetClaimTier(0);
                    SetDependenciesResearched(false);
                    SetBlocked(false);
                    SetResearched(false);
                    return;
                }

                SetClaimTier(state.Tier);
                SetDependenciesResearched(State.dependencies.All(state.HasResearched));
                SetBlocked(State.blockingClaimTechs.Any(state.HasResearched));
                SetResearched(state.HasResearched(Props.nodeId));
            }
            private void Setup(ClaimTechDesc desc)
            {
                RishString icon;
                RishString professionColor;
                switch (desc.TechType)
                {
                    case ClaimTechType.TierUpgrade:
                        icon = ((Tier)desc.Tier).GetIcon();
                        professionColor = null;
                        break;
                    case ClaimTechType.MemberCount:
                        icon = SimplifiedIcons.ClaimResearchMembers;
                        professionColor = null;
                        break;
                    case ClaimTechType.MaxSupplies:
                        icon = SimplifiedIcons.ClaimResearchSupplies;
                        professionColor = null;
                        break;
                    case ClaimTechType.ClaimArea:
                        icon = SimplifiedIcons.ClaimResearchArea;
                        professionColor = null;
                        break;
                    case ClaimTechType.Empire:
                        icon = SimplifiedIcons.Empire;
                        professionColor = null;
                        break;
                    case ClaimTechType.TownBank:
                    case ClaimTechType.RegionalBank:
                        icon = SimplifiedIcons.Vault;
                        professionColor = null;
                        break;
                    case ClaimTechType.LargeHouse:
                        icon = SimplifiedIcons.Buildings;
                        professionColor = null;
                        break;
                    case ClaimTechType.TownMarket:
                        icon = SimplifiedIcons.Shakehands;
                        professionColor = null;
                        break;
                    case ClaimTechType.Settlement:
                        icon = SimplifiedIcons.Flag;
                        professionColor = null;
                        break;
                    case ClaimTechType.Homestead:
                        icon = SimplifiedIcons.Buildings;
                        professionColor = null;
                        break;
                    case ClaimTechType.StarterTech:
                        icon = SimplifiedIcons.Flag;
                        professionColor = null;
                        break;
                    case ClaimTechType.OneWayWaystones:
                    case ClaimTechType.DestinationWaystones:
                        icon = BasicIcons.Teleport;
                        professionColor = null;
                        break;
                    case ClaimTechType.IrrigationTech:
                        icon = SkillDesc.Get((int)SkillType.Farming)?.IconAssetName;
                        professionColor = null;
                        break;
                    default:
                        if (desc.IsProfessionUpgrade(out var professionId))
                        {
                            var skillDesc = SkillDesc.Get(professionId);
                            icon = skillDesc?.IconAssetName;
                            professionColor = skillDesc?.ColorName;
                        }
                        else
                        {
                            icon = SimplifiedIcons.Placeholder;
                            professionColor = null;
                        }

                        break;
                }

                SetIcon(icon);
                SetProfessionColor(professionColor);
                SetTier(desc.Tier);
                SetIsTierNode(desc.IsTierUpgrade());
                SetCannotBeResearched(desc.CannotBeResearched);
                using (ManagedContext.New())
                {
                    SetDependencies(desc.Requirements);
                    SetBlockingClaimTechs(desc.BlockingClaimTechs ?? new List<int>());
                }
            }
        }

        [RishValueType]
        public struct NodeProps
        {
            public ulong claimEntityId;
            public int nodeId;
            public Node.Style style;
            public bool selected;

            public Action<int> onInspection;
        }

        [RishValueType]
        public struct NodeState
        {
            public bool isTierNode;
            public bool cannotBeResearched;
            public Tier tier;
            public RishString icon;
            public RishString professionColor;
            public RishList<int> dependencies;
            public RishList<int> blockingClaimTechs;

            public Tier claimTier;
            public bool dependenciesResearched;
            public bool blocked;
            public bool researched;

            public NodeRelevancy relevancy;

            public NodeResearchState researchState => researched
                ? NodeResearchState.Researched
                : cannotBeResearched || blocked
                    ? NodeResearchState.Locked
                    : !isTierNode && claimTier < tier
                        ? NodeResearchState.Inaccessible
                        : dependencies.Count <= 0 || dependenciesResearched
                            ? NodeResearchState.Unlocked
                            : NodeResearchState.Locked;
        }
    }
}