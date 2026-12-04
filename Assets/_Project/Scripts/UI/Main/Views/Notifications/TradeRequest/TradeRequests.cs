using BitCraft.Spacetime;
using RishUI;
using System.Linq;

namespace BitCraft.UI.Randy
{
    public partial class TradeRequests : RishElement<NoProps, TradeRequestsState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.TradeSessionState.OnInsert += OnTradeSessionInsert;
            SpacetimeService.conn.Db.TradeSessionState.OnUpdate += OnTradeSessionUpdate;
            SpacetimeService.conn.Db.TradeSessionState.OnDelete += OnTradeSessionDelete;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.TradeSessionState.OnInsert -= OnTradeSessionInsert;
            SpacetimeService.conn.Db.TradeSessionState.OnUpdate -= OnTradeSessionUpdate;
            SpacetimeService.conn.Db.TradeSessionState.OnDelete -= OnTradeSessionDelete;
        }

        protected override Element Render()
        {
            if (State.sessionEntityId == 0)
            {
                return Element.Null;
            }

            return TradeRequest.Create(key: State.sessionEntityId, new TradeRequestProps
            {
                entityId = State.sessionEntityId
            });
        }

        private void OnTradeSessionInsert(EventContext dbEvent, TradeSessionState insertedValue)
        {
            if (State.sessionEntityId != 0 || insertedValue.Status != TradeSessionStatus.SessionOffered || insertedValue.AcceptorEntityId != Player.LocalEntityId)
            {
                return;
            }

            // Ignore trade from blocked players
            if (SpacetimeService.global.Db.BlockedPlayerState.OwnerBlockedEntityId.Filter((Player.LocalEntityId, insertedValue.InitiatorEntityId)).FirstOrDefault() != null)
            {
                // Note: we need to decline instantly otherwise it will leave the player in a trading nexus where he won't be able to initiate a new trade.
                // This situation can only happen in the trade initiator is using a modified client to bypass the muted check.
                RequestManager.Shared.PlayerDeclineTradeSession(insertedValue.EntityId);
                return;
            }
            SetSessionEntityId(insertedValue.EntityId);
        }

        private void OnTradeSessionUpdate(EventContext dbEvent, TradeSessionState oldValue, TradeSessionState newValue)
        {
            if (newValue.EntityId != State.sessionEntityId || newValue.Status == TradeSessionStatus.SessionOffered)
            {
                return;
            }

            SetSessionEntityId(0);
        }

        private void OnTradeSessionDelete(EventContext dbEvent, TradeSessionState deletedValue)
        {
            if (deletedValue.EntityId != State.sessionEntityId)
            {
                return;
            }

            SetSessionEntityId(0);
        }
    }

    [RishValueType]
    public struct TradeRequestsState
    {
        public ulong sessionEntityId;
    }
}