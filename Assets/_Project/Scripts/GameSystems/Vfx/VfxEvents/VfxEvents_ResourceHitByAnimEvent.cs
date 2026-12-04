using BitCraft.Spacetime;

namespace BitCraft.VFX
{
    public static partial class VfxEvents
    {
        public struct ResourceHitByAnimEventKey
        {
            public ulong ResourceEntityId;
            public string AnimEventName;
        }

        public static readonly SubscriptionDictionary<ResourceHitByAnimEventKey, Player> OnResourceHitByAnimationEvent = new();

        private static void RaiseResourceHitByAnimEvent(ulong playerEntityId, string animEvent)
        {
            var layer = PlayerActionType.Extract.GetLayer();
            var state = PlayerActionState.GetLayer(playerEntityId, layer);

            if (state == null)
                return;

            if (state.ActionType != PlayerActionType.Extract)
                return;

            if (!state.Target.HasValue)
                return;

            var vem = MainSceneController.Shared.VisibleEntityManager;
            if (!vem.Players.TryGetValue(playerEntityId, out var player))
                return;

            var key = new ResourceHitByAnimEventKey
            {
                AnimEventName = animEvent,
                ResourceEntityId = state.Target.Value
            };

            OnResourceHitByAnimationEvent.RaiseEvent(key, player);
        }
    }
}