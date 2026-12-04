using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class Research
    {
        public partial class Map : RishElement<MapProps, MapState>
        {
            protected override Element Render()
            {
                const float extraMargin = 35;

                var startTier = ClaimTechDesc.GetMinTier();
                var maxTier = ClaimTechDesc.GetMaxTier();
                var tierRelativePosition = Length.Percent((Props.tier - startTier + 1) * 100f / (maxTier - startTier + 1));
                var initialVerticalOffset = Length.Percent(Mathf.Clamp01(((ClaimTechDesc.Get(Props.inspectedNodeId)?.Tier ?? Props.tier) - startTier) / (float)(maxTier - startTier)) * 100);
                var initialOffset = new Translate(0, initialVerticalOffset);

                return VStack.Create(
                    className: new ClassName
                    {
                        "research-map",
                        "flex-grow-1"
                    },
                    reversed: true,
                    children: new Children
                    {
                        Div.Create(
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "overflow-hidden"
                            },
                            children: new Children
                            {
                                DragArea.Create(
                                    className: "absolute-fill",
                                    holderClassName: "w-100",
                                    axisOfFreedom: DragArea.AxisOfFreedom.Vertical,
                                    behavior: DragArea.VisualBehavior.Stretchy,
                                    extraMargin: (Length)extraMargin,
                                    content: Div.Create(
                                        children: new Children
                                        {
                                            RowsBackground(),
                                            MotionDiv.Create(
                                                className: new ClassName
                                                {
                                                    "position-absolute",
                                                    "left-0",
                                                    "right-0",
                                                    "bottom-0"
                                                },
                                                initial: new Initial { top = false },
                                                animate: new Target
                                                {
                                                    top = tierRelativePosition
                                                },
                                                children: new Children
                                                {
                                                    DisabledHash.Create(
                                                        className: "absolute-fill",
                                                        style: new Style
                                                        {
                                                            backgroundPositionX = new Length { value = -State.offset?.x ?? 0 }
                                                        }),
                                                    Image.Create(
                                                        className: new ClassName
                                                        {
                                                            "research-row",
                                                            "position-absolute",
                                                            "left-0",
                                                            "right-0",
                                                            "bottom-100",
                                                            "themed",
                                                            "tint-gold"
                                                        },
                                                        spriteAddress: "UI/research-tier-current-gradient")
                                                }),
                                        }),
                                    initialOffset: initialOffset,
                                    offset: State.offset.HasValue ? new Vector2(0, State.offset.Value.y) : null),
                                HStack.Create(
                                    className: "flex-grow-1",
                                    children: new Children
                                    {
                                        DragArea.Create(
                                            className: "tier-column",
                                            axisOfFreedom: DragArea.AxisOfFreedom.Vertical,
                                            behavior: DragArea.VisualBehavior.Stretchy,
                                            extraMargin: (Length)extraMargin,
                                            content: TiersColumn(),
                                            initialOffset: initialOffset,
                                            offset: State.offset.HasValue ? new Vector2(0, State.offset.Value.y) : null,
                                            onOffset: Sappy.OnVerticalOffset.Callback),
                                        DragArea.Create(
                                            className: new ClassName
                                            {
                                                "flex-grow-1",
                                                "overflow-hidden"
                                            },
                                            behavior: DragArea.VisualBehavior.Stretchy,
                                            extraMargin: (Length)extraMargin,
                                            content: Div.Create(
                                                children: new Children
                                                {
                                                    DependencyLines.Create(entityId: Props.entityId),
                                                    Tree()
                                                }),
                                            initialOffset: initialOffset,
                                            offset: State.offset,
                                            onOffset: Sappy.OnOffset.Callback)
                                    })
                            }),
                        Div.Create(
                            className: "header",
                            children: new Children
                            {
                                DragArea.Create(
                                    className: new ClassName
                                    {
                                        "flex-grow-1",
                                        "overflow-hidden",
                                        "themed",
                                        "text-gold"
                                    },
                                    axisOfFreedom: DragArea.AxisOfFreedom.Horizontal,
                                    behavior: DragArea.VisualBehavior.Stretchy,
                                    extraMargin: (Length)extraMargin,
                                    content: HStack.Create(
                                        className: "align-items-end",
                                        gap: 4,
                                        children: new Children
                                        {
                                            Div.Create(
                                                className: "general-column",
                                                children: HStack.Create(
                                                    className: "align-items-center",
                                                    gap: 2,
                                                    children: new Children
                                                    {
                                                        FlexibleRTL.Create(className: "flex-grow-1"),
                                                        H5.Create(text: "General"),
                                                        FlexibleRTL.Create(className: "flex-grow-1")
                                                    })),
                                            Div.Create(
                                                className: "homestead-column",
                                                children: HStack.Create(
                                                    className: "align-items-center",
                                                    gap: 2,
                                                    children: new Children
                                                    {
                                                        FlexibleRTL.Create(className: "flex-grow-1"),
                                                        H5.Create(text: "Homestead"),
                                                        FlexibleRTL.Create(className: "flex-grow-1")
                                                    })),
                                            Div.Create(
                                                className: "township-column",
                                                children: HStack.Create(
                                                    className: "align-items-center",
                                                    gap: 2,
                                                    children: new Children
                                                    {
                                                        FlexibleRTL.Create(className: "flex-grow-1"),
                                                        H5.Create(text: "Township"),
                                                        FlexibleRTL.Create(className: "flex-grow-1")
                                                    })),
                                            Div.Create(
                                                className: "township-required-column",
                                                children: HStack.Create(
                                                    className: "align-items-center",
                                                    gap: 2,
                                                    children: new Children
                                                    {
                                                        FlexibleRTL.Create(className: "flex-grow-1"),
                                                        H5.Create(text: "Township Tech"),
                                                        FlexibleRTL.Create(className: "flex-grow-1")
                                                    })),
                                        }),
                                    offset: State.offset.HasValue ? new Vector2(State.offset.Value.x, 0) : null,
                                    onOffset: Sappy.OnHorizontalOffset.Callback),
                                MotionDiv.Create(
                                    className: new ClassName
                                    {
                                        "gradient-mask",
                                        "position-absolute",
                                        "top-100",
                                        "left-0",
                                        "right-0",
                                        "pointer-none"
                                    },
                                    initial: new Initial
                                    {
                                        opacity = false
                                    },
                                    animate: new Target
                                    {
                                        opacity = !State.offset.HasValue || State.offset.Value.y >= 0 || Mathf.Approximately(State.offset.Value.y, 0) ? 0 : 1,
                                        transition = new Transition(FastTweenTransition)
                                    },
                                    children: Image.Create(
                                        className: new ClassName
                                        {
                                            "absolute-fill",
                                            "themed",
                                            "tint-paper"
                                        },
                                        spriteAddress: "UI/research-gradient-mask"))
                            })
                    });
            }

            [RequiresManagedContext]
            private Element RowsBackground() => CreateRows(tier => new RowData
            {
                className = new ClassName
                {
                    "themed",
                    tier % 2 != 0 ? "bg-sand--10" : null
                }
            });

            [RequiresManagedContext]
            private Element TiersColumn() => CreateRows((ClassName)"tier-column", tier =>
            {
                var nodeId = ClaimTechDesc.GetTierUpgrade(tier);
                return new RowData
                {
                    className = new ClassName { "justify-content-center", "align-items-center", "themed", "text-gold" },
                    children = ClaimTechDesc.IsShownInUi(nodeId)
                        ? Node.Create(
                            key: (ulong)nodeId,
                            claimEntityId: Props.entityId,
                            nodeId: nodeId,
                            style: Node.Style.Claim,
                            selected: nodeId == Props.inspectedNodeId,
                            onInspection: SappyProps.OnInspection)
                        : Element.Null
                };
            });

            [RequiresManagedContext]
            private Element Tree() => CreateRows(tier => new RowData
            {
                children = ResearchRow.Create(
                    entityId: Props.entityId,
                    inspectedNodeId: Props.inspectedNodeId,
                    tier: tier,
                    onInspection: SappyProps.OnInspection)
            });

            private struct RowData
            {
                public ClassName className;
                public Children children;

                public void Deconstruct(out ClassName rowClassName, out Children rowChildren)
                {
                    rowClassName = className;
                    rowChildren = children;
                }
            }

            [RequiresManagedContext]
            private Element CreateRows(Func<Tier, RowData> factory) => CreateRows(default, factory);

            [RequiresManagedContext]
            private Element CreateRows(VisualAttributes columnAttributes, Func<Tier, RowData> factory)
            {
                if (factory == null) return Element.Null;

                var startTier = ClaimTechDesc.GetMinTier();
                var maxTier = ClaimTechDesc.GetMaxTier();

                var children = new Children();
                for (var i = startTier; i <= maxTier; i++)
                {
                    var (rowClassName, rowChildren) = factory(i);
                    children.Add(Div.Create(key: (ulong)i, className: rowClassName + "research-row", children: rowChildren));
                }

                return VStack.Create(
                    name: columnAttributes.name,
                    className: columnAttributes.className,
                    style: columnAttributes.style,
                    children: children);
            }

            private void SetOffset(Vector2 value) => SetOffset((Vector2?)value);

            [SapTarget]
            private void OnOffset(Vector2 offset) => SetOffset(offset);

            [SapTarget]
            private void OnVerticalOffset(Vector2 offset) => SetOffset(new Vector2(State.offset?.x ?? 0, offset.y));

            [SapTarget]
            private void OnHorizontalOffset(Vector2 offset) => SetOffset(new Vector2(offset.x, State.offset?.y ?? 0));
        }

        [RishValueType]
        public struct MapProps
        {
            public ulong entityId;
            public Tier tier;
            public bool hasPermissions;
            public int inspectedNodeId;

            public Action<int> onInspection;
        }

        [RishValueType]
        public struct MapState
        {
            public Vector2? offset;
        }
    }
}
