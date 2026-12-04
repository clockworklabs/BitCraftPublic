using System;

namespace BitCraft.UI.Randy
{
    public enum UIEventType
    {
        MapOpen,
        MapClose,
        SetWaypoint,
        RemoveWaypoint,
        PlayerMoveOnMap,
        TeleportRequest,
        TeleportAccept,
        BlueprintPlacementAccept,
        BlueprintPlacementReject,
        CraftComplete,
        BuildComplete,
        DefaultContextAction,
    }

    public static class UIEvents
    {
        public static event Action<UIEventType> OnUIEvent;

        public static void RaiseEvent(UIEventType eventType)
        {
            OnUIEvent?.Invoke(eventType);
        }
    }
}