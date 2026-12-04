using System;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    [RishValueType]
    public struct Overlay
    {
        public RTLDetails? borderDetails;
        public Spacer? padding;
        public Element content;
        public bool canBeDismissed;

        public bool IsValid => content.IsValid;
    }
    
    [RishValueType]
    public struct BasicOverlay
    {
        public RTLDetails? borderDetails;
        public Spacer? padding;
        public RishString title;
        public Element content;
        public bool showSubmit;
        public bool showCancel;
        public RishString submitText;
        public RishString cancelText;
        public Action submitAction;
        public bool irreversible;

        [RequiresManagedContext]
        public static implicit operator Overlay(BasicOverlay basicOverlay) => new()
        {
            borderDetails = basicOverlay.borderDetails,
            padding = basicOverlay.padding,
            content = OverlayContext.BasicOverlayContent.Create(
                title: basicOverlay.title,
                content: basicOverlay.content,
                showSubmit: basicOverlay.showSubmit,
                showCancel: basicOverlay.showCancel,
                submitText: basicOverlay.submitText,
                cancelText: basicOverlay.cancelText,
                submitAction: basicOverlay.submitAction,
                irreversible: basicOverlay.irreversible),
            canBeDismissed = basicOverlay.showCancel,
        };
    }
}