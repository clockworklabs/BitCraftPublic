using BitCraft.Spacetime;
using System;
using BitCraft;
using BitCraft.UI.Randy;
using RishUI.MemoryManagement;
using SpacetimeDB;

public abstract class TransactionHandler<RequestType>
{
    public abstract void Subscribe();

    public virtual void React(ReducerEventContext ev, ulong actorId, RequestType args) { }

    public virtual void Cancel(ReducerEventContext ev, ulong actorId, RequestType args)
    {
        OnTransactionError(actorId, ev);
    }

    public void Handle(ReducerEventContext ev, RequestType args)
    {
        GeneralTransactionHandler.ResyncTimeOnInvalidTimestamp(ev);

        var actorId = UserState.GetPlayerEntityId(ev);
        if (ev.Event.Status is Status.Committed)
        {
            React(ev, actorId, args);
            return;
        }

        if (ev.Event.Status is Status.Failed(var err))
        {
            Cancel(ev, actorId, args);
            return;
        }
    }

    public static void OnTransactionError(ulong actorId, ReducerEventContext ev, bool silent = false)
    {
        switch (ev.Event.Status)
        {
            case Status.Failed(var reason):
                GeneralTransactionHandler.OnTransactionError(actorId, ev.Event.Reducer.GetType(), reason, silent);
                break;
            case Status.OutOfEnergy(_):
                GeneralTransactionHandler.OnTransactionError(actorId, ev.Event.Reducer.GetType(), "out of energy", silent);
                break;
        }
    }
}

public static class GeneralTransactionHandler
{
    public delegate void String2Delegate(string title, string description);

    public static event String2Delegate OnTransactionErrorEvent;

    // Error returned by ensure_signed_in when the reducer was called from a
    // connection that is no longer the identity's newest one
    private const string StaleConnectionError = "Stale connection";
    private static bool _staleConnectionHandled;

    public static void OnConnect(DbConnection regionConnection)
    {
        _staleConnectionHandled = false;
        regionConnection.OnUnhandledReducerError += RegionConnection_OnUnhandledReducerError;
        regionConnection.Db.PlayerTeleportEvent.OnInsert += PlayerTeleportEvent_OnInsert;
        regionConnection.Db.PlayerDeathEvent.OnInsert += PlayerDeathEvent_OnInsert;
        regionConnection.Db.DeployableDisembarkEvent.OnInsert += DeployableDisembarkEvent_OnInsert;
        regionConnection.Db.DeployableMountEvent.OnInsert += DeployableMountEvent_OnInsert;

        Type transactionHandlerType = typeof(TransactionHandler<>);
        var args = new object[0];
        //Find declared handlers and subscribe them to events
        foreach (var type in ReflectionUtil.EnumerateAssemblyTypes(typeof(GeneralTransactionHandler).Assembly))
        {
            if (type.IsInterface || type.IsAbstract || type.IsGenericTypeDefinition || !type.IsClass) //Only classes
            {
                continue;
            }

            var parentType = type.BaseType;
            if (!parentType.IsGenericType || parentType.IsGenericTypeDefinition || parentType.GetGenericTypeDefinition() != transactionHandlerType) //Ensure type can be added to list
            {
                continue;
            }

            var ctor = type.GetConstructor(Type.EmptyTypes);
            if (ctor == null || !ctor.IsPublic) //Ensure type can be constructed
            {
                continue;
            }

            var instance = Activator.CreateInstance(type);
            if (instance == null) //Failed to create an instance for whatever reason
            {
                UnityEngine.Debug.LogError($"Failed to create instance of {type}");
                continue;
            }

            var sub = type.GetMethod(nameof(TransactionHandler<object>.Subscribe), Type.EmptyTypes);
            if (sub == null)
            {
                UnityEngine.Debug.LogError($"Type {type} doesn't have a public Subscribe method");
                continue;
            }

            sub.Invoke(instance, args);
        }
    }

    private static void PlayerTeleportEvent_OnInsert(EventContext _, PlayerTeleportEvent teleportEvent)
    {
        var localMobileState = MobileEntityState.Get(Player.LocalEntityId);
        var currentDimension = Dimensions.CurrentDimension;
        if (!Dimensions.IsChangingDimensions && localMobileState != null && currentDimension != null &&
            localMobileState.Dimension != currentDimension.DimensionId)
        {
            LocalPlayerAction.BlockMovement = true;
            LocalPlayerAction.ClearPath();
            GameInitializer.Shared.LoadWorldResources(0.5f);
            Dimensions.StartDimensionChange();
            return;
        }

        if (Player.IsLocal(teleportEvent.ActorId))
        {
            return;
        }

        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Players.TryGetValue(teleportEvent.ActorId, out var player))
        {
            player.OnTeleportEnded(true);
        }
    }

    private static void PlayerDeathEvent_OnInsert(EventContext _, PlayerDeathEvent deathEvent)
    {
        if (Player.IsLocal(deathEvent.PlayerEntityId))
        {
            return;
        }

        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Players.TryGetValue(deathEvent.PlayerEntityId, out var player))
        {
            player.StopMove(false, false, false);
            player.Deployable?.Disembark(player);
            player.Animator.PlayActionAnimation(AnimatedPlayerAction.Death, PlayerActionLayer.Base);
        }
    }

    private static void DeployableDisembarkEvent_OnInsert(EventContext _, DeployableDisembarkEvent disembarkEvent)
    {
        if (Player.IsLocal(disembarkEvent.ActorId))
        {
            return;
        }

        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Deployables.TryGetValue(disembarkEvent.DeployableEntityId, out var deployable))
        {
            deployable.DisembarkAll();
            deployable.RefreshPosition();
        }
    }

    private static void DeployableMountEvent_OnInsert(EventContext _, DeployableMountEvent mountEvent)
    {
        if (Player.IsLocal(mountEvent.ActorId))
        {
            return;
        }

        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Players.TryGetValue(mountEvent.ActorId, out var player) &&
            vem.Deployables.TryGetValue(mountEvent.DeployableEntityId, out var deployable) &&
            MountingState.TryGet(player.EntityId, out var mountingState))
        {
            deployable.Board(player, mountingState.DeployableSlot);
            player.RefreshPosition();
        }
    }

    public static void OnConnect(BitCraft.Global.DbConnection globalConnection)
    {
        globalConnection.OnUnhandledReducerError += GlobalConnection_OnUnhandledReducerError;
    }

    private static void RegionConnection_OnUnhandledReducerError(ReducerEventContext reducerEventContext, Exception exception)
    {
        if (reducerEventContext == null) //HACK: currently called for reducer signature mismatch
        {
            if (exception.Message.Contains("invalid arguments for reducer"))
            {
                Log.Error(exception);
                OnTransactionError(GameInitializer.LocalEntityId, null, "Failed to process server message. You may need to update your client");
            }
            else
            {
                OnTransactionError(GameInitializer.LocalEntityId, null, exception.Message);
            }
        }
        else
        {
            ResyncTimeOnInvalidTimestamp(reducerEventContext);

            var actorId = UserState.GetPlayerEntityId(reducerEventContext.Event.CallerIdentity);
            OnTransactionError(actorId, reducerEventContext.Event.Reducer.GetType(), exception.Message);
        }
    }

    internal static void ResyncTimeOnInvalidTimestamp(ReducerEventContext ev)
    {
        // Run before cancellation/notification handling, which may skip silent errors.
        if (ev.Event.CallerIdentity == SpacetimeService.conn.Identity &&
            ev.Event.Status is Status.Failed(var message) &&
            message.Contains("Invalid timestamp"))
        {
            ServerTime.ResyncTime();
        }
    }

    private static void GlobalConnection_OnUnhandledReducerError(BitCraft.Global.ReducerEventContext reducerEventContext, Exception exception)
    {
        if (string.IsNullOrEmpty(exception.Message) || exception.Message.StartsWith('~'))
        {
            return;
        }

        if (HandleStaleConnection(exception.Message))
        {
            return;
        }

        UIState.ShowBannerNotification(exception.Message, NotificationSeverity.ReducerError);
        OnTransactionErrorEvent?.Invoke($"Reducer {{0}}|~{reducerEventContext.Event.Reducer.GetType()}", exception.Message);
    }

    private static bool HandleStaleConnection(string message)
    {
        if (message == null || !message.Contains(StaleConnectionError))
        {
            return false;
        }

        if (_staleConnectionHandled)
        {
            return true;
        }
        _staleConnectionHandled = true;

        //Immediately disconnect from server
        SpacetimeService.conn.Disconnect();

        using (ManagedContext.New())
        {
            UIState.ShowTakeover(new SimpleTakeover
            {
                title = "Logged in elsewhere",
                message = "Your account signed in from another location, so this session was closed.",
                showCancel = false,
                submitText = "Logout",
                submitAction = GameInitializer.Shared.DisconnectToTitleScreen
            });
        }
        return true;
    }

    public static void OnTransactionError(ulong actorId, Type reducerType, string message, bool silent = false)
    {
        Log.Info($"[notification] TransactionHandler.OnTransactionError(): {actorId} {Player.IsLocal(actorId)} , {message} {reducerType}");

        // Local player default cancellation
        if (actorId == GameInitializer.LocalEntityId)
        {
            if (HandleStaleConnection(message))
            {
                return;
            }

            // We might receive an error on a non-queued reducer, in which case it shouldn't stop the currently queued reducer
            if (reducerType == RequestManager.Shared.GetData(PlayerActionLayer.Base).OngoingReducerType)
            {
                RequestManager.Shared.InterruptLocalAction(PlayerActionLayer.Base);
            }

            if (reducerType == RequestManager.Shared.GetData(PlayerActionLayer.UpperBody).OngoingReducerType)
            {
                RequestManager.Shared.InterruptLocalAction(PlayerActionLayer.UpperBody);
            }

            if (!silent && !string.IsNullOrEmpty(message) && !message.StartsWith('~'))
            {
                UIState.ShowBannerNotification(message, NotificationSeverity.ReducerError);
                OnTransactionErrorEvent?.Invoke($"Reducer {{0}}|~{reducerType}", message);
            }

            LocalPlayerAction.BlockMovement = false;
        }
    }
}