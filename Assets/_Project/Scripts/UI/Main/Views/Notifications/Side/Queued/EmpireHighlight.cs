using System;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class QueuedNotifications
    {
        public partial class EmpireHighlight : RishElement<EmpireHighlightProps, EmpireHighlightState>, IPropsListener<EmpireHighlightProps>
        {
            void IPropsListener<EmpireHighlightProps>.PropsDidChange(EmpireHighlightProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                Setup(Global.EmpireNotificationState.Get(Props.entityId));
            }
            void IPropsListener<EmpireHighlightProps>.PropsWillChange() { }

            protected override Element Render() => AbstractNotification.Create(
                tagTitle: State.tagTitle,
                tagIcon: State.tagIcon,
                index: Props.index,
                total: Props.total,
                content: HStack.Create(
                    className: new ClassName
                    {
                        "flex-grow-1",
                        "align-items-center"
                    },
                    gap: 2,
                    children: new Children
                    {
                        State.username.IsEmpty
                            ? Element.Null
                            : PortraitImage.Create(className: "queued-notification-sprite", username: State.username),
                        VStack.Create(
                            gap: 1,
                            children: new Children
                            {
                                H6.Create(text: State.title, skipI18N: true),
                                P.Create(text: State.description, enableRichText: true)
                            }),
                        // TODO: Quantity for donations
                    }));

            private void Setup(Global.EmpireNotificationState state)
            {
                SetTagTitle(EmpireNotificationUtilities.GetTitleForNotification(state));
                SetTagIcon(EmpireNotificationUtilities.GetSymbolForNotification(state));
                SetTitle(EmpireNotificationUtilities.GetSubTitleForNotification(state));
                SetDescription(Global.EmpireNotificationState.GetText(state.NotificationType, state.TextReplacement));

                if (EmpireNotificationUtilities.ShouldDisplayPlayerPortrait(state.NotificationType))
                {
                    var username = EmpireNotificationUtilities.GetEmpireNotificationUserName(state);
                    SetUsername(username);
                }
                else
                {
                    SetUsername(default);
                }
            }
        }

        [RishValueType]
        public struct EmpireHighlightProps
        {
            public ulong entityId;
            public int index;
            public int total;
        }

        [RishValueType]
        public struct EmpireHighlightState
        {
            public RishString tagTitle;
            public RishString tagIcon;
            public RishString title;
            public RishString description;
            public RishString username;
            public Guid playerTextureGuid;
        }
    }
}