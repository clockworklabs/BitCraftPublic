using System;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class ChatArea
    {
        public partial class ChannelsDropdown : RishElement<ChannelsDropdownProps, ChannelsDropdownState>, IMountingListener, IPropsListener<ChannelsDropdownProps>
        {
            void IMountingListener.ElementDidMount()
            {
                GlobalState.OnTargetsUpdate += SetupTargets;
            }
            void IMountingListener.ElementWillUnmount()
            {
                GlobalState.OnTargetsUpdate -= SetupTargets;
            }

            void IPropsListener<ChannelsDropdownProps>.PropsDidChange(ChannelsDropdownProps? prev)
            {
                if (prev.HasValue) return;
                SetupTargets();
            }
            void IPropsListener<ChannelsDropdownProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var options = new RishList<DropdownOption>();
                for (int i = 0, n = (int)VisualChannelOptions.Count; i < n; i++)
                {
                    var channel = (VisualChannelOptions)i;
                    options.Add(channel switch
                    {
                        VisualChannelOptions.Local => new DropdownOption
                        {
                            index = i,
                            label = "Local",
                            metadata = "/s"
                        },
                        VisualChannelOptions.General => new DropdownOption
                        {
                            index = i,
                            label = "Region",
                            metadata = "/y"
                        },
                        VisualChannelOptions.LookingForGroup => new DropdownOption
                        {
                            index = i,
                            label = "Looking For Group",
                            metadata = "/lfg"
                        },
                        VisualChannelOptions.Trade => new DropdownOption
                        {
                            index = i,
                            label = "Trade",
                            metadata = "/t"
                        }
                    });
                }

                for (var i = 0; i < State.targets.Count; i++)
                {
                    var target = State.targets[i];
                    options.Add(new DropdownOption
                    {
                        index = i + (int)VisualChannelOptions.Count,
                        label = target.name,
                        metadata = target.type == ChatTargetType.Player ? $"/w {target.name}" : $"/c{i + 1}"
                    });
                }

                int index;
                if (Props.channel < VisualChannelOptions.Count)
                {
                    index = (int)Props.channel;
                }
                else
                {
                    index = -1;
                    for (int i = 0, n = State.targets.Count; i < n; i++)
                    {
                        if (State.targets[i].entityId == Props.target.entityId)
                        {
                            index = (int)VisualChannelOptions.Count + i;
                            break;
                        }
                    }
                }

                return SmallDropdown.Create(
                    className: new ClassName
                    {
                        "channel-dropdown-btn",
                        "text-ellipsis"
                    },
                    menuClassName: "channel-selector-menu",
                    context: Props.context,
                    index: index,
                    options: options,
                    placeholderLabel: Props.target.name,
                    buttonType: SmallButton.Type.Secondary,
                    menuSide: SmallDropdown.MenuSide.Top,
                    action: OnSelection,
                    onOpen: OnOpen);
            }

            private void OnSelection(int index)
            {
                const int count = (int)VisualChannelOptions.Count;

                VisualChannelOptions channel;
                ChatTarget target;
                if (index >= count)
                {
                    channel = VisualChannelOptions.Targeted;
                    target = State.targets[index - count];
                }
                else
                {
                    channel = (VisualChannelOptions)index;
                    target = default;
                }
                Props.onSelection?.Invoke(channel, target);
            }

            private void OnOpen(bool value) => Props.onOpen?.Invoke(value);

            private void SetupTargets()
            {
                var targetFound = false;
                using (ManagedContext.New())
                {
                    var result = new RishList<ChatTarget>();
                    foreach (var target in GlobalState.GetChannels())
                    {
                        result.Add(target);
                        targetFound |= target.entityId == Props.target.entityId;
                    }
                    foreach (var target in GlobalState.GetWhispers())
                    {
                        result.Add(target);
                    }

                    SetTargets(result);
                }

                if (Props.target.entityId > 0 && !targetFound && Props.channel == VisualChannelOptions.Targeted && Props.target.type == ChatTargetType.Channel)
                {
                    OnSelection(0);
                }
            }
        }

        [RishValueType]
        public struct ChannelsDropdownProps
        {
            public UIContext context;

            public VisualChannelOptions channel;
            public ChatTarget target;

            [IgnoreComparison]
            public Action<VisualChannelOptions, ChatTarget> onSelection;
            [IgnoreComparison]
            public Action<bool> onOpen;
        }

        [RishValueType]
        public struct ChannelsDropdownState
        {
            public RishList<ChatTarget> targets;
        }
    }
}