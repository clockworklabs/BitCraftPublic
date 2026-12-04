using System;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class FullScreenContext : RishElement<FullScreenContextProps, FullScreenContextState>, IMountingListener
    {
        private static SapStem<Element> OnNewElementStem { get; } = new();
        private static SapTargets<Element> OnNewElement => OnNewElementStem.Targets;
        private static SapStem OnCloseStem { get; } = new();
        private static SapTargets OnClose => OnCloseStem.Targets;

        private static int Count { get; set; }
        public static bool IsOpen => Count > 0;

        void IMountingListener.ElementDidMount()
        {
            OnNewElement.Add(Sappy.Push);
            OnClose.Add(Sappy.Pop);
        }
        void IMountingListener.ElementWillUnmount()
        {
            OnNewElement.Remove(Sappy.Push);
            OnClose.Remove(Sappy.Pop);
        }

        protected override Element Render() => Div.Create(
            attributes: Props.attributes,
            children: new Children {
                Props.children,
                State.children
            });

        public static void Show(Element content)
        {
            if (!content.IsValid) return;

            Count++;
            OnNewElementStem.Send(content);
        }
        public static bool CloseLast()
        {
            if (Count <= 0) return false;

            Count--;
            OnCloseStem.Send();

            return true;
        }
        public static bool CloseAll()
        {
            if (Count <= 0) return false;

            for (var i = Count - 1; i >= 0; i--)
            {
                CloseLast();
            }

            return true;
        }

        [SapTarget]
        private void Push(Element content)
        {
            if (!content.IsValid) return;

            using (ManagedContext.New())
            {
                SetChildren(new Children
                {
                    State.children,
                    FullScreenWindow.Create(content: content)
                });
            }
        }

        [SapTarget]
        private void Pop()
        {
            if (State.children.Count <= 0) return;

            using (ManagedContext.New())
            {
                var children = new Children();
                for (int i = 0, n = State.children.Count - 1; i < n; i++)
                {
                    children.Add(State.children[i]);
                }

                SetChildren(children);
            }
        }
    }

    [RishValueType]
    public struct FullScreenContextProps
    {
        [Expand]
        public VisualAttributes attributes;

        public Children children;
    }

    [RishValueType]
    public struct FullScreenContextState
    {
        public Children children;
    }
}