using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class AbstractEventNotification : RishElement<AbstractEventNotificationProps>
    {
        protected override Element Render() => Div.Create(
            className: new ClassName
            {
                "event-notification",
                "position-absolute",
                "align-self-center",
                "text-paper"
            },
            children: new Children
            {
                Image.Create(
                    className: "absolute-fill",
                    spriteAddress: "UI/notification-event-background"),
                VStack.Create(
                    gap: 3,
                    className: "align-items-center",
                    children: new Children
                    {
                        Div.Create(className: "text-sand", children: Icon.Create(size: 5, symbol: Props.icon)),
                        Props.children
                    })
            });
    }

    [RishValueType]
    public struct AbstractEventNotificationProps
    {
        public RishString icon;
        public Children children;
    }
}