using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy.Playground
{
    public partial class TabController : RishElement<TabControllerProps, TabControllerState>
    {
        protected override Element Render()
        {
            var tabs = Props.tabs;
            var tabsCount = tabs.Count;
            var index = State.index;
            if (index >= tabsCount)
            {
                return Element.Null;
            }

            var buttons = new Children();
            for (var i = 0; i < tabsCount; i++)
            {
                var tab = tabs[i];
                var tabIndex = i;
                buttons.Add(SmallButton.Create(
                    label: tab.title,
                    context: i == index ? UIContext.Modal : UIContext.HUD,
                    action: () => NavigateTo(tabIndex)
                ));
            }

            var currentTab = tabs[index];
            if (currentTab.needsStaticData && !PlaygroundSession.IsConnected)
            {
                currentTab = new Tab
                {
                    modalContent = H3.Create(text: "Static Data not loaded.")
                };
            }

            var contextualTab = currentTab.modalContent.IsValid && currentTab.hudContent.IsValid;
            var swapContextButton = contextualTab
                ? Div.Create(className: new ClassName
                {
                    "position-absolute",
                    "bottom-0",
                    "left-0",
                    "p-3"
                }, children: SmallButton.Create(
                    icon: BasicIcons.Swap,
                    action: SwapContext,
                    context: UIContext.HUD
                ))
                : Element.Null;

            var content = State.context == UIContext.Modal ? currentTab.modalContent : currentTab.hudContent;

            return VStack.Create(
                className: "absolute-fill",
                children: new Children
                {
                    Image.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "themed",
                            "text-azure",
                            "p-5"
                        },
                        scaleMode: ScaleMode.ScaleAndCrop,
                        spriteAddress: State.context == UIContext.HUD
                            ? "UI/screenshot"
                            : string.Empty,
                        children: new Children
                        {
                            content,
                            swapContextButton
                        }),
                    Div.Create(children: new Children
                    {
                        ModalShadow.Create(blur: 2),
                        HStack.Create(
                            className: new ClassName
                            {
                                "align-items-center",
                                "p-5",
                                "themed",
                                "bg-paper"
                            },
                            gap: 4,
                            children: new Children {
                                SmallButton.Create(
                                    icon: BasicIcons.Swap,
                                    action: ThemedContainer.SwapTheme,
                                    context: UIContext.HUD),
                                HScrollView.Create(
                                    className: new ClassName
                                    {
                                        "flex-grow-1",
                                        "align-self-stretch"
                                    },
                                    gap: 1,
                                    children: buttons)
                            })
                    })
                });
        }

        private void NavigateTo(int index)
        {
            SetIndex(index);
            var tab = Props.tabs[index];
            SetContext(tab.modalContent.IsValid ? UIContext.Modal : tab.hudContent.IsValid ? UIContext.HUD : UIContext.Modal);
        }

        private void SwapContext() => SetContext(State.context == UIContext.Modal ? UIContext.HUD : UIContext.Modal);
    }

    [RishValueType]
    public struct Tab
    {
        public RishString title;
        public bool needsStaticData;
        public Element modalContent;
        public Element hudContent;
    }

    [RishValueType]
    public struct TabControllerProps
    {
        public RishList<Tab> tabs;
    }

    [RishValueType]
    public struct TabControllerState
    {
        public int index;
        public UIContext context;
    }
}