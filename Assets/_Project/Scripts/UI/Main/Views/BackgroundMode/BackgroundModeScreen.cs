using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class BackgroundModeScreen : RishElement<NoProps, BackgroundModeScreenState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            BackgroundModeManager.Toggled += SappyState.SetIsVisible;
        }

        void IMountingListener.ElementWillUnmount()
        {
            BackgroundModeManager.Toggled -= SappyState.SetIsVisible;
        }

        protected override Element Render() => State.isVisible
            ? Image.Create(
                className: new ClassName
                {
                    "absolute-fill",
                    "dark-mode",
                    "themed",
                    "text-azure"
                },
                spriteAddress: "UI/title-background-art",
                scaleMode: ScaleMode.ScaleAndCrop,
                children: Image.Create(
                    className: new ClassName
                    {
                        "absolute-fill",
                        "justify-content-center",
                        "align-items-center",
                        "text-center"
                    },
                    spriteAddress: "UI/title-menu-overlay",
                    children: VStack.Create(
                        gap: 3,
                        children: new Children
                        {
                            H2.Create(
                                className: "text-sand",
                                text: "Background mode active"),
                            H5.Create(
                                className: "text-white",
                                text: "The game uses fewer resources while running in the background"),
                            LargeButton.Create(
                                label: "Return to game",
                                action: Sappy.OnReturnToGameButtonClicked)
                        })))
            : Element.Null;

        [SapTarget]
        private void OnReturnToGameButtonClicked() => BackgroundModeManager.Disable();
    }

    [RishValueType]
    public struct BackgroundModeScreenState
    {
        public bool isVisible;
    }
}