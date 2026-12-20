using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using Unity.Entities.UniversalDelegates;


namespace BitCraft.UI.Randy
{
    public partial class TradeOffer : RishElement<TradeOfferProps, TradeOfferState>, IMountingListener, IPropsListener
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

        protected override Element Render()
        {
            var headerText = Props.playerName.IsEmpty ? "Your Offer" : $"{{0}}'s Offer|~{I18N.DontLocalize(Props.playerName)}";
            var tradePockets = new Children();

            for (var i = 0; i < 6; i++)
            {
                tradePockets.Add(TradePocket.Create(
                    tradeSessionId: Props.tradeSessionId,
                    ownerId: State.playerId,
                    index: i,
                    isLocked: State.isLocked,
                    isCargo: false));
            }
            tradePockets.Add(TradePocket.Create(
                    tradeSessionId: Props.tradeSessionId,
                    ownerId: State.playerId,
                    index: 6,
                    isLocked: State.isLocked,
                    isCargo: true));

            return VStack.Create(
                gap: 2,
                className: new ClassName { "w-100" },
                children: new Children
                {
                    SimpleContainer.Create(
                        className: "p-2",
                        context: UIContext.Modal,
                        color: State.isLocked ? SimpleContainer.Color.Green : SimpleContainer.Color.Default,
                        content: HStack.Create(
                            gap: 2,
                            className: new ClassName {
                                "trade-offer-heading",
                                "align-items-center"
                            },
                            children: new Children
                            {
                                H5.Create(
                                    className: new ClassName
                                    {
                                        "flex-grow-1",
                                        State.isLocked ? "text-green" : "tint-azure--8"
                                    },
                                    text: headerText),
                                State.isLocked
                                    ? SmallBadge.Sufficient
                                    : Element.Null
                            })),
                    HStack.Create(className: "align-items-center", gap: 1, children: tradePockets)
                });
        }

        private void TradeSessionState_OnUpdate(EventContext dbEvent, TradeSessionState oldValue, TradeSessionState newValue)
        {
            if (newValue.EntityId == Props.tradeSessionId)
            {
                SetState(newValue);
            }
        }

        private void SetState(TradeSessionState tradeSessionState)
        {
            SetPlayerId(Props.isInitiator ? tradeSessionState.InitiatorEntityId : tradeSessionState.AcceptorEntityId);
            SetIsLocked(Props.isInitiator && tradeSessionState.Status == TradeSessionStatus.InitiatorAccepted || !Props.isInitiator && tradeSessionState.Status == TradeSessionStatus.AcceptorAccepted);
        }
    }

    [RishValueType]
    public struct TradeOfferProps
    {
        public ulong tradeSessionId;
        public RishString playerName;
        public bool isInitiator;
    }

    [RishValueType]
    public struct TradeOfferState
    {
        public ulong playerId;
        public bool isLocked;
    }
}