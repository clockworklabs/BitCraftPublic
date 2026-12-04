using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace BitCraft.VFX
{
    public static partial class VfxEvents
    {
        public enum TeleportEventType
        {
            ChannelStart,
            ChannelEnd,
            Arrive,
            Cancel,
        }

        public static readonly SubscriptionDictionary<ulong, TeleportEventType> OnTeleportEvent = new();

        public static void RaiseTeleportStartEvent(ulong entityId)
        {
            OnTeleportEvent.RaiseEvent(entityId, TeleportEventType.ChannelStart);
        }

        public static void RaiseTeleportEndEvent(ulong entityId)
        {
            OnTeleportEvent.RaiseEvent(entityId, TeleportEventType.ChannelEnd);
        }

        public static void RaiseTeleportArriveEvent(ulong entityId)
        {
            OnTeleportEvent.RaiseEvent(entityId, TeleportEventType.Arrive);
        }
        
        public static void RaiseTeleportCancelEvent(ulong entityId)
        {
            OnTeleportEvent.RaiseEvent(entityId, TeleportEventType.Cancel);
        }
    }
}