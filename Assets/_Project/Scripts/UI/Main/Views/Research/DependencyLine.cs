using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class Research
    {
        public enum DependencyType { Vertical, Horizontal, Diagonal, Related }

        public partial class DependencyLine : RishElement<DependencyLineProps, DependencyLineState>, IMountingListener, IPropsListener
        {
            private DependencyLines Context { get; set; }

            void IMountingListener.ElementDidMount()
            {
                Context = GetFirstAncestorOfType<DependencyLines>();
                Context?.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
                OnNodesDirty.Add(Sappy.SetupPositions);
                OnNodeHover.Add(Sappy.OnNodeHovered);
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate += ClaimTechState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                Context?.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
                OnNodesDirty.Remove(Sappy.SetupPositions);
                OnNodeHover.Add(Sappy.OnNodeHovered);
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate -= ClaimTechState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                InitialSetup();
                Setup(ClaimTechState.Get(Props.claimEntityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (Context == null || Props.nodes.Count <= 0) return Element.Null;

                const int width = 4;
                const float hWidth = width * 0.5f;

                var startPosition = Context.WorldToLocal(State.startPosition);
                var endPosition = Context.WorldToLocal(State.endPosition);
                var length = Vector2.Distance(startPosition, endPosition);

                // var angle = Vector2.SignedAngle(startPosition, endPosition);
                var angle = Props.type switch
                {
                    DependencyType.Vertical => 0,
                    DependencyType.Horizontal => -90,
                    DependencyType.Diagonal => Vector2.SignedAngle(Vector2.up, endPosition - startPosition),
                    DependencyType.Related => 90
                };

                return Div.Create(
                    className: "position-absolute",
                    style: new Style
                    {
                        top = startPosition.y,
                        left = startPosition.x,
                        width = width,
                        height = length,
                        translate = new Translate(-hWidth, 0),
                        transformOrigin = new TransformOrigin(Length.Percent(50), 0),
                        rotate = angle
                    },
                    children: MotionDiv.Create(
                        className: "absolute-fill",
                        initial: new Initial { opacity = false },
                        animate: new Target
                        {
                            opacity = State.relevancy == NodeRelevancy.Irrelevant ? 0 : 1,
                            transition = new Transition(FastTweenTransition)
                        },
                        children: Props.type switch
                        {
                            DependencyType.Vertical or DependencyType.Horizontal or DependencyType.Diagonal => HardDependencyLine.Create(accessibleT: State.accessibleT, unlockedT: State.unlockedT, researchedT: State.researchedT),
                            DependencyType.Related => SoftDependencyLine.Create(accessible: State.accessibleT > 0, unlocked: State.unlockedT > 0, researched: State.researchedT > 0)
                        }));
            }

            private void OnGeometryChanged(GeometryChangedEvent evt) => Dirty();

            private void ClaimTechState_OnUpdate(EventContext context, ClaimTechState oldRow, ClaimTechState newRow)
            {
                if (newRow.EntityId != Props.claimEntityId) return;

                Setup(newRow);
            }

            private void Setup(ClaimTechState state)
            {
                var total = Props.nodes.Count;
                if (state == null || total <= 0) return;

                var claimTier = state.Tier;

                float accessibleT, unlockedT, researchedT;
                switch (Props.type)
                {
                    case DependencyType.Vertical or DependencyType.Diagonal:
                        accessibleT = claimTier < State.minTier
                            ? 0
                            : claimTier >= State.maxTier
                                ? 1
                                : (claimTier - State.minTier + 0.5f) / (State.maxTier - State.minTier);

                        var researchedCount = 0;
                        var unlockedCount = 0;
                        foreach (var id in Props.nodes)
                        {
                            if (state.HasResearched(id))
                            {
                                researchedCount++;
                            }

                            if (state.CanResearch(id))
                            {
                                unlockedCount++;
                            }
                        }

                        unlockedCount += researchedCount;

                        unlockedT = Mathf.Max(unlockedCount - 1, 0) / (float)(total - 1);
                        researchedT = Mathf.Max(researchedCount - 1, 0) / (float)(total - 1);
                        break;
                    case DependencyType.Horizontal or DependencyType.Related:
                        var isAccessible = claimTier >= State.maxTier;
                        accessibleT = isAccessible ? 1 : 0;
                        var isUnlocked = isAccessible && (Props.type == DependencyType.Related ? state.CanResearch(Props.nodes[0]) : state.HasResearched(Props.nodes[0]));
                        unlockedT = isUnlocked ? 1 : 0;
                        var count = 0;
                        foreach (var id in Props.nodes)
                        {
                            if (!state.HasResearched(id)) break;
                            count++;
                        }
                        researchedT = count == total ? 1 : 0;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }

                SetAccessibleT(accessibleT);
                SetUnlockedT(unlockedT);
                SetResearchedT(researchedT);
            }

            private void InitialSetup()
            {
                var minTier = int.MaxValue;
                var maxTier = int.MinValue;
                foreach (var id in Props.nodes)
                {
                    if (!ClaimTechDesc.TryGet(id, out var desc)) continue;
                    minTier = Mathf.Min(minTier, desc.Tier);
                    maxTier = Mathf.Max(maxTier, desc.Tier);
                }
                SetMinTier(minTier);
                SetMaxTier(maxTier);
                SetupPositions();
            }

            [SapTarget]
            private void SetupPositions()
            {
                SetStartPosition(GetNodePosition(Props.nodes[0]) ?? Vector2.zero);
                SetEndPosition(GetNodePosition(Props.nodes[^1]) ?? Vector2.zero);
            }

            [SapTarget]
            private void OnNodeHovered(int nodeId)
            {
                NodeRelevancy relevancy;
                if (nodeId <= 0)
                {
                    relevancy = NodeRelevancy.Relevant;
                }
                else
                {
                    if (Props.type != DependencyType.Related && Props.nodes.Contains(nodeId))
                    {
                        relevancy = NodeRelevancy.Relevant;
                    }
                    else
                    {
                        relevancy = NodeRelevancy.Irrelevant;
                    }
                }

                SetRelevancy(relevancy);
            }
        }

        [RishValueType]
        public struct DependencyLineProps
        {
            public ulong claimEntityId;
            public DependencyType type;
            public RishList<int> nodes;
            public RishString color;
        }

        [RishValueType]
        public struct DependencyLineState
        {
            public Vector2 startPosition;
            public Vector2 endPosition;
            public float accessibleT;
            public float researchedT;
            public float unlockedT;
            public Tier minTier;
            public Tier maxTier;
            public NodeRelevancy relevancy;
        }
    }
}