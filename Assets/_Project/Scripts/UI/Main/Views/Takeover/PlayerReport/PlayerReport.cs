using RishUI;
using RishUI.MemoryManagement;
using ChatMessageState = BitCraft.Spacetime.ChatMessageState;
using PlayerUsernameState = BitCraft.Spacetime.PlayerUsernameState;

namespace BitCraft.UI.Randy
{
    public partial class PlayerReport : RishElement<PlayerReportContentProps, PlayerReportContentState>, IPropsListener
    {
        private static DropdownOption[] ReasonOptions { get; } =
        {
            "Macroing/Use of Bots",
            "Encouraging Rule Breaking",
            "Exploiting a Bug",
            "Impersonating Staff",
            "Offensive Language",
            "Offensive Display Name",
            "Disruptive Behavior",
            "Scamming",
            "Break Real-World Laws",
            "Real Life Threats",
            "Asking or Sharing Contact Information",
            "Selling Account Services",
            "Promotion",
            "Solicitation",
            "Real World Trading",
            "Player Run Games of Chance"
        };

        void IPropsListener.PropsDidChange()
        {
            switch (Props.reportContextTypeCode)
            {
                case ReportContextTypeCode.TargetedMessage:
                    {
                        if (Global.ChatMessageState.TryGet(Props.entityId, out var targetedMessage))
                        {
                            SetPlayerUsername(targetedMessage.CensoredUsername);
                        }
                        else if (Global.DirectMessageState.TryGet(Props.entityId, out var directMessage))
                        {
                            SetPlayerUsername(directMessage.CensoredUsername);
                        }
                        break;
                    }
                case ReportContextTypeCode.ChatMessage:
                    {
                        if (ChatMessageState.TryGet(Props.entityId, out var chatMessage))
                        {
                            SetPlayerUsername(chatMessage.CensoredUsername);
                        }

                        break;
                    }
                default:
                case ReportContextTypeCode.Player:
                    {
                        SetPlayerUsername(PlayerUsernameState.Get(Props.entityId)?.CensoredUsername);
                        break;
                    }
            }
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => VStack.Create(
            gap: 4,
            children: new Children
            {
                Props.reportContextTypeCode is  ReportContextTypeCode.Player or ReportContextTypeCode.TargetedMessage or ReportContextTypeCode.ChatMessage
                    ? VStack.Create(
                        gap: 3,
                        children: new Children
                        {
                            H5.Create(text: "Player Name"),
                            P.Create(className: "alpha-70", text: State.playerUsername, skipI18N: true)
                        })
                    : Element.Null,
                Props.reportContextTypeCode is not ReportContextTypeCode.Player && !Props.message.IsEmpty
                    ? VStack.Create(
                        gap: 3,
                        children: new Children
                        {
                            H5.Create(text: $"Reported {{0}}|~{StringUtils.SplitAtCapitals(Props.reportContextTypeCode.ToString())}"),
                            P.Create(className: "alpha-70", text: Props.message, enableRichText: true, skipI18N: true)
                        })
                    : Element.Null,
                RTL.Create(size: RTL.Size.S600, details: 4),
                Props.reportContextTypeCode is ReportContextTypeCode.Player or ReportContextTypeCode.TargetedMessage or ReportContextTypeCode.ChatMessage
                    ? HStack.Create(
                        className: "align-items-center",
                        gap: 3,
                        children: new Children
                        {
                            P.Create(text: "Reason"),
                            FlexibleRTL.Create(className: "flex-grow-1"),
                            Dropdown.Create(
                                className: "player-report-dropdown",
                                index: State.reasonIndex,
                                placeholder: "-- Select --",
                                options: ReasonOptions,
                                action: SetReasonIndex)
                        })
                    : Element.Null,
                TextInput.Create(
                    className: "player-report-additional",
                    value: State.additionalDescription,
                    maxLength: 1000,
                    displayValue: "Additional Details (Optional)",
                    displayValueIsPlaceholder: true,
                    onChange: SetAdditionalDescription),
                Props.reportContextTypeCode is  ReportContextTypeCode.Player or ReportContextTypeCode.TargetedMessage or ReportContextTypeCode.ChatMessage
                    ? HStack.Create(
                        className: "align-items-center",
                        gap: 3,
                        children: new Children
                        {
                            P.Create(text: "Mute Player"),
                            FlexibleRTL.Create(className: "flex-grow-1"),
                            Toggle.Create(on: State.mute, action: SetMute)
                        })
                    : Element.Null,
                HStack.Create(
                    className: "justify-content-center",
                    gap: 1,
                    children: new Children
                    {
                        SmallButton.Create(
                            className: "flex-basis-50",
                            label: "Report",
                            disabled: State.reasonIndex < 0,
                            action: Report),
                        SmallButton.Create(
                            className: "flex-basis-50",
                            label: "Cancel",
                            type: SmallButton.Type.Secondary,
                            action: Cancel)
                    })
            });

        private void Report()
        {
            ulong reportedPlayerEntityId = 0;
            switch (Props.reportContextTypeCode)
            {
                default:
                case ReportContextTypeCode.Player:
                    {
                        RequestManager.Shared.ReportPlayer(Props.entityId, ReasonOptions[State.reasonIndex].label, State.additionalDescription);
                        reportedPlayerEntityId = Props.entityId;
                        break;
                    }
                case ReportContextTypeCode.TargetedMessage:
                    {
                        RequestManager.Shared.ReportTargetedChatMessage(Props.entityId, ReasonOptions[State.reasonIndex].label, State.additionalDescription);
                        if (ChatMessageState.TryGet(Props.entityId, out var chatMessage))
                        {
                            reportedPlayerEntityId = chatMessage.OwnerEntityId;
                        }

                        break;
                    }
                case ReportContextTypeCode.ChatMessage:
                    {
                        RequestManager.Shared.ReportChatMessage(Props.entityId, ReasonOptions[State.reasonIndex].label, State.additionalDescription);
                        if (ChatMessageState.TryGet(Props.entityId, out var chatMessage))
                        {
                            reportedPlayerEntityId = chatMessage.OwnerEntityId;
                        }
                        break;
                    }
                case ReportContextTypeCode.BuildingName:
                case ReportContextTypeCode.ClaimName:
                case ReportContextTypeCode.EmpireName:
                case ReportContextTypeCode.EmpireRankName:
                case ReportContextTypeCode.SignText:
                    {
                        RequestManager.Shared.ReportEntity(Props.entityId, StringUtils.SplitAtCapitals(Props.reportContextTypeCode.ToString()), State.additionalDescription);
                        break;
                    }
            }

            if (State.mute && reportedPlayerEntityId != 0)
            {
                BlockedPlayers.Block(reportedPlayerEntityId);
            }
            Cancel();
        }

        private void Cancel() => GetFirstAncestorOfType<TakeoverAlert>()?.Dequeue();

        private void SetAdditionalDescription(string v) => SetAdditionalDescription((RishString)v);

        public struct Takeover
        {
            public ulong entityId;
            public RishString message;
            public ReportContextTypeCode reportContextTypeCode;

            [RequiresManagedContext]
            public static implicit operator BitCraft.UI.Randy.Takeover(Takeover data) => new()
            {
                title = $"Report {{0}}|~{StringUtils.SplitAtCapitals(data.reportContextTypeCode.ToString())}",
                content = Create(entityId: data.entityId, message: data.message, reportContextTypeCode: data.reportContextTypeCode),
                showCancel = false
            };
        }
    }

    [RishValueType]
    public struct PlayerReportContentProps
    {
        public ulong entityId;
        public RishString message;
        public ReportContextTypeCode reportContextTypeCode;
    }

    [RishValueType]
    public struct PlayerReportContentState
    {
        public RishString playerUsername;
        public int reasonIndex;
        public RishString additionalDescription;
        public bool mute;
    }

    public enum ReportContextTypeCode
    {
        Player = 1,
        ChatMessage = 2,
        TargetedMessage = 3,
        BuildingName = 4,
        ClaimName = 5,
        EmpireName = 6,
        EmpireRankName = 7,
        SignText = 8,
    }
}