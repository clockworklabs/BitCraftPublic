using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class StackedDiv : RishElement<StackedDivProps, StackedDivState>, IPropsListener<StackedDivProps>
    {
        private ulong NextKey { get; set; } = 1;

        void IPropsListener<StackedDivProps>.PropsDidChange(StackedDivProps? prev)
        {
            if (prev.HasValue && RishUtils.Compare(prev.Value.children, Props.children)) return;

            NavigateTo(Props.layer, Props.children);
        }
        void IPropsListener<StackedDivProps>.PropsWillChange() { }

        protected override Element Render()
        {
            var children = new Children();
            foreach (var props in State.childrenProps)
            {
                children.Add(Content.Create(key: props.elementKey, props: props));
            }

            return Div.Create(
                attributes: Props.attributes + new ClassName { "overflow-hidden" },
                children: children);
        }

        private void NavigateTo(int layer, Children children)
        {
            var newChild = new ContentProps
            {
                elementKey = NextKey++,
                layer = layer,
                children = children,
                onEnter = OnEnter,
                onExit = OnExit
            };

            using (ManagedContext.New())
            {
                var childrenProps = new RishList<ContentProps>();
                var inserted = false;
                for (int i = 0, n = State.childrenProps.Count; i < n; i++)
                {
                    var oldChild = State.childrenProps[i];
                    if (oldChild.layer < layer)
                    {
                        childrenProps.Add(Props.actAsCarousel
                            ? new ContentProps(oldChild) { side = oldChild.layer - layer }
                            : oldChild);
                    }
                    else if (oldChild.layer == layer)
                    {
                        if (!inserted)
                        {
                            childrenProps.Add(new ContentProps(newChild) { initialSide = 1 });
                            inserted = true;
                        }

                        childrenProps.Add(new ContentProps(oldChild) { side = -1 });
                    }
                    else
                    {
                        if (!inserted)
                        {
                            childrenProps.Add(Props.actAsCarousel
                                ? new ContentProps(newChild) { initialSide = -1 }
                                : newChild);
                            inserted = true;
                        }

                        childrenProps.Add(new ContentProps(oldChild)
                        {
                            side = Props.actAsCarousel ? oldChild.layer - layer : 1
                        });
                    }
                }

                if (!inserted)
                {
                    if (childrenProps.Count > 0)
                    {
                        childrenProps.Add(new ContentProps(newChild) { initialSide = 1 });
                    }
                    else
                    {
                        childrenProps.Add(newChild);
                    }
                }

                SetChildrenProps(childrenProps);
            }
        }

        private void OnEnter(ulong key)
        {
            using (ManagedContext.New())
            {
                var layer = -1;
                var childrenProps = new RishList<ContentProps>();
                for (int i = 0, n = State.childrenProps.Count; i < n; i++)
                {
                    var child = State.childrenProps[i];
                    if (child.elementKey == key)
                    {
                        layer = child.layer;
                    }
                    else if (layer < 0 || child.layer <= layer)
                    {
                        continue;
                    }

                    childrenProps.Add(child);
                }

                SetChildrenProps(childrenProps);
            }
        }

        private void OnExit(ulong key)
        {
            using (ManagedContext.New())
            {
                var childrenProps = new RishList<ContentProps>();
                for (int i = 0, n = State.childrenProps.Count; i < n; i++)
                {
                    var child = State.childrenProps[i];
                    if (child.elementKey == key) continue;
                    childrenProps.Add(child);
                }

                SetChildrenProps(childrenProps);
            }
        }
    }

    [RishValueType]
    public struct StackedDivProps
    {
        [Expand]
        public VisualAttributes attributes;

        public int layer;
        public bool actAsCarousel;

        public Children children;
    }

    [RishValueType]
    public struct StackedDivState
    {
        public RishList<StackedDiv.ContentProps> childrenProps;
    }
}