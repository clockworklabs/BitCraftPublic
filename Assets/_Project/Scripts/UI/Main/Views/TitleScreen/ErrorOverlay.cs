using System;
using System.Collections;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class ErrorOverlay : RishElement<ErrorOverlayProps>
        {
            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "text-center",
                    "text-white",
                    "p-4"
                },
                gap: 4,
                children: new Children
                {
                    H4.Create(text: Props.title),
                    Image.Create(
                        className: "tint-white--2",
                        spriteAddress: "UI/title-overlay-divider"),
                    P.Create(text: Props.description),
                    Image.Create(
                        className: "tint-white--2",
                        spriteAddress: "UI/title-overlay-divider"),
                    VStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                label: "Disconnect",
                                action: OnDisconnectButtonClicked),
                        })
                }
            );

            private void OnDisconnectButtonClicked() => SharedGameObject.Instance.StartCoroutine(DisconnectNextFrame());

            private IEnumerator DisconnectNextFrame()
            {
                RequestManager.Shared.PlayerQueueLeave();
                yield return null;
                GameInitializer.Shared.DisconnectToTitleScreen();

                Props.disconnectedAction?.Invoke();
            }
        }

        [RishValueType]
        public struct ErrorOverlayProps
        {
            public RishString title;
            public RishString description;

            [IgnoreComparison]
            public Action disconnectedAction;
        }
    }
}