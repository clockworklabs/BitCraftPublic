using System;
using Motion;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class ChatArea
    {
        public partial class MessagesScrollView : RishElement<MessagesScrollViewProps, MessagesScrollViewState>, IMountingListener, IPropsListener<MessagesScrollViewProps>
        {
            private static readonly TimeSpan HidingTime = TimeSpan.FromSeconds(90);

            private CountdownId ExpiryCountdown { get; set; }

            void IMountingListener.ElementDidMount()
            {
                GlobalState.OnDirtyTab += OnDirtyTab;
            }
            void IMountingListener.ElementWillUnmount()
            {
                ExpiryCountdown.Stop();
                GlobalState.OnDirtyTab -= OnDirtyTab;
            }

            void IPropsListener<MessagesScrollViewProps>.PropsDidChange(MessagesScrollViewProps? prev)
            {
                SetupMessages();
            }
            void IPropsListener<MessagesScrollViewProps>.PropsWillChange() { }

            protected override Element Render() => VScrollView.Create(
                className: new ClassName
                {
                    "flex-grow-1",
                    "ml-5"
                },
                context: UIContext.HUD,
                inverted: true,
                scrollBarSide: Props.focused ? VScrollView.ScrollBarSide.Left : VScrollView.ScrollBarSide.Hidden,
                position: Props.focused ? null : 0,
                children: State.messages);

            private void SetupMessages()
            {
                ExpiryCountdown.Stop();

                using (ManagedContext.New())
                {
                    var now = DateTime.Now;
                    var keepVisible = Props.focused || Props.active;
                    TimeSpan? nextExpiry = null;
                    var visibleMessageCount = 0;
                    var children = new Children();
                    var data = GlobalState.GetMessages(Props.tabIndex);
                    DateTime? prevDate = null;
                    for (var i = data.Count - 1; i >= 0; i--)
                    {
                        var message = data[i];
                        var timestamp = message.timestamp;
                        var date = timestamp.Date;

                        // Don't show moderated messages from other players
                        if (message.body.StartsWith("[message auto-moderated") && message.authorEntityId != Player.LocalEntityId)
                        {
                            continue;
                        }

                        var remaining = HidingTime - (now - timestamp);
                        var visible = keepVisible || remaining > TimeSpan.Zero;
                        if (visible)
                        {
                            visibleMessageCount++;
                            if (!keepVisible && (!nextExpiry.HasValue || remaining < nextExpiry.Value))
                            {
                                nextExpiry = remaining;
                            }
                        }

                        if (prevDate.HasValue)
                        {
                            var delta = (prevDate.Value - date).Days;
                            if (delta > 0)
                            {
                                children.Add(Divider.Create(focused: Props.focused, date: prevDate.Value));
                            }
                        }
                        prevDate = date;

                        children.Add(Message.Create(
                            key: message.entityId > 0 ? message.entityId : (ulong)i + 1,
                            messageEntityId: message.entityId,
                            focused: Props.focused,
                            visible: visible,
                            timestamp: timestamp,
                            channel: message.channel,
                            target: message.target,
                            authorEntityId: message.authorEntityId,
                            authorUsername: message.authorUsername,
                            titleId: message.titleId,
                            body: message.body,
                            script: message.script,
                            onChannel: SappyProps.OnChannel));

                        if (i == 0)
                        {
                            var daysAgoCount = (DateTime.Today - date).Days;
                            if (daysAgoCount > 0)
                            {
                                children.Add(Divider.Create(focused: Props.focused, date: date));
                            }
                        }
                    }

                    SetMessages(children);
                    SetVisibleMessageCount(visibleMessageCount);
                    if (nextExpiry.HasValue)
                    {
                        ExpiryCountdown = DoMotion.Countdown((float)nextExpiry.Value.TotalSeconds, SetupMessages);
                    }
                    Props.hasVisibleMessagesAction?.Invoke(visibleMessageCount > 0);
                }
            }

            private void OnDirtyTab(int index)
            {
                if (index == Props.tabIndex)
                {
                    SetupMessages();
                }
            }
        }

        [RishValueType]
        public struct MessagesScrollViewProps
        {
            public int tabIndex;
            public bool focused;
            public bool active;

            [IgnoreComparison]
            public Action<VisualChannelOptions, ChatTarget> onChannel;
            [IgnoreComparison]
            public Action<bool> hasVisibleMessagesAction;
        }

        [RishValueType]
        public struct MessagesScrollViewState
        {
            public Children messages;
            public int visibleMessageCount;
        }
    }
}