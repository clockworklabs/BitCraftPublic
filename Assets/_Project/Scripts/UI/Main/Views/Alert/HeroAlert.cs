using System;
using System.Collections.Generic;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class HeroAlert : RishElement, IMountingListener
    {
        private static SapStem OnQueueChangedStem { get; } = new();
        private static SapTargets OnQueueChanged => OnQueueChangedStem.Targets;

        private static Queue<QueueElement> Queue { get; } = new();
        private static HashSet<int> Dequeued { get; } = new();

        void IMountingListener.ElementDidMount()
        {
            OnQueueChanged.Add(Sappy.MakeDirty);
        }

        void IMountingListener.ElementWillUnmount()
        {
            OnQueueChanged.Remove(Sappy.MakeDirty);
            Queue.Clear();
            Dequeued.Clear();
        }

        protected override Element Render()
        {
            if (!Queue.TryPeek(out var element)) return Element.Null;
            var data = element.data;
            return Div.Create(
                className: new ClassName
                {
                    "absolute-fill",
                    "pointer-detection",
                    "justify-content-center",
                    "align-items-center"
                },
                children: Square.Create(
                    className: new ClassName
                    {
                        "hero-alert",
                        "themed",
                        "tint-paper",
                        "text-azure"
                    },
                    radius: 3,
                    children: new Children
                    {
                        VStack.Create(
                            children: new Children
                            {
                                Image.Create(
                                    className: new ClassName
                                    {
                                        "hero-alert-image",
                                        "themed",
                                        "tint-wine"
                                    },
                                    spriteAddress: "UI/alert-hero-header-rtl",
                                    children: new Children
                                    {
                                        Image.Create(className: "absolute-fill", spriteAddress: data.backgroundSpriteAddress),
                                        Image.Create(className: "absolute-fill", spriteAddress: data.foregroundSpriteAddress)
                                    }),
                                VStack.Create(
                                    className: new ClassName
                                    {
                                        "p-4",
                                        "align-items-center",
                                        "text-center"
                                    },
                                    gap: 4,
                                    children: new Children
                                    {
                                        VStack.Create(
                                            gap: 3,
                                            children: new Children
                                            {
                                                H5.Create(text: data.subtitle),
                                                H2.Create(text: data.title)
                                            }),
                                        RTL.Create(
                                            className: new ClassName
                                            {
                                                "themed",
                                                "tint-azure"
                                            },
                                            details: 4,
                                            customColor: true,
                                            size: RTL.Size.S400),
                                        P.Create(
                                            style: new Style
                                            {
                                                unityParagraphSpacing = Spacer.V3().GetSizeInPixels()
                                            },
                                            text: data.body),
                                        Image.Create(
                                            className: new ClassName
                                            {
                                                "hero-alert-rtl",
                                                "themed",
                                                "tint-wine--10",
                                            },
                                            spriteAddress: "UI/alert-hero-description-line"),
                                        LargeButton.Create(className: "align-self-stretch", label: data.actionText, action: DoAction)
                                    })
                            }),
                        RTLSquare.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "themed",
                                "tint-wine--20",
                                "dm-tint-jasmine--10",
                                "m-1",
                                "pointer-none"
                            },
                            details: 3)
                    }));
        }

        [SapTarget]
        private void DoAction()
        {
            if (Queue.TryPeek(out var element))
            {
                element.data.action?.Invoke();

                Dequeue();
            }
        }

        [SapTarget]
        private void MakeDirty() => Dirty();

        public static int Show(HeroAlertData data)
        {
            var id = Queue.TryPeek(out var element) ? element.id + Queue.Count : 1;
            Queue.Enqueue(new QueueElement
            {
                id = id,
                data = data,
            });
            OnQueueChangedStem.Send();
            return id;
        }

        public static void Dequeue(int id)
        {
            if (!Queue.TryPeek(out var element)) return;
            if (element.id == id)
            {
                Dequeue();
            }
            else
            {
                Dequeued.Add(id);
            }
        }

        private static void Dequeue()
        {
            Queue.Dequeue();
            while (Queue.TryPeek(out var element) && Dequeued.Contains(element.id))
            {
                Dequeued.Remove(element.id);
                Queue.Dequeue();
            }
            OnQueueChangedStem.Send();
        }

        private struct QueueElement
        {
            public int id;
            public HeroAlertData data;
        }
    }

    public struct HeroAlertData
    {
        public RishString backgroundSpriteAddress;
        public RishString foregroundSpriteAddress;
        public RishString subtitle;
        public RishString title;
        public RishString body;
        public RishString actionText;
        public Action action;
    }
}