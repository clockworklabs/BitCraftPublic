using System;
using System.Collections.Generic;
using System.Linq;
using Motion;
using RishUI;
using RishUI.Events;
using RishUI.MemoryManagement;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class ScrollView : RishElement<ScrollViewProps, ScrollViewState>, IMountingListener, IPropsListener<ScrollViewProps>
    {
        public enum ScrollBarPosition { Default, Hidden, Right, Bottom, Left }
        public enum Direction { Vertical, Horizontal }

        public const float ScrollMultiplier = 100;
        public const float HackThreshold = 0.5f;
        public const float HackValue = 60;

        private Dictionary<int, float> Sizes { get; } = new();
        private float ComputedContentSize { get; set; }
        // private int ComputedCount { get; set; }
        private float AverageElementSize => Props.elementsSize ?? (Sizes.Count == 0 ? 0 : ComputedContentSize / Sizes.Count);
        private float ProjectedContentSize
        {
            get
            {
                var totalCount = Props.children.Count;
                float elementsSize;
                if (Props.elementsSize.HasValue)
                {
                    elementsSize = totalCount * Props.elementsSize.Value;
                }
                else
                {
                    var projectedCount = Mathf.Max(0, totalCount - Sizes.Count);
                    elementsSize = ComputedContentSize + projectedCount * AverageElementSize;
                }

                return elementsSize + (totalCount - 1) * Props.gap.GetSizeInPixels();
            }
        }
        private float ActualContentSize
        {
            get
            {
                if (Props.elementsSize.HasValue)
                {
                    return ProjectedContentSize;
                }

                return ComputedContentSize + (Sizes.Count - 1) * Props.gap.GetSizeInPixels();
            }
        }

        private SpringAnimationId<float> DragAnimation { get; set; }

        public ScrollView()
        {
            RegisterCallback<WheelEvent>(OnWheel);
            RegisterCallback<VisualChangeEvent>(OnVisualChange, EventPhase.AtTargetOnly);
        }

        void IMountingListener.ElementDidMount() { }
        void IMountingListener.ElementWillUnmount()
        {
            Sizes.Clear();
            ComputedContentSize = 0;
            DragAnimation.Stop();
        }

        void IPropsListener<ScrollViewProps>.PropsDidChange(ScrollViewProps? prev)
        {
            SetupViewportSize();

            if (Props.elementsSize.HasValue)
            {
                ComputedContentSize = 0;
                Sizes.Clear();
                return;
            }

            if (Props.position.HasValue)
            {
                SetPosition(Props.position.Value);
            }

            if (!prev.HasValue) return;

            var prevCount = prev.Value.children.Count;
            var count = Props.children.Count;
            if (prevCount == count) return;
            if (Sizes.Count > count)
            {
                for (int i = count, n = Sizes.Count - 1; i < n; i++)
                {
                    Sizes.Remove(i);
                }
                ComputedContentSize = 0;
                for (var i = 0; i < count; i++)
                {
                    ComputedContentSize += Sizes[i];
                }
            }

            if (!Props.position.HasValue)
            {
                if (prevCount > count)
                {
                    // This is to avoid being scrolled to a position that no longer has
                    // any elements. (e.g. applying a filter that removes a lot of the items
                    // in a scrollview while it's being rendered).
                    // We may want to revisit in the future, in case we want to reset in other situations.
                    SetPosition(0f);
                }
                else if (count > prevCount && Props.inverted && !Mathf.Approximately(State.position, 0))
                {
                    SetPosition(State.position + AverageElementSize);
                }
            }
        }
        void IPropsListener<ScrollViewProps>.PropsWillChange() { }

        internal void SetSize(int index, float size)
        {
            if (Props.elementsSize.HasValue)
            {
                return;
            }

            if (index < 0 || index >= Props.children.Count)
            {
                throw new ArgumentOutOfRangeException();
            }

            float delta;
            if (Sizes.TryGetValue(index, out var prevSize))
            {
                if (Mathf.Approximately(prevSize, size))
                {
                    return;
                }

                delta = size - prevSize;

                ComputedContentSize -= prevSize;
            }
            else
            {
                delta = size - AverageElementSize;
            }

            Sizes[index] = size;

            // Compensate element growing when inverted and scrolling
            if (Props.inverted && !Mathf.Approximately(State.position, 0))
            {
                int lastEntryIndex;
                using (ManagedContext.New())
                {
                    var entries = GetEntries();
                    lastEntryIndex = entries.Count > 0 ? entries[^1].index : index;
                }
                if (index < lastEntryIndex)
                {
                    SetPosition(State.position + delta);
                }
            }

            ComputedContentSize += size;
            if (ProjectedContentSize <= State.viewportSize)
            {
                SetPosition(0);
            }
            Dirty(true);
        }

        protected override Element Render()
        {
            var entries = GetEntries();
            var children = new Children();
            foreach (var entry in entries)
            {
                var index = entry.index;
                var position = entry.position;
                var child = Props.children[index];
                var key = child.TryGetKey(out var k) && k > 0 ? k : (ulong)index;
                children.Add(ScrollViewElement.Create(
                    key: key,
                    index: index,
                    direction: Props.direction,
                    content: child,
                    position: position,
                    inverted: Props.inverted,
                    fixedSize: Props.elementsSize));
            }

            return Roots.Div.Create(
                attributes: Props.attributes,
                children: new Children
                {
                    Roots.Div.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "pointer-detection",
                            Props.showOverflow ? null : "overflow-hidden"
                        },
                        children: children),
                    ScrollBar.Create(
                        context: Props.context,
                        scrollBarPosition: Props.scrollBarPosition,
                        direction: Props.direction,
                        position: State.position,
                        viewportSize: State.viewportSize,
                        actualContentSize: ActualContentSize,
                        projectedContentSize: ProjectedContentSize,
                        onDragAction: Sappy.OnDrag,
                        inverted: Props.inverted,
                        overlapContent: Props.scrollBarOverlapsContent)
                });
        }

        private struct Entry
        {
            public int index;
            public ulong key;
            public float position;
        }

        [RequiresManagedContext]
        private RishList<Entry> GetEntries()
        {
            if (State.viewportSize <= 0) return RishList<Entry>.Null;

            const float defaultBufferSize = 0.45f;
            const float maxBufferSize = 2f;
            var bufferSize = Mathf.Approximately(State.targetPosition, State.position) ? defaultBufferSize : Mathf.Clamp(Mathf.Abs(State.targetPosition - State.position) / State.viewportSize, defaultBufferSize, maxBufferSize);
            var bottomBuffer = 1 + bufferSize;
            var topBuffer = -bufferSize;
            
            var alwaysMounted = Props.alwaysMountedIndices;

            var position = -State.position;
            var gapSize = Props.gap.GetSizeInPixels();
            var entries = new RishList<Entry>();
            for (int i = 0, n = Props.children.Count; i < n; i++)
            {
                if (i > 0)
                {
                    position += gapSize;
                }

                var outsideOfViewport = false;

                var elementPosition = position;
                if (elementPosition / State.viewportSize >= bottomBuffer)
                {
                    outsideOfViewport = true;
                    if (alwaysMounted.Count <= 0)
                    {
                        break;
                    }
                }

                var size = Props.elementsSize ?? Sizes.GetValueOrDefault(i, AverageElementSize > 0 ? AverageElementSize : -1);
                if (size >= 0)
                {
                    position += size;
                }

                if (position / State.viewportSize <= topBuffer)
                {
                    outsideOfViewport = true;
                }

                if (!outsideOfViewport || alwaysMounted.Contains(i))
                {
                    entries.Add(new Entry
                    {
                        index = i,
                        position = elementPosition
                    });
                }

                if (size < 0)
                {
                    break;
                }
            }

            return entries;
        }

        private void OnVisualChange(VisualChangeEvent evt) => SetupViewportSize();

        private void OnWheel(WheelEvent evt)
        {
            float wheelDelta;
            if (Props.direction == Direction.Vertical)
            {
                wheelDelta = evt.delta.y;
            }
            else
            {
                var shiftPressed = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                wheelDelta = shiftPressed || (Mathf.Abs(evt.delta.y) > Mathf.Abs(evt.delta.x) && GetFirstAncestorOfType<ScrollView>() == null)
                    ? evt.delta.y
                    : evt.delta.x;
            }
            if (Mathf.Approximately(wheelDelta, 0))
            {
                return;
            }
            
            evt.StopPropagation();

            // This is a TERRIBLE workaround for an issue we can't figure out. For some reason in the Playground scene
            // the value reported by WheelEvent.delta.x/y is 3/-3 while in the Main game scene it's 0.05/-0.05.
            if (Mathf.Abs(wheelDelta) < HackThreshold)
            {
                wheelDelta *= HackValue;
            }

            // Pref value is between 0 and 1
            var prefsSensitivity = UserPrefs.MouseWheelSensitivity.Value;
            var prefsMultiplier = prefsSensitivity switch
            {
                <= 0.5f => Mathf.Lerp(0.1f, 1f, prefsSensitivity * 2),
                > 0.5f => Mathf.Lerp(1f, 10f, (prefsSensitivity - 0.5f) * 2),
                _ => 1f
            };

            OnDrag(wheelDelta * ScrollMultiplier * prefsMultiplier);
        }

        [SapTarget]
        private void OnDrag(float delta, bool animate = true)
        {
            if (ActualContentSize < State.viewportSize)
            {
                return;
            }

            if (Props.inverted)
            {
                delta = -delta;
            }

            var hasInitialVelocity = DragAnimation.GetVelocity(out var currentVelocity);

            var target = Mathf.Clamp((animate && hasInitialVelocity ? State.targetPosition : State.position) + delta, 0, ProjectedContentSize - State.viewportSize);

            SetTargetPosition(target);

            DragAnimation.Stop();
            if (animate)
            {
                DragAnimation = DoMotion.Spring(Sappy.GetPosition, Sappy.SetPosition, target);
                if (hasInitialVelocity)
                {
                    DragAnimation.SetInitialVelocity(currentVelocity);
                }
            }
            else
            {
                SetPosition(target);
            }
        }

        private void SetupViewportSize() =>
            SetViewportSize(Props.direction == Direction.Vertical ? ContentRect.height : ContentRect.width);

        [SapTarget]
        private float GetPosition() => Props.position ?? State.position;
        [SapTarget]
        private void SetPosition(float v)
        {
            OnPosition(v);
            RishSetPosition(v);
        }
    }

    [RishValueType]
    public struct ScrollViewProps
    {
        public UIContext context;

        public float? position;

        [Expand]
        public VisualAttributes attributes;

        public ScrollView.Direction direction;
        public ScrollView.ScrollBarPosition scrollBarPosition;
        public bool scrollBarOverlapsContent;

        public Spacer gap;
        public bool showOverflow;
        public Children children;
        public bool inverted;

        public RishList<int> alwaysMountedIndices;

        public float? elementsSize;

        public Action<float> onPosition;
    }

    [RishValueType]
    public struct ScrollViewState
    {
        public float position;
        public float targetPosition;
        public float viewportSize;
    }
}