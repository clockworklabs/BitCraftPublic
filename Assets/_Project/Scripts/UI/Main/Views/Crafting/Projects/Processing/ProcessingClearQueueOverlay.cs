using System;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class ProcessingClearQueueOverlay : RishElement<ProcessingClearQueueOverlayProps>
        {
            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "crafting-overlay",
                    "align-items-center",
                    "text-center"
                },
                gap: 3,
                children: new Children
                {
                    H4.Create(text: "Remove from queue"),
                    // TODO: We should show the refunded materials but we need to subscribe to updates on the queue because a project can start processing while we have the overlay open and the queue time changes constantly
                    P.Create(text: "You will be refunded all the materials but you will lose your places in queue and will need to wait the current queue time if you restart these projects."),
                    HStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                key: 1,
                                className: "flex-basis-50",
                                action: Sappy.ClearQueue,
                                label: "Clear Queue"),
                            SmallButton.Create(
                                key: 2,
                                className: "flex-basis-50",
                                action: SappyProps.BackAction,
                                label: "Cancel",
                                type: SmallButton.Type.Secondary)
                        })
                });

            [SapTarget]
            private void ClearQueue()
            {
                Props.clearAction?.Invoke();

                BackAction();
            }
        }

        [RishValueType]
        public struct ProcessingClearQueueOverlayProps
        {
            public Action clearAction;
            public Action backAction;
        }
    }
}