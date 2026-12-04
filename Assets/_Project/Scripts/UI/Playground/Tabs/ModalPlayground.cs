using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab ModalTab => new Tab { title = "Modal", hudContent = ModalPlayground.Create() };

        public partial class ModalPlayground : RishElement<NoProps, ModalPlaygroundState>
        {
            protected override Element Render() => Div.Create(
                className: "flex-grow-1",
                children: new Children
                {
                    Modal.Create(
                        size: Modal.Size.MD,
                        title: State.title,
                        onTitleEdited: SetTitle,
                        subtitle: "Tier 1",
                        content: Slider.Create(
                            value: State.sliderValue,
                            action: SetSliderValue),
                        open: true),
                    Modal.Create(
                        size: Modal.Size.LG,
                        title: State.title,
                        editableTitle: true,
                        canEditTitle: true,
                        onTitleEdited: SetTitle,
                        content: VStack.Create(gap: 2, children: new Children {
                            P.Create(text: LoremIpsum),
                            LargeButton.Create(action: Decrease, label: "Decrease"),
                            LargeButton.Create(action: Increase, label: "Increase")
                        }),
                        open: true),
                    Modal.Create(
                        title: State.title,
                        onTitleEdited: SetTitle,
                        icon: SimplifiedIcons.Creatures,
                        content: VStack.Create(gap: 2, children: new Children {
                            P.Create(text: LoremIpsum),
                            LargeButton.Create(action: Reset, label: "Reset")
                        }),
                        open: true),
                    Modal.Create(
                        title: State.title,
                        editableTitle: true,
                        canEditTitle: true,
                        onTitleEdited: SetTitle,
                        content: VStack.Create(gap: 2, children: new Children {
                            P.Create(text: LoremIpsum),
                            LargeButton.Create(action: Reset, label: "Reset")
                        }),
                        overlay: new ModalOverlay
                        {
                            border = RTLDetails.VerySimple(),
                            content = P.Create(text: "This is an overlay")
                        },
                        open: true)
                });

            private void Decrease() => SetSliderValue(Mathf.Clamp01(State.sliderValue - 0.1f));
            private void Increase() => SetSliderValue(Mathf.Clamp01(State.sliderValue + 0.1f));
            private void Reset() => SetSliderValue(0);

            private void SetTitle(string title) => SetTitle((RishString)title);
        }

        [RishValueType]
        public struct ModalPlaygroundState
        {
            public float sliderValue;
            public RishString title;

            [Default]
            private static ModalPlaygroundState Default => new()
            {
                title = "Title"
            };
        }
    }
}