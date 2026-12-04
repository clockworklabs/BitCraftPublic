using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using Sappy;


namespace BitCraft.UI.Randy
{
    public partial class TradeModal : RishElement<TradeModalProps, TradeModalState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.TradeSessionState.OnUpdate += TradeSessionState_OnUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.TradeSessionState.OnUpdate -= TradeSessionState_OnUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            UIState.OpenDependency(ModalType.Inventory, Props.tradeSessionId);

            SetState(TradeSessionState.Get(Props.tradeSessionId));
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => Modal.Create(
            guid: Props.tradeSessionId,
            name: "trade",
            size: Modal.Size.MD,
            open: true,
            title: "Trade Offer",
            subtitle: I18N.DontLocalize(State.remotePlayerName),
            positioningKey: "TradeSession",
            content: VStack.Create(
                gap: 3,
                children: new Children
                {
                    TradeOffer.Create(
                        tradeSessionId: Props.tradeSessionId,
                        playerName: State.remotePlayerName,
                        isInitiator: !State.isLocalPlayerInitiator),
                    HStack.Create(
                        className: "align-items-center",
                        gap: 3,
                        children: new Children
                        {
                            RTL.Create(
                                className: "flex-grow-1",
                                details: RTLDetails.VerySimple()),
                            Icon.Create(
                                size: 3,
                                symbol: BasicIcons.ArrowUp),
                            Icon.Create(
                                size: 3,
                                symbol: BasicIcons.ArrowDown),
                            RTL.Create(
                                className: "flex-grow-1",
                                details: RTLDetails.VerySimple())
                        }),
                    TradeOffer.Create(
                        tradeSessionId: Props.tradeSessionId,
                        isInitiator: State.isLocalPlayerInitiator),
                    LargeButton.Create(
                        icon: State.hasLocalPlayerLockedOffer ? BasicIcons.Lock : BasicIcons.Unlocked,
                        label: State.hasLocalPlayerLockedOffer ? "Unlock" : "Trade",
                        action: Sappy.OnLockAndUnlockButtonClicked)
                }),
            overlay: State.status == TradeSessionStatus.SessionResolved
                ? new ModalOverlay
                {
                    border = RTLDetails.Complex(),
                    content = VStack.Create(
                        gap: 3,
                        className: new ClassName
                        {
                            "trade-cancelled-overlay",
                            "text-center"
                        },
                        children: new Children
                        {
                            H4.Create(text: "Trade Canceled"),
                            P.Create(text: State.resolutionMessage),
                            SmallButton.Create(label: "Close Window", action: Sappy.OnCloseModalButtonClicked)
                        })
                }
                : Element.Null,
            closeAction: Sappy.OnModalClosed);

        private void TradeSessionState_OnUpdate(EventContext dbEvent, TradeSessionState oldValue, TradeSessionState newValue)
        {
            if (newValue.EntityId == Props.tradeSessionId)
            {
                SetState(newValue);
            }
        }

        private void SetState(TradeSessionState tradeSessionState)
        {
            var isLocalPlayerInitiator = tradeSessionState.InitiatorEntityId == Player.LocalEntityId;
            var remotePlayerState = PlayerState.Get(isLocalPlayerInitiator ? tradeSessionState.AcceptorEntityId : tradeSessionState.InitiatorEntityId);

            SetRemotePlayerName(remotePlayerState?.CensoredUsername ?? State.remotePlayerName);
            SetIsLocalPlayerInitiator(isLocalPlayerInitiator);
            SetStatus(tradeSessionState.Status);
            SetResolutionMessage(tradeSessionState.ResolutionMessage switch
            {
                "Too far" => "The other player is too far away to trade.",
                "Trade canceled" => "The other player has canceled the trade offer.",
                "Trade declined" => "The other player has declined to trade.",
                "Trade timed out" => "Trade session has timed out.",
                string msg => msg
            });
        }

        [SapTarget]
        private void OnModalClosed()
        {
            if (State.status != TradeSessionStatus.SessionResolved)
            {
                RequestManager.Shared.PlayerDeclineTrade(Props.tradeSessionId);
            }

            UIState.CloseInterior(Props.tradeSessionId);
        }

        [SapTarget]
        private void OnLockAndUnlockButtonClicked()
        {
            RequestManager.Shared.PlayerAcceptTrade(Props.tradeSessionId);
        }

        [SapTarget]
        private void OnCloseModalButtonClicked()
        {
            UIState.CloseInterior(Props.tradeSessionId);
        }
    }

    [RishValueType]
    public struct TradeModalProps
    {
        public ulong tradeSessionId;
    }

    [RishValueType]
    public struct TradeModalState
    {
        public RishString remotePlayerName;
        public bool isLocalPlayerInitiator;
        public TradeSessionStatus status;
        public RishString resolutionMessage;

        public bool hasLocalPlayerLockedOffer =>
            isLocalPlayerInitiator && status == TradeSessionStatus.InitiatorAccepted ||
            !isLocalPlayerInitiator && status == TradeSessionStatus.AcceptorAccepted;
    }
}