using System.Collections;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using BitCraft.Spacetime;
using System;
using ChatMessage = BitCraft.Spacetime.PlayerChatPostMessageRequest;
using PocketKey = BitCraft.Spacetime.PocketKey;
using BitCraft;
using BitCraft.UI.Randy;
using RishUI.MemoryManagement;
using SpacetimeDB;
using ActionBarState = BitCraft.Spacetime.ActionBarState;
using Global = BitCraft.Global;
using BitCraft.Internationalization;

public class RequestManager
{
    public class LayerQueueData
    {
        public Coroutine ProcessCoroutine;
        public Type OngoingReducerType;
        public Queue<QueuedReducerCall> QueuedCalls = new Queue<QueuedReducerCall>();
    }

    private readonly LayerQueueData _baseLayerData = new();
    private readonly LayerQueueData _upperLayerData = new();

    public LayerQueueData GetData(PlayerActionLayer layer) =>
        layer == PlayerActionLayer.Base ? _baseLayerData : _upperLayerData;

    private static RequestManager _shared;

    public static RequestManager Shared
    {
        get
        {
            if (_shared == null)
            {
                _shared = new RequestManager();
            }

            if (_shared._player == null && Player.Local != null)
            {
                _shared._player = Player.Local;
            }

            return _shared;
        }
    }

    private Player _player;

    public class QueuedReducerCall
    {
        public PlayerActionType Type;
        public Action Call;
        public float EndTimeStamp;
        public ulong Target;
        public Type ReducerType; // for error handling
        public Action Resume; // Action to resume
    }

    private sealed class CraftCompletionCall : QueuedReducerCall
    {
        public ulong? StartTimestamp;
        public ulong FinishTimestamp;
    }

    // List of actions to resume after a reconnect
    private readonly List<Action> _resumeAfterReconnect = new();

    public void RememberActionsForReconnect()
    {
        _resumeAfterReconnect.Clear();
        foreach (var data in new[] { _baseLayerData, _upperLayerData })
        {
            var resume = data.QueuedCalls.LastOrDefault(call => call.Resume != null)?.Resume;
            if (resume != null)
            {
                _resumeAfterReconnect.Add(resume);
            }
        }

        CancelQueue(PlayerActionLayer.Base);
        CancelQueue(PlayerActionLayer.UpperBody);
    }

    public void ForgetActionsForReconnect()
    {
        _resumeAfterReconnect.Clear();
    }

    public void ResumeActionsAfterReconnect()
    {
        if (_resumeAfterReconnect.Count == 0)
        {
            return;
        }

        var actions = new List<Action>(_resumeAfterReconnect);
        _resumeAfterReconnect.Clear();
        foreach (var action in actions)
        {
            action();
        }
    }

    private RequestManager()
    {
        SpacetimeService.OnConnect += OnConnect;
    }

    private void OnConnect(DbConnection connection, Identity identity, string arg3)
    {
        SpacetimeService.conn.Db.PlayerActionState.OnUpdate += PlayerActionState_OnUpdate;
        SpacetimeService.conn.Db.HealthState.OnUpdate += HealthState_OnUpdate;
        connection.Reducers.OnCraftInitiateStart += (context, _) => HandleCraftStartEnergyFailure(context);
        connection.Reducers.OnCraftContinueStart += (context, _) => HandleCraftStartEnergyFailure(context);
        SpacetimeService.OnConnect -= OnConnect;
    }

    private static void HandleCraftStartEnergyFailure(ReducerEventContext context)
    {
        if (context.Event.Status is Status.OutOfEnergy)
        {
            GeneralTransactionHandler.OnTransactionError(UserState.GetPlayerEntityId(context), context.Event.Reducer.GetType(), "out of energy");
        }
    }

    private void HealthState_OnUpdate(EventContext dbEvent, HealthState oldValue, HealthState newValue)
    {
        if (newValue.EntityId != Player.LocalEntityId || newValue.Health > 0)
        {
            return;
        }
        CancelQueue(PlayerActionLayer.Base);
        CancelQueue(PlayerActionLayer.UpperBody);
    }

    private void PlayerActionState_OnUpdate(EventContext dbEvent, PlayerActionState oldValue, PlayerActionState newValue)
    {
        if (newValue.EntityId != Player.LocalEntityId) return;

        if (newValue.LastActionResult != PlayerActionResult.Success)
        {
            if (!newValue.ClientCancel)
            {
                // A cancel also means cancelling the whole queue
                InterruptLocalAction(newValue.Layer);
            }
            return;
        }

        // Use the duration confirmed by the server for this swing. Buffs can change before the start is processed.
        var data = GetData(newValue.Layer);
        if (newValue.ActionType == PlayerActionType.Craft && !newValue.WasConsumed &&
            data.QueuedCalls.TryPeek(out var nextRequest) && nextRequest is CraftCompletionCall craft && craft.StartTimestamp == newValue.StartTime &&
            dbEvent.Event is Event<Reducer>.Reducer reducerEvent && reducerEvent.ReducerEvent.Reducer.GetType() == data.OngoingReducerType)
        {
            craft.StartTimestamp = null;
            craft.FinishTimestamp = newValue.StartTime + newValue.Duration;
            craft.EndTimeStamp = Time.time + Mathf.Max(0f, ((long)craft.FinishTimestamp - ServerTime.CurrentTime) / 1000f);
        }
    }

    public void CancelQueue(PlayerActionLayer layer)
    {
        var data = GetData(layer);
        if (data.ProcessCoroutine != null)
        {
            SharedGameObject.Instance.StopCoroutine(data.ProcessCoroutine);
            data.ProcessCoroutine = null;
        }

        data.QueuedCalls.Clear();
    }

    public bool IsQueued(PlayerActionType reducerType)
    {
        var data = GetData(reducerType.GetLayer());
        if (data.QueuedCalls.Count == 0)
        {
            return false;
        }

        return data.QueuedCalls.Peek().Type == reducerType;
    }

    // The only requests that should be queued are the following:
    // - The request interrupts the player movement
    // - The request has a duration
    // - The request can trigger a player movement before taking place
    public void ProcessPlayerQueueRequest(PlayerActionLayer layer,
        QueuedReducerCall startRequest, QueuedReducerCall endRequest = null)
    {
        if (GameInitializer.Shared.IsReconnecting) return;
        var data = GetData(layer);
        var a = endRequest != null ? endRequest : startRequest;
        var b = data.QueuedCalls.Count >= 1 ? data.QueuedCalls.TakeLast(1).Last() : null;

        if (a != null && b != null)
        {
            if (a.Type == b.Type && a.Target == b.Target)
            {
                // Already queued, let's ignore this command.
                return;
            }
            else
            {
                // Different action or target, we start anew.
                PlayerCancel();
            }
        }

        data.QueuedCalls.Enqueue(startRequest);
        if (endRequest != null)
        {
            data.QueuedCalls.Enqueue(endRequest);
        }

        if (data.ProcessCoroutine != null)
        {
            return;
        }

        data.ProcessCoroutine = SharedGameObject.Instance.StartCoroutine(ProcessAllInPlayerQueue(layer));
    }

    private IEnumerator ProcessAllInPlayerQueue(PlayerActionLayer layer)
    {
        var data = GetData(layer);
        while (data.QueuedCalls.Count > 0)
        {
            // Wait for next request if set on a time stamp
            var request = data.QueuedCalls.Peek();
            while (request.EndTimeStamp > Time.time)
            {
                yield return null;
                if (data.QueuedCalls.Count > 0)
                {
                    // Still ongoing, or it is no longer the request we're waiting after.
                    request = data.QueuedCalls.Peek();
                }
                else
                {
                    // Ongoing request was cancelled.
                    data.ProcessCoroutine = null;
                    yield break;
                }
            }

            if (SpacetimeService.conn == null || !SpacetimeService.conn.IsActive)
            {
                // The connection was terminated (logout or reconnect) while requests were still queued.
                // Clear the queue.
                data.QueuedCalls.Clear();
                break;
            }

            // Get next request
            request = data.QueuedCalls.Dequeue();

            // This should only be set if this reducer is animated or takes time to perform.
            // We will only cancel the current animation/queue if an error comes from the matching reducer.
            // (ex: error on eating food won't interrupt the ongoing resource extraction reducers, but a lack of stamina will)
            data.OngoingReducerType = request.ReducerType;

            // Send the request to the server
            request.Call();
        }

        data.ProcessCoroutine = null;
    }

    private static (ulong serverStartTimestamp, ulong serverEndTimestamp, float clientEndTimestamp) GetRequestTiming(ulong? providedStartTimestamp, float delaySeconds)
    {
        var currentTime = ServerTime.CurrentTime;
        var serverStartTimestamp = providedStartTimestamp ?? (ulong)currentTime;
        var serverEndTimestamp = serverStartTimestamp + (ulong)Mathf.RoundToInt(delaySeconds * 1000f);
        var clientEndTimestamp = Time.time + ((long)serverEndTimestamp - currentTime) / 1000f;
        clientEndTimestamp = Mathf.Min(clientEndTimestamp, Time.time + delaySeconds);

        return (serverStartTimestamp, serverEndTimestamp, clientEndTimestamp);
    }

    public void MoveToTile(FloatHexTile startTile, FloatHexTile endTile, WorldPathFinder.MoveType moveType,
        bool isRpWalk, float duration)
    {
        DateTime currentTime = DateTime.UtcNow;
        long unixTime = ((DateTimeOffset)currentTime).ToUnixTimeSeconds();
        //Debug.Log($"[{unixTime}] MoveToTile {endTile.Coordinates.X}, {endTile.Coordinates.Z}");
        var ocStart = startTile.Coordinates.ToOffsetCoordinates();
        var ocEnd = endTile.Coordinates.ToOffsetCoordinates();
        var playerDimension = Player.Local.Dimension;

        var request = new PlayerMoveRequest
        {
            IsRpWalk = isRpWalk,
            Destination = new OffsetCoordinatesFloat { X = ocEnd.X, Z = ocEnd.Z, Dimension = playerDimension },
            Origin = new OffsetCoordinatesFloat { X = ocStart.X, Z = ocStart.Z, Dimension = playerDimension },
            Duration = duration,
            MoveType = (int)moveType,
            Timestamp = (ulong)ServerTime.CurrentTime,
        };
        ProcessPlayerQueueRequest(PlayerActionType.PlayerMove.GetLayer(),
            new QueuedReducerCall() { Call = () => SpacetimeService.conn.Reducers.PlayerMove(request) });
    }

    public void StartMove()
    {
        InterruptLocalAction(PlayerActionType.PlayerMove.GetLayer());
    }

    public void MoveDeployableToTile(ulong entityId, FloatHexTile startTile, FloatHexTile endTile, float duration)
    {
        var playerDimension = Player.Local.Dimension;
        var ocStart = startTile.Coordinates.ToOffsetCoordinates();
        var ocEnd = endTile.Coordinates.ToOffsetCoordinates();
        var request = new PlayerDeployableMoveRequest
        {
            DeployableEntityId = entityId,
            Destination = new OffsetCoordinatesFloat { X = ocEnd.X, Z = ocEnd.Z, Dimension = playerDimension },
            Origin = new OffsetCoordinatesFloat { X = ocStart.X, Z = ocStart.Z, Dimension = playerDimension },
            Duration = duration,
            Timestamp = (ulong)ServerTime.CurrentTime,
        };
        ProcessPlayerQueueRequest(PlayerActionType.DeployableMove.GetLayer(),
            new QueuedReducerCall() { Call = () => SpacetimeService.conn.Reducers.DeployableMove(request) });
    }

    public void AutoFollowToTile(ulong entityId, FloatHexTile startTile, FloatHexTile endTile, float duration)
    {
        var playerDimension = Player.Local.Dimension;
        var ocStart = startTile.Coordinates.ToOffsetCoordinates();
        var ocEnd = endTile.Coordinates.ToOffsetCoordinates();
        var request = new PlayerDeployableMoveRequest
        {
            DeployableEntityId = entityId,
            Destination = new OffsetCoordinatesFloat { X = ocEnd.X, Z = ocEnd.Z, Dimension = playerDimension },
            Origin = new OffsetCoordinatesFloat { X = ocStart.X, Z = ocStart.Z, Dimension = playerDimension },
            Duration = duration,
            Timestamp = (ulong)ServerTime.CurrentTime,
        };
        SpacetimeService.conn.Reducers.DeployableFollow(request);
    }

    public void Extract(ulong targetResourceEntityId, ExtractionRecipeDesc recipe, bool clearFromClaim, ulong? previousTimestamp = null)
    {
        var stats = SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(Player.LocalEntityId);
        var skillSpeed = stats.GetSkillSpeed(recipe.GetSkillType());
        var gatherSpeed = stats.GetStat(CharacterStatType.GatheringSpeed);
        var gatherTimeMultiplier = 1f / (skillSpeed + gatherSpeed - 1f);
        var delay = recipe.TimeRequirement * gatherTimeMultiplier;
        var (serverStartTimestamp, serverEndTimestamp, clientEndTimestamp) = GetRequestTiming(previousTimestamp, delay);

        ProcessPlayerQueueRequest(PlayerActionType.Extract.GetLayer(),
          new QueuedReducerCall() { Call = () => SpacetimeService.conn.Reducers.ExtractStart(CreateRequest(serverStartTimestamp, clearFromClaim)), ReducerType = typeof(Reducer.ExtractStart) },
          new QueuedReducerCall()
          {
              Call = () => SpacetimeService.conn.Reducers.Extract(CreateRequest(serverEndTimestamp, clearFromClaim)),
              Type = PlayerActionType.Extract,
              EndTimeStamp = clientEndTimestamp,
              Target = targetResourceEntityId,
              ReducerType = typeof(Reducer.Extract),
              Resume = () => ResumeExtract(targetResourceEntityId, recipe, clearFromClaim),
          });
        return;

        PlayerExtractRequest CreateRequest(ulong timestamp, bool clearFromClaim)
        {
            var request = new PlayerExtractRequest
            {
                RecipeId = recipe.Id,
                TargetEntityId = targetResourceEntityId,
                Timestamp = timestamp,
                ClearFromClaim = clearFromClaim,
            };
            return request;
        }
    }

    public void Prospect(int prospectingId)
    {
        var duration = SpacetimeService.conn.Db.ProspectingDesc.Id.Find(prospectingId).ProspectingDuration;

        ProcessPlayerQueueRequest(PlayerActionType.Prospect.GetLayer(),
          new QueuedReducerCall() { Call = () => SpacetimeService.conn.Reducers.ProspectStart(prospectingId, (ulong)ServerTime.CurrentTime), ReducerType = typeof(Reducer.ProspectStart) },
          new QueuedReducerCall()
          {
              Call = () => SpacetimeService.conn.Reducers.Prospect(prospectingId, (ulong)ServerTime.CurrentTime),
              Type = PlayerActionType.Prospect,
              EndTimeStamp = Time.time + duration,
              Target = 0,
              ReducerType = typeof(Reducer.Prospect),
          });
    }

    public void PlaceProjectSite(SmallHexTile coordinates, HexDirection facing,
        ConstructionRecipeDesc constructionRecipe, ResourcePlacementRecipeDesc resourcePlacementRecipe)
    {
        var request = new PlayerProjectSitePlaceRequest
        {
            Coordinates = coordinates,
            FacingDirection = (int)facing,
            ConstructionRecipeId = constructionRecipe?.Id ?? 0,
            ResourcePlacementRecipeId = resourcePlacementRecipe?.Id ?? 0
        };
        ProcessPlayerQueueRequest(PlayerActionLayer.Base, new QueuedReducerCall() { Call = () => SpacetimeService.conn.Reducers.ProjectSitePlace(request) });
    }


#if !BITCRAFT_PRODUCTION

    public void CheatBuildingMove(ulong buildingEntityId, SmallHexTile newCoordinates, HexDirection facingDirection)
    {
        var request = new PlayerBuildingMoveRequest
        {
            BuildingEntityId = buildingEntityId,
            NewCoordinates = newCoordinates,
            FacingDirection = (int)facingDirection
        };
        SpacetimeService.conn.Reducers.CheatBuildingMove(request);
    }

    public void CheatPlaceProjectSite(SmallHexTile coordinates, HexDirection facing,
        ConstructionRecipeDesc constructionRecipe, ResourcePlacementRecipeDesc resourcePlacementRecipe)
    {
        var request = new PlayerProjectSitePlaceRequest
        {
            Coordinates = coordinates,
            FacingDirection = (int)facing,
            ConstructionRecipeId = constructionRecipe?.Id ?? 0,
            ResourcePlacementRecipeId = resourcePlacementRecipe?.Id ?? 0
        };

        SpacetimeService.conn.Reducers.CheatBuildingPlace(request);
    }

    public void CheatPlaceCompendiumResource(SmallHexTile coordinates, HexDirection facing, int itemId)
    {
        var request = new CheatCompendiumItemPlaceRequest
        {
            Coordinates = coordinates,
            FacingDirection = (int)facing,
            ItemId = itemId,
        };

        SpacetimeService.conn.Reducers.CheatCompendiumPlaceResource(request);
    }

    public void CheatPlaceCompendiumEnemy(SmallHexTile coordinates, EnemyType enemyType)
    {
        var request = new CheatCompendiumEnemyPlaceRequest { Coordinates = coordinates, EnemyType = enemyType, };

        SpacetimeService.conn.Reducers.CheatCompendiumPlaceEnemy(request);
    }

    public void CheatRemoveEntityResource(ulong targetResourceEntityId)
    {
        SpacetimeService.conn.Reducers.CheatRemoveEntityResource(targetResourceEntityId);
    }

    public void CheatRemoveEntityBuilding(ulong targetBuildingEntityId)
    {
        SpacetimeService.conn.Reducers.CheatRemoveEntityBuilding(targetBuildingEntityId);
    }

    public void CheatRemoveEntityEnemy(ulong targetEnemyEntityId)
    {
        SpacetimeService.conn.Reducers.CheatRemoveEntityEnemy(targetEnemyEntityId);
    }

    public void CheatPaveTile(SmallHexTile tile, int tileTypeId)
    {
        var request = new PlayerPavingPlaceTileRequest { Coordinates = tile, TileTypeId = tileTypeId };

        SpacetimeService.conn.Reducers.CheatPavingAddTile(request);
    }

    public void CheatDestroyPaving(SmallHexTile tile)
    {
        var offset = tile.ToOffsetCoordinates();
        SpacetimeService.conn.Reducers.CheatPavingDestroy(offset.X, offset.Z, offset.Dimension);
    }

    public void CheatPillarShapingPlace(LargeHexTile tile, int pillarTypeId)
    {
        var request = new PlayerPillarShapingPlaceRequest { Coordinates = tile, PillarTypeId = pillarTypeId };

        SpacetimeService.conn.Reducers.CheatPillarShapingAddPillar(request);
    }

    public void CheatDestroyPillarShaping(LargeHexTile tile)
    {
        var request = new PlayerPillarShapingDestroyRequest { Coordinates = tile };
        SpacetimeService.conn.Reducers.CheatPillarShapingDestroy(request);
    }

    public void CheatTerraform(LargeHexTile coordinates, int delta)
    {
        var offsetLarge = coordinates.ToOffsetCoordinates();
        SpacetimeService.conn.Reducers.CheatTerraform(offsetLarge.X, offsetLarge.Z, offsetLarge.Dimension, delta);
    }
#endif

    public void AddProjectMaterials(ulong entityId, List<PocketKey> pockets)
    {
        var request = new PlayerProjectSiteAddMaterialsRequest
        {
            OwnerEntityId = entityId,
            Pockets = new List<PocketKey>(pockets)
        };

        SpacetimeService.conn.Reducers.ProjectSiteAddMaterials(request);
    }

    public void AdvanceProject(ulong entityId, ulong? previousTimestamp = null)
    {
        var projectSite = ProjectSiteState.Get(entityId);
        var stats = SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(Player.LocalEntityId);
        var skillSpeed = stats.GetSkillSpeed(projectSite.CurrentProject.GetSkillType());
        var buildSpeed = stats.GetStat(CharacterStatType.BuildingSpeed);
        var buildTimeMultiplier = 1f / (skillSpeed + buildSpeed - 1f);
        var delay = projectSite.CurrentProject.TimeRequirement * buildTimeMultiplier;
        var (serverStartTimestamp, serverEndTimestamp, clientEndTimestamp) = GetRequestTiming(previousTimestamp, delay);

        ProcessPlayerQueueRequest(PlayerActionType.Build.GetLayer(),
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.ProjectSiteAdvanceProjectStart(CreateRequest(serverStartTimestamp)),
                ReducerType = typeof(Reducer.ProjectSiteAdvanceProjectStart)
            },
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.ProjectSiteAdvanceProject(CreateRequest(serverEndTimestamp)),
                Type = PlayerActionType.Build,
                EndTimeStamp = clientEndTimestamp,
                Target = entityId,
                ReducerType = typeof(Reducer.ProjectSiteAdvanceProject)
            }
        );
        return;

        PlayerProjectSiteAdvanceProjectRequest CreateRequest(ulong timestamp)
        {
            var request = new PlayerProjectSiteAdvanceProjectRequest
            {
                OwnerEntityId = entityId,
                Timestamp = timestamp
            };
            return request;
        }
    }

    public void Sleep()
    {
        var request = new PlayerSleepRequest();

        ProcessPlayerQueueRequest(PlayerActionType.Sleep.GetLayer(), new QueuedReducerCall() { Call = () => SpacetimeService.conn.Reducers.Sleep(request) });
    }

    public void SetHome(ulong entityId)
    {
        var request = new PlayerSetHomeRequest() { TargetEntityId = entityId };

        ProcessPlayerQueueRequest(PlayerActionType.SetHome.GetLayer(), new QueuedReducerCall() { Call = () => SpacetimeService.conn.Reducers.SetHome(request) });
    }

    public void PlayerPassiveCraftQueue(int recipeId, ulong buildingEntityId)
    {
        var request = new PlayerPassiveCraftQueueRequest { RecipeId = recipeId, BuildingEntityId = buildingEntityId, };

        SpacetimeService.conn.Reducers.PassiveCraftQueue(request);
    }

    public void StartCraft(int recipeId, ulong buildingEntityId, int count, bool isPublic)
    {
        QueueCraftSwing(
            buildingEntityId,
            typeof(Reducer.CraftInitiateStart),
            typeof(Reducer.CraftInitiate),
            timestamp => SpacetimeService.conn.Reducers.CraftInitiateStart(CreateRequest(timestamp)),
            timestamp => SpacetimeService.conn.Reducers.CraftInitiate(CreateRequest(timestamp)));

        PlayerCraftInitiateRequest CreateRequest(ulong timestamp)
        {
            var request = new PlayerCraftInitiateRequest
            {
                RecipeId = recipeId,
                BuildingEntityId = buildingEntityId,
                Count = count,
                Timestamp = timestamp,
                IsPublic = isPublic
            };
            return request;
        }
    }

    private void ResumeCraft(ulong progressiveActionEntityId)
    {
        if (!ProgressiveActionState.TryGet(progressiveActionEntityId, out var action) ||
            action.OwnerEntityId != Player.LocalEntityId ||
            action.GetStatus() == ProgressiveActionStatus.Completed)
        {
            return; // Craft can no longer be resumed
        }

        ContinueCraft(progressiveActionEntityId);
    }

    private void ResumeExtract(ulong targetResourceEntityId, ExtractionRecipeDesc recipe, bool clearFromClaim)
    {
        if (recipe.ResourceKey != 0 && !ResourceState.TryGet(targetResourceEntityId, out _))
        {
            return; // Extract can no longer be resumed
        }

        Extract(targetResourceEntityId, recipe, clearFromClaim);
    }

    public void ContinueCraft(ulong progressiveActionEntityId, ulong? previousTimestamp = null)
    {
        QueueCraftSwing(
            progressiveActionEntityId,
            typeof(Reducer.CraftContinueStart),
            typeof(Reducer.CraftContinue),
            timestamp => SpacetimeService.conn.Reducers.CraftContinueStart(CreateRequest(timestamp)),
            timestamp => SpacetimeService.conn.Reducers.CraftContinue(CreateRequest(timestamp)),
            previousTimestamp,
            () => ResumeCraft(progressiveActionEntityId));

        PlayerCraftContinueRequest CreateRequest(ulong timestamp)
        {
            var request = new PlayerCraftContinueRequest
            {
                ProgressiveActionEntityId = progressiveActionEntityId,
                Timestamp = timestamp
            };
            return request;
        }
    }

    private void QueueCraftSwing(ulong target, Type startReducerType, Type finishReducerType, Action<ulong> start, Action<ulong> finish,
        ulong? previousTimestamp = null, Action resume = null)
    {
        var completion = new CraftCompletionCall
        {
            Type = PlayerActionType.Craft,
            Target = target,
            ReducerType = finishReducerType,
            Resume = resume,
            // The action state update supplies the server's duration for this swing.
            EndTimeStamp = float.PositiveInfinity,
        };
        // A late finish must advance the timestamp used to start the next swing.
        completion.Call = () => finish(Math.Max(completion.FinishTimestamp, (ulong)ServerTime.CurrentTime));

        ProcessPlayerQueueRequest(PlayerActionType.Craft.GetLayer(), new QueuedReducerCall
        {
            Call = () =>
            {
                var timestamp = previousTimestamp ?? (ulong)ServerTime.CurrentTime;
                completion.StartTimestamp = timestamp;
                start(timestamp);
            },
            ReducerType = startReducerType,
        }, completion);
    }

    public void CollectCraft(ulong pocketId, int recipeId)
    {
        var request = new PlayerCraftCollectRequest
        {
            PocketId = pocketId,
            RecipeId =
                recipeId, //This needs to be in the request as it's used by client handler and by that time we can't get it
        };

        SpacetimeService.conn.Reducers.CraftCollect(request);
    }

    public void CollectCraftAll(ulong buildingEntityId)
    {
        var request = new PlayerCraftCollectAllRequest { BuildingEntityId = buildingEntityId };

        SpacetimeService.conn.Reducers.CraftCollectAll(request);
    }

    public void CancelCraft(ulong pocketId)
    {
        var request = new PlayerCraftCancelRequest { PocketId = pocketId, };

        SpacetimeService.conn.Reducers.CraftCancel(request);
    }

    public void PlayerPassiveCraftCollect(ulong passiveCraftEntityId)
    {
        SpacetimeService.conn.Reducers.PassiveCraftCollect(passiveCraftEntityId);
    }

    public void PlayerPassiveCraftCollectAll(ulong buildingEntityId)
    {
        SpacetimeService.conn.Reducers.PassiveCraftCollectAll(buildingEntityId);
    }

    public void PlayerPassiveCraftCancel(ulong passiveCraftEntityId)
    {
        SpacetimeService.conn.Reducers.PassiveCraftCancel(passiveCraftEntityId);
    }

    public void PlayerDropItemsInPocket(PocketKey pocketKey)
    {
        var request = new PlayerItemDropRequest { Pocket = pocketKey };
        SpacetimeService.conn.Reducers.ItemDrop(request);
    }

    public void PlayerPickupItemsInDroppedInventory(int pocketIndex, int itemId, ulong droppedInventoryEntityId, bool toDeployable)
    {
        var request = new PlayerDroppedInventoryPickUpRequest { ItemId = itemId, PocketIndex = pocketIndex, DroppedInventoryEntityId = droppedInventoryEntityId, ToDeployable = toDeployable };
        SpacetimeService.conn.Reducers.ItemPickUp(request);
    }

    public void RetrieveLostItem(ulong buildingEntityId, int itemId, bool isCargo, int durability)
    {
        var request = new PlayerRetrieveLostItemRequest { BuildingEntityId = buildingEntityId, ItemId = itemId, IsCargo = isCargo, Durability = durability };
        SpacetimeService.conn.Reducers.RetrieveLostItem(request);
    }

    public void RetrieveLostItem(ulong buildingEntityId, int itemId, bool isCargo, ulong targetInventoryEntityId, int targetIndex)
    {
        var request = new PlayerRetrieveLostItemRequest
        {
            BuildingEntityId = buildingEntityId,
            ItemId = itemId,
            IsCargo = isCargo,
            Durability = 0,
            TargetInventoryEntityId = targetInventoryEntityId,
            TargetInventoryIndex = targetIndex,
        };
        SpacetimeService.conn.Reducers.RetrieveLostItem(request);
    }

    public void PlayerConvertItems(uint conversionRecipeId, uint locationContext, uint count, ulong? previousTimestamp = null)
    {
        var recipe = SpacetimeService.conn.Db.ItemConversionRecipeDesc.Id.Find((int)conversionRecipeId); // DAB Note: Conversion recipe should be a i32
        var delay =
            (float)recipe.TimeCost *
            count; // DAB Note: Why a u64 when it's a value between 0 and 2.0?!? This should be a float.
        var (serverStartTimestamp, serverEndTimestamp, clientEndTimestamp) = GetRequestTiming(previousTimestamp, delay);

        ProcessPlayerQueueRequest(PlayerActionType.ConvertItems.GetLayer(),
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.ItemConvertStart(CreateRequest(serverStartTimestamp)),
                ReducerType = typeof(Reducer.ItemConvertStart)
            },
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.ItemConvert(CreateRequest(serverEndTimestamp)),
                Type = PlayerActionType.ConvertItems,
                EndTimeStamp = clientEndTimestamp,
                Target = conversionRecipeId,
                ReducerType = typeof(Reducer.ItemConvert)
            }
        );
        return;

        PlayerItemConvertRequest CreateRequest(ulong timestamp)
        {
            var request = new PlayerItemConvertRequest
            {
                ConversionRecipeId = conversionRecipeId,
                LocationContext = locationContext,
                Count = count,
                Timestamp = timestamp,
            };
            return request;
        }
    }

    /// <summary>
    /// newStackCount :
    /// </summary>
    /// <param name="pocket"></param>
    /// <param name="itemStack"></param>
    /// <param name="newStackCount"></param>
    public void PlayerInventorySplitStacks(UIPocketKey pocket, ItemStack itemStack, int newStackCount)
    {
        var request = new PlayerItemStackSplitRequest
        {
            FromPocket = pocket,
            ItemId = itemStack.ItemId,
            NewStackCount = newStackCount,
        };

        SpacetimeService.conn.Reducers.ItemStackSplit(request);
    }

    public void ItemStackMove(PocketKey fromPocket, PocketKey toPocket, int quantity = -1)
    {
        var request = new PlayerItemStackMoveRequest
        {
            FromPocket = fromPocket,
            ToPocket = toPocket,
            Quantity = quantity,
        };
        SpacetimeService.conn.Reducers.ItemStackMove(request);
    }

    public void ItemStackMoveAll(PocketKey fromPocket, PocketKey toPocket)
    {
        var request = new PlayerItemStackMoveAllRequest { FromPocket = fromPocket, ToPocket = toPocket };

        SpacetimeService.conn.Reducers.ItemStackMoveAll(request);
    }

    public void PlayerInitiateTradeSession(ulong playerEntityId)
    {
        var request = new PlayerTradeInitiateSessionRequest { AcceptorEntityId = playerEntityId };
        SpacetimeService.conn.Reducers.TradeInitiateSession(request);
    }

    public void PlayerInitiateDuel(ulong playerEntityId)
    {
        SpacetimeService.conn.Reducers.PlayerDuelInitiate(playerEntityId);
    }

    public void PlayerDeclineTradeSession(ulong sessionEntityId)
    {
        var request = new PlayerTradeDeclineSessionRequest { SessionEntityId = sessionEntityId, };
        SpacetimeService.conn.Reducers.TradeDeclineSession(request);
    }

    public void PlayerAcceptTradeSession(ulong sessionEntityId)
    {
        //Trade request notifications are shown on the map. Accepting a trade while the map is open hides the map.
        if (CameraController.Instance.ShowingMap)
        {
            CameraController.Instance.GoToWorld();
        }
        var request = new PlayerTradeAcceptSessionRequest { SessionEntityId = sessionEntityId, };
        SpacetimeService.conn.Reducers.TradeAcceptSession(request);
    }

    public void PlayerAddItemToTrade(int tradePocketIndex, int inventoryPocketIndex, int inventoryIndex,
        ulong sessionEntityId)
    {
        var request = new PlayerTradeAddItemRequest
        {
            PocketIndex = tradePocketIndex,
            InventoryPocketIndex = inventoryPocketIndex,
            InventoryIndex = inventoryIndex,
            SessionEntityId = sessionEntityId,
        };
        SpacetimeService.conn.Reducers.TradeAddItem(request);
    }

    public void PlayerRemoveItemFromTrade(int pocketIndex, ulong sessionEntityId)
    {
        var request = new PlayerTradeRemoveItemRequest
        {
            PocketIndex = pocketIndex,
            SessionEntityId = sessionEntityId,
        };
        SpacetimeService.conn.Reducers.TradeRemoveItem(request);
    }

    public void PlayerSwapTradePockets(int fromIndex, int toIndex, ulong sessionEntityId)
    {
        var request = new PlayerTradeSwapPocketsRequest
        {
            FromIndex = fromIndex,
            ToIndex = toIndex,
            SessionEntityId = sessionEntityId,
        };
        SpacetimeService.conn.Reducers.TradeSwapPockets(request);
    }

    public void PlayerAcceptTrade(ulong sessionEntityId)
    {
        var request = new PlayerTradeAcceptRequest { SessionEntityId = sessionEntityId, };
        SpacetimeService.conn.Reducers.TradeAccept(request);
    }

    public void PlayerDeclineTrade(ulong sessionEntityId)
    {
        var request = new PlayerTradeDeclineRequest { SessionEntityId = sessionEntityId, };
        SpacetimeService.conn.Reducers.TradeDecline(request);
    }

    public void PlayerChatPostMessage(string text, BitCraft.Spacetime.ChatChannel channel, string languageCode)
    {
        SpacetimeService.conn.Reducers.ChatPostMessage(new ChatMessage { Text = text, ChannelId = channel, LanguageCode = languageCode });
    }

    public void PlayerChatPostTargetedMessage(string text, ulong targetEntityId, string languageCode)
    {
        SpacetimeService.global.Reducers.ChatPostTargetedMessage(new Global.PlayerChatPostMessageRequest { Text = text, TargetId = targetEntityId, LanguageCode = languageCode });
    }

    public void PlayerSetUsername(string username)
    {
        var request = new BitCraft.Global.PlayerSetNameRequest { Username = username, };
        SpacetimeService.global.Reducers.PlayerSetName(request);
    }

    public void ClaimTakeOwnership(ulong claimEntityId)
    {
        var request = new PlayerClaimTakeOwnershipRequest { ClaimEntityId = claimEntityId };

        SpacetimeService.conn.Reducers.ClaimTakeOwnership(request);
    }

    public void ClaimAddMember(ulong claimEntityId, string playerName)
    {
        var request = new PlayerClaimAddMemberRequest { ClaimEntityId = claimEntityId, PlayerName = playerName };
        SpacetimeService.conn.Reducers.ClaimAddMember(request);
    }

    public void RenameClaim(ulong claimEntityId, string claimName)
    {
        claimName = StringUtils.SanitizeUserInputs(claimName, StringUtils.LENGTH_CLAIM_NAME);

        var request = new PlayerClaimRenameRequest { ClaimEntityId = claimEntityId, ClaimName = claimName };
        SpacetimeService.conn.Reducers.ClaimRename(request);
    }

    public void ClaimTransferOwnership(ulong claimEntityId, ulong newOwnerEntityId)
    {
        var request = new PlayerClaimTransferOwnershipRequest
        {
            ClaimEntityId = claimEntityId,
            NewOwnerEntityId = newOwnerEntityId
        };
        SpacetimeService.conn.Reducers.ClaimTransferOwnership(request);
    }

    public void ClaimRemoveMember(ulong claimEntityId, ulong playerEntityId)
    {
        var request = new PlayerClaimRemoveMemberRequest
        {
            ClaimEntityId = claimEntityId,
            PlayerEntityId = playerEntityId
        };
        SpacetimeService.conn.Reducers.ClaimRemoveMember(request);
    }

    public void ClaimSetMemberPermissions(ulong claimEntityId, ulong playerEntityId, bool inventoryPermission,
        bool buildPermission, bool officerPermission, bool coOwnerPermission)
    {
        var request = new PlayerClaimSetMemberPermissionsRequest
        {
            ClaimEntityId = claimEntityId,
            PlayerEntityId = playerEntityId,
            Inventory = inventoryPermission,
            Build = buildPermission,
            Officer = officerPermission,
            CoOwner = coOwnerPermission
        };
        SpacetimeService.conn.Reducers.ClaimSetMemberPermissions(request);
    }

    public void ClaimLeave(ulong claimEntityId)
    {
        var request = new PlayerClaimLeaveRequest { ClaimEntityId = claimEntityId };

        var claim = ClaimState.Get(claimEntityId);
        var isLastMember = claim.Members.Count() == 1;
        var isOwner = claim.OwnerPlayerEntityId == Player.LocalEntityId;
        var message = isLastMember
            ? "You are the last member of this claim.\n\nLeaving the claim will remove your access to all storage and buildings and will allow any player to take ownership.\n\nAre you sure you wish to continue?"
            : isOwner
                ? "You are the owner of this claim.\n\nLeaving the claim will remove your access to all storage and buildings and will allow other claim members to take ownership.\n\nAre you sure you wish to continue?"
                : "Leaving this claim will remove your access to all storage and buildings.\n\nAre you sure you wish to continue?";

        using (ManagedContext.New())
        {
            UIState.ShowTakeover(new SimpleTakeover
            {
                title = $"Leave {{0}}|~{I18N.DontLocalize(claim.CensoredName)}",
                message = message,
                submitText = "Leave",
                showCancel = true,
                submitAction = () =>
                {
                    SpacetimeService.conn.Reducers.ClaimLeave(request);
                }
            });
        }
    }

    public void DelayedPlayerCancel()
    {
        Zilean.StartRoutine(DelayedPlayerCancel());

        IEnumerator DelayedPlayerCancel()
        {
            yield return new WaitForEndOfFrame();
            PlayerCancel();
        }
    }

    // This doesn't send a server notification but should only be used when a different action will replace the one that's being cancelled.
    // Sending a PlayerCancel to the server would result in cancelling the newly queued transaction in a few milliseconds.
    public void InterruptLocalAction(PlayerActionLayer layer)
    {
        if (layer == PlayerActionLayer.Base)
        {
            UIState.HideActionProgress();
            LocalPlayerAction.BlockMovement = false;
        }

        CancelQueue(layer);
        Player.Local.CancelAnimationOnLayer(layer);
    }

    // This sends a server notification. It is done when no action replaces this one.
    public void PlayerCancel()
    {
        InterruptLocalAction(PlayerActionLayer.Base);
        InterruptLocalAction(PlayerActionLayer.UpperBody);
        SpacetimeService.conn.Reducers.PlayerActionCancel(
            true); // Send the action cancel even if there's no ongoing action since the client can be waiting for the update of something already started
    }

    public void PlayerAddEquipment(PocketKey pocket, int presetIndex)
    {
        bool validSourcePocket =
            !InventoryState.Get(pocket.InventoryEntityId)?.IsPocketCargo(pocket.PocketIndex) ?? false;
        if (!validSourcePocket)
        {
            return;
        }

        var request = new PlayerEquipmentAddRequest { FromPocket = pocket, PresetIndex = presetIndex };
        SpacetimeService.conn.Reducers.EquipmentAdd(request);
    }

    public void PlayerEat(int pocketIndex)
    {
        var request = new PlayerEatRequest { PocketIndex = pocketIndex, };

        SpacetimeService.conn.Reducers.Eat(request);
    }

    public void PlayerRead(int pocketIndex)
    {
        var request = new PlayerScrollReadRequest { PocketIndex = pocketIndex };
        SpacetimeService.conn.Reducers.ScrollRead(request);
    }

    public void PlayerRemoveEquipment(EquipmentSlotType slot, int presetIndex)
    {
        var request = new PlayerEquipmentRemoveRequest { Slot = EquipmentSlot.GetSlotIndex(slot), PresetIndex = presetIndex };
        SpacetimeService.conn.Reducers.EquipmentRemove(request);
    }

    public void PlayerRemoveEquipment(EquipmentSlotType slot, PocketKey targetPocket, int presetIndex)
    {
        var request = new PlayerEquipmentRemoveRequest { Slot = EquipmentSlot.GetSlotIndex(slot), ToPocket = targetPocket, PresetIndex = presetIndex };
        SpacetimeService.conn.Reducers.EquipmentRemove(request);
    }

    public void SwapPocketContents(PocketKey originPocket, PocketKey targetPocket, int quantity)
    {
        var request = new PlayerPocketSwapContentsRequest
        {
            FromPocket = originPocket,
            ToPocket = targetPocket,
            Quantity = quantity
        };
        SpacetimeService.conn.Reducers.PocketSwapContents(request);
    }

    public void StartPlayerQuickTeleport()
    {
        var hasCargo = Player.Local.State.CargoId != 0;
        var doingNothing = Player.Local.BaseActionState.ActionType == PlayerActionType.None ||
                           Player.Local.BaseActionState.ActionType == PlayerActionType.PlayerMove ||
                           Player.Local.BaseActionState.ActionType == PlayerActionType.DeployableMove;
        var hasDeployable = Player.Local.Deployable != null;

        var regionCountSqrt = SpacetimeService.conn.Db.WorldRegionState.Iter().FirstOrDefault()?.RegionCountSqrt ?? 1;
        var sourceRegion = Player.Local.LocalFloatCoordinates.ParentSmallTile.Region.ToRegionIndex(regionCountSqrt);
        var destinationRegion = Player.Local.State.TeleportLocation.Location.Coordinates.Region.ToRegionIndex(regionCountSqrt);
        var differentRegion = sourceRegion != destinationRegion;

        var enabled = !hasCargo && doingNothing;
        var queueSize = enabled ? GetQueueSize() : 0;
        UIEvents.RaiseEvent(UIEventType.TeleportRequest);

        var title = queueSize > 0 ? $"Queue {{0}}|~{queueSize}" : "Teleport";

        string GetMessage()
        {
            if (enabled)
            {
                if (queueSize > 0)
                {
                    return "Are you sure you wish to teleport back? You will have to wait in queue on the destination region.";
                }
                if (hasDeployable)
                {
                    return "Are you sure you wish to teleport back? Your deployable will stay here.";
                }
                return "Are you sure you wish to teleport back?";
            }

            if (hasCargo)
            {
                return "Cannot teleport back home while carrying cargo";
            }

            // Usually if we're doing stuff like climbing, extracting, any action besides movement.
            return "Cannot teleport home now.";
        }

        Player.Local.StopMove();

        using (ManagedContext.New())
        {
            UIState.ShowTakeover(new SimpleTakeover
            {
                title = title,
                message = GetMessage(),
                submitText = enabled ? "Yes" : "Ok",
                submitAction = enabled
                    ? () =>
                    {
                        if (!differentRegion)
                        {
                            // Let the map zoom in first so that the progressive action UI can mount.
                            Zilean.StartRoutine(TransitionMapAndTeleport());
                        }
                        else
                        {
                            Zilean.StartRoutine(ConfirmCrossRegion());
                        }
                    }
                : null,
                showCancel = enabled
            });
        }
        return;

        uint GetQueueSize()
        {
            if (!PlayerState.TryGet(Player.LocalEntityId, out var playerState))
            {
                return 0;
            }

            var regionCountSqrt = SpacetimeService.conn.Db.WorldRegionState.Iter().FirstOrDefault()?.RegionCountSqrt ?? 1;
            var sourceRegion = Player.Local.LocalFloatCoordinates.ParentSmallTile.Region.ToRegionIndex(regionCountSqrt);
            var destinationRegion = playerState.TeleportLocation.Location.Coordinates.Region.ToRegionIndex(regionCountSqrt);

            if (sourceRegion == destinationRegion)
            {
                return 0;
            }

            var regionPopulationInfo = SpacetimeService.global.Db.RegionPopulationInfo.RegionId.Find(destinationRegion);

            return regionPopulationInfo?.PlayersInQueue ?? 0;
        }

        IEnumerator TransitionMapAndTeleport()
        {
            CameraController.Instance.GoToWorld();
            yield return new WaitUntil(() => !CameraController.Instance.ShowingMap);
            PlayerTeleportHome();
        }

        IEnumerator ConfirmCrossRegion()
        {
            yield return null;
            using (ManagedContext.New())
            {
                var newRegionName = SpacetimeService.global.Db.WorldRegionNameState.Id.Find(destinationRegion)?.PlayerFacingName ?? "";
                UIState.ShowTakeover(new SimpleTakeover
                {
                    title = "Are you sure you wish to change Region?",
                    message = $"Teleporting home will take you to <b>{{0}} (R{{1}})</b>. Returning where you are now will require teleport energy|~{newRegionName}|~{destinationRegion}",
                    submitText = "Yes",
                    submitAction = () =>
                    {
                        Zilean.StartRoutine(TransitionMapAndTeleport());
                    },
                    showCancel = enabled
                });
            }

        }
    }

    private void PlayerTeleportHome()
    {
        LocalPlayerAction.BlockMovement = true;
        UIEvents.RaiseEvent(UIEventType.TeleportAccept);

        // Stop the player and/or deployable movement where it stands
        if (Player.Local.Deployable == null)
        {
            if (Player.Local.IsMoving)
            {
                Player.Local.StopMove(true, true, false);
                PlayerActionController.Shared.CancelMoveInstant();
            }
        }
        else
        {
            if (Player.Local.Deployable.IsMoving)
            {
                Player.Local.Deployable.StopMove(true, true);
                PlayerActionController.Shared.CancelMoveInstant();
            }
        }

        Dimensions.OnBeforeTeleport(Player.Local.State.TeleportLocation.Location.Dimension);

        var request = new PlayerTeleportHomeRequest();

        var duration = ParametersDesc.Values.TeleportChannelTimeHome;

        ProcessPlayerQueueRequest(PlayerActionType.Teleport.GetLayer(),
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.PlayerTeleportHomeStart(request),
                ReducerType = typeof(Reducer.PlayerTeleportHomeStart)
            },
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.PlayerTeleportHome(request),
                Type = PlayerActionType.Teleport,
                EndTimeStamp = Time.time + duration,
                ReducerType = typeof(Reducer.PlayerTeleportHome)
            }
        );
    }


    public void StartPlayerTeleportWaystone(ulong buildingEntityIdFrom, ulong buildingEntityIdTo, uint queueSize)
    {
        var enabled = Player.Local.State.CargoId == 0;
        UIEvents.RaiseEvent(UIEventType.TeleportRequest);

        var title = queueSize > 0 ? $"Queue {{0}}|~{queueSize}" : "Teleport";
        var message = enabled
                ? $"Are you sure you wish to teleport to this waystone?{{0}}{{1}}|~{(queueSize > 0 ? " You will have to wait in queue on the destination region." : string.Empty)}|~{(Player.Local.Deployable != null ? " Your deployable will stay here." : string.Empty)}"
                : "Cannot teleport while carrying cargo";

        using (ManagedContext.New())
        {
            UIState.ShowTakeover(new SimpleTakeover
            {
                title = title,
                message = message,
                submitText = enabled ? "Yes" : "Ok",
                submitAction = enabled
                    ? () =>
                    {
                        CameraController.Instance.GoToWorld();
                        PlayerTeleportWaystone(buildingEntityIdFrom, buildingEntityIdTo);
                    }
                : null,
                showCancel = enabled
            });
        }
    }

    private void PlayerTeleportWaystone(ulong buildingEntityFrom, ulong buildingEntityIdTo)
    {
        // LocalPlayerAction.BlockMovement = true;
        UIEvents.RaiseEvent(UIEventType.TeleportAccept);

        // Stop the player and/or deployable movement where it stands
        if (Player.Local.Deployable == null)
        {
            if (Player.Local.IsMoving)
            {
                Player.Local.StopMove(true, true, false);
                PlayerActionController.Shared.CancelMoveInstant();
            }
        }
        else
        {
            if (Player.Local.Deployable.IsMoving)
            {
                Player.Local.Deployable.StopMove(true, true);
                PlayerActionController.Shared.CancelMoveInstant();
            }
        }

        Dimensions.OnBeforeTeleport(Dimensions.OVERWORLD);

        var request = new PlayerTeleportWaystoneRequest
        {
            EntityIdFrom = buildingEntityFrom,
            EntityIdTo = buildingEntityIdTo
        };

        var duration = ParametersDesc.Values.TeleportChannelTimeWaystone;

        ProcessPlayerQueueRequest(PlayerActionType.Teleport.GetLayer(),
            new QueuedReducerCall
            {
                Call = () => SpacetimeService.conn.Reducers.PlayerTeleportWaystoneStart(request),
                ReducerType = typeof(Reducer.PlayerTeleportWaystoneStart)
            },
            new QueuedReducerCall
            {
                Call = () => SpacetimeService.conn.Reducers.PlayerTeleportWaystone(request),
                Type = PlayerActionType.Teleport,
                EndTimeStamp = Time.time + duration,
                ReducerType = typeof(Reducer.PlayerTeleportWaystone)
            }
        );
    }

    public void Climb(FloatHexTile startTile, FloatHexTile endTile, ClimbController.ClimbType climbType)
    {
#if UNITY_EDITOR
        //Debug.DrawLine(startTile.ToCenterPosition(), startTile.ToCenterPosition() + Vector3.up * 150, Color.blue, 100f);
        //Debug.DrawLine(endTile.ToCenterPosition(), endTile.ToCenterPosition() + Vector3.up * 150, Color.red, 100f);
#endif
        var ocStart = startTile.Coordinates.ToOffsetCoordinates();
        var ocEnd = endTile.Coordinates.ToOffsetCoordinates();
        var request = new PlayerClimbRequest()
        {
            Destination = (OffsetCoordinatesFloat)ocEnd,
            Origin = (OffsetCoordinatesFloat)ocStart,
            ClimbType = (int)climbType,
            Timestamp = (ulong)ServerTime.CurrentTime,
        };
        LocalPlayerAction.BlockMovement = true;

        ProcessPlayerQueueRequest(PlayerActionType.Climb.GetLayer(), new QueuedReducerCall() { Call = () => SpacetimeService.conn.Reducers.PlayerClimbStart(request) });
    }

    public void ClimbEnd(OffsetCoordinatesFloat ocStart, Vector3 playerPosition, ClimbController.ClimbType climbType)
    {
        //Update request with the ACTUAL player position since climb uses root motion and distance can vary :/
        var ocEnd = FloatHexTile.FromPosition(playerPosition, ocStart.Dimension).Coordinates.ToOffsetCoordinates();
        var request = new PlayerClimbRequest()
        {
            Destination = (OffsetCoordinatesFloat)ocEnd,
            Origin = ocStart,
            ClimbType = (int)climbType,
            Timestamp = (ulong)ServerTime.CurrentTime,
        };

        SpacetimeService.conn.Reducers.PlayerClimb(request);
    }

    public void DropCargo()
    {
        PlayerDropItemsInPocket(new PocketKey { InventoryEntityId = Player.Local.Inventory.EntityId, PocketIndex = Player.Local.Inventory.CargoIndex });
    }

    public void StoreDeployable(ulong deployableEntityId, bool remotely)
    {
        var inventory = InventoryState.GetByOwner(deployableEntityId);
        var hasCargo = inventory?.Pockets.Any(p => p.Contents?.ItemId != 0 && p.Contents?.Quantity > 0) ?? true;
        var hasPassengers = SpacetimeService.conn.Db.MountingState.DeployableEntityId.Filter(deployableEntityId).Any(x => x.EntityId != Player.LocalEntityId);
        var deployableId = SpacetimeService.conn.Db.DeployableCollectibleState.DeployableEntityId.Find(deployableEntityId)?.DeployableDescId ?? 0;
        var duration = DeployableDesc.Get(deployableId)?.DeployTime ?? 0;
        duration = remotely ? 30 : duration;

        var request = new DeployableStoreRequest { DeployableEntityId = deployableEntityId, Remotely = remotely };

        if (hasCargo || hasPassengers || remotely)
        {
            var deployableName = DeployableDesc.Get(deployableId)?.Name ?? "deployable";
            using (ManagedContext.New())
            {
                UIState.ShowTakeover(new SimpleTakeover
                {
                    title = remotely ? $"Recover {{0}}|~{deployableName}" : "Store deployable",
                    message = remotely
                        ? $"Recover {{0}} that has become stuck or unreachable. This action will take 30 seconds|~{deployableName}"
                        : "Any passengers and cargo will leave the deployable when storing, are you sure?",
                    submitText = remotely ? "Continue" : "Yes",
                    submitAction = () =>
                    {
                        if (DeployableEntity.Local != null)
                        {
                            var exitPoints = DeployableEntity.Local.GetExitPoints();
                            if (exitPoints.Count == 0)
                            {
                                exitPoints.Add(Player.Local.LocalFloatCoordinates);
                            }

                            DismountDeployable(exitPoints[0], false);
                        }

                        ProcessPlayerQueueRequest(PlayerActionType.StoreDeployable.GetLayer(),
                            new QueuedReducerCall()
                            {
                                Call = () => SpacetimeService.conn.Reducers.DeployableStoreStart(request),
                                ReducerType = typeof(Reducer.DeployableStoreStart)
                            },
                            new QueuedReducerCall()
                            {
                                Call = () => SpacetimeService.conn.Reducers.DeployableStore(request),
                                Type = PlayerActionType.StoreDeployable,
                                EndTimeStamp = Time.time + duration,
                                ReducerType = typeof(Reducer.DeployableStore)
                            }
                        );
                    },
                    showCancel = true
                });
            }
        }
        else
        {
            ProcessPlayerQueueRequest(PlayerActionType.StoreDeployable.GetLayer(),
                new QueuedReducerCall() { Call = () => SpacetimeService.conn.Reducers.DeployableStoreStart(request) },
                new QueuedReducerCall()
                {
                    Call = () => SpacetimeService.conn.Reducers.DeployableStore(request),
                    Type = PlayerActionType.StoreDeployable,
                    EndTimeStamp = Time.time + duration,
                    ReducerType = typeof(Reducer.DeployableStore)
                }
            );
        }
    }

    public void StoreDeployableByCollectibleId(int collectibleId)
    {
        SpacetimeService.conn.Reducers.DeployableStoreFromCollectibleId(collectibleId);
    }

    public void MoveDeployableOffClaim(ulong deployableEntityId)
    {
        SpacetimeService.conn.Reducers.DeployableMoveOffClaim(deployableEntityId);
    }

    public void SendMoveBuilding(ulong buildingEntityId, SmallHexTile newCoordinates, HexDirection facingDirection)
    {
        var request = new PlayerBuildingMoveRequest
        {
            BuildingEntityId = buildingEntityId,
            NewCoordinates = newCoordinates,
            FacingDirection = (int)facingDirection
        };
        SpacetimeService.conn.Reducers.BuildingMove(request);
    }

    public void SetDestinationMarker(SmallHexTile? coordinates)
    {
        //var request = new ActionRequest();
        //if (coordinates.HasValue)
        //{
        //    request.SetDestinationMarker = new HexCoordinatesMessage
        //    {
        //        X = coordinates.Value.Coordinates.X,
        //        Z = coordinates.Value.Coordinates.Z
        //    };
        //}
        //else
        //{
        //    request.SetDestinationMarker = new HexCoordinatesMessage();
        //}
    }

    public void ChangeFavoriteCraftingRecipe(int recipeId)
    {
        //var request = new ActionRequest
        //{
        //    ChangeFavoriteCraftingRecipe = new ChangeFavoriteCraftingRecipe { RecipeId = recipeId }
        //};
        //ServerManager.SendActionRequest(request);
    }

    public void Deconstruct(ulong buildingEntityId)
    {
        var buildingState = BuildingState.Get(buildingEntityId);
        var isClaimTotem = buildingState.Description.HasCategory(BuildingCategory.ClaimTotem);
        var isWatchtower = buildingState.Description.HasCategory(BuildingCategory.Watchtower);
        var message = $"{{0}}\n\n Are you sure you wish to continue?|~{(isClaimTotem ? "Deconstructing your claim will remove all protections, delete all deposited supplies and all research will be lost." : (isWatchtower ? "Territory as well as all stored energy will be lost." : "Deconstructing this building will delete all stored items and all crafting progress will be lost."))}";
        void StartDeconstruct()
        {
            var duration = 0f;
            var recipes = SpacetimeService.conn.Db.DeconstructionRecipeDesc.ConsumedBuilding
                .Filter(buildingState.BuildingDescriptionId)
                .ToList();
            var recipe = recipes.Count > 0 ? recipes[0] : null;

            if (recipe != null)
            {
                var stats = SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(Player.LocalEntityId);
                var skillSpeed = stats.GetSkillSpeed(recipe.GetSkillType());
                duration = recipe.TimeRequirement / skillSpeed;
                if (recipe.ToolRequirements.Count > 0)
                {
                    var tool = RecipeUtils.BestToolForRequirement(recipe.ToolRequirements[0],
                        Player.Local.State);
                    if (tool != null)
                    {
                        duration *= TechTimeFactor.GetTimeFactor(tool.Power,
                            recipe.ToolRequirements[0].Power + stats.GetSkillPower(recipe.GetSkillType()));
                    }
                }
            }
            else
            {
                duration = ParametersDesc.Values.DeconstructDefaultTime;
            }

            ProcessPlayerQueueRequest(PlayerActionType.Deconstruct.GetLayer(),
                new QueuedReducerCall()
                {
                    Call = () => SpacetimeService.conn.Reducers.BuildingDeconstructStart(CreateRequest()),
                    ReducerType = typeof(Reducer.BuildingDeconstructStart)
                },
                new QueuedReducerCall()
                {
                    Call = () => SpacetimeService.conn.Reducers.BuildingDeconstruct(CreateRequest()),
                    Type = PlayerActionType.Deconstruct,
                    EndTimeStamp = Time.time + duration,
                    ReducerType = typeof(Reducer.BuildingDeconstruct)
                }
            );
        }

        // Floating platforms are quick to place/remove and hold nothing, so skip the confirmation popup
        if (FloatingPlatformDesc.IsFloatingPlatform(buildingState.BuildingDescriptionId))
        {
            StartDeconstruct();
            return;
        }

        using (ManagedContext.New())
        {
            UIState.ShowTakeover(new SimpleTakeover
            {
                title = isClaimTotem
                    ? "Deconstruct Claim Totem"
                    : isWatchtower ? "Deconstruct Watchtower" : "Deconstruct Building",
                message = message,
                submitText = "Deconstruct",
                className = new RishUI.ClassName { "text-red", "text-center" },
                irreversible = isWatchtower || isClaimTotem,
                submitAction = StartDeconstruct,
                showCancel = true,
            });
        }
        return;

        PlayerBuildingDeconstructRequest CreateRequest()
        {
            var request = new PlayerBuildingDeconstructRequest
            {
                BuildingEntityId = buildingEntityId,
                Timestamp = (ulong)ServerTime.CurrentTime,
            };
            return request;
        }
    }

    public void CancelProjectSite(ulong entityId)
    {
        var request = new PlayerProjectSiteCancelRequest { OwnerEntityId = entityId, };

        ProcessPlayerQueueRequest(PlayerActionType.Build.GetLayer(), new QueuedReducerCall() { Call = () => SpacetimeService.conn.Reducers.ProjectSiteCancel(request) });
    }

    public void RepairBuilding(ulong buildingEntityId, ulong? previousTimestamp = null)
    {
        var delay = ParametersDesc.Values.RepairBuildingDuration;
        var (serverStartTimestamp, serverEndTimestamp, clientEndTimestamp) = GetRequestTiming(previousTimestamp, delay);

        ProcessPlayerQueueRequest(PlayerActionType.RepairBuilding.GetLayer(),
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.BuildingRepairStart(CreateRequest(serverStartTimestamp)),
                ReducerType = typeof(Reducer.BuildingRepairStart)
            },
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.BuildingRepair(CreateRequest(serverEndTimestamp)),
                Type = PlayerActionType.RepairBuilding,
                EndTimeStamp = clientEndTimestamp,
                ReducerType = typeof(Reducer.BuildingRepair)
            }
        );
        return;

        PlayerBuildingRepairRequest CreateRequest(ulong timestamp)
        {
            var request = new PlayerBuildingRepairRequest
            {
                BuildingEntityId = buildingEntityId,
                Timestamp = timestamp,
            };
            return request;
        }
    }

    public void ResupplyClaim(ulong buildingEntityId, ulong inventoryEntityId, int pocketIndex)
    {
        var request = new ClaimResupplyRequest { BuildingEntityId = buildingEntityId, FromPocket = new PocketKey { InventoryEntityId = inventoryEntityId, PocketIndex = pocketIndex } };

        var duration = ParametersDesc.Values.RepairBuildingDuration;

        ProcessPlayerQueueRequest(PlayerActionType.ResupplyClaim.GetLayer(),
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.ClaimResupplyStart(request),
                ReducerType = typeof(Reducer.ClaimResupplyStart)
            },
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.ClaimResupply(request),
                Type = PlayerActionType.ResupplyClaim,
                EndTimeStamp = Time.time + duration,
                ReducerType = typeof(Reducer.ClaimResupply)
            }
        );
    }


    public void ResupplyEmpireNode(ulong buildingEntityId, ulong inventoryEntityId, int pocketIndex)
    {
        var request = new EmpireResupplyNodeRequest { BuildingEntityId = buildingEntityId, FromPocket = new PocketKey { InventoryEntityId = inventoryEntityId, PocketIndex = pocketIndex } };

        var duration = ParametersDesc.Values.RepairBuildingDuration;

        ProcessPlayerQueueRequest(PlayerActionType.ResupplyEmpireNode.GetLayer(),
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.EmpireResupplyNodeStart(request),
                ReducerType = typeof(Reducer.EmpireResupplyNodeStart)
            },
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.EmpireResupplyNode(request),
                Type = PlayerActionType.ResupplyEmpireNode,
                EndTimeStamp = Time.time + duration,
                ReducerType = typeof(Reducer.EmpireResupplyNode)
            }
        );
    }

    public void AddActionToCombatBar(int index, int actionId)
    {
        Debug.LogError("Add Action To Combat Bar - TODO");
    }

    public void Attack(int actionId, ulong enemyId)
    {
        InterruptLocalAction(PlayerActionType.Attack.GetLayer());

        var defenderType = IAttackableEntity.Get(enemyId).EntityType;

        var subTargets = new List<ulong>();
        var subEntityTypes = new List<EntityType>();

        var actionDesc = CombatActionDesc.Get(actionId);

        var request = new EntityAttackRequest
        {
            DefenderEntityId = actionDesc.IsSelfTargeting ? Player.LocalEntityId : enemyId,
            AttackerEntityId = Player.LocalEntityId,
            CombatActionId = actionId,
            AttackerType = EntityType.Player,
            DefenderType = actionDesc.IsSelfTargeting ? EntityType.Player : defenderType,
        };

        var duration = CombatActionDesc.Get(actionId).LeadInTime;

        ProcessPlayerQueueRequest(PlayerActionType.Attack.GetLayer(),
            new QueuedReducerCall() { Call = () => SpacetimeService.conn.Reducers.AttackStart(request), ReducerType = typeof(Reducer.AttackStart) },
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.Attack(request),
                Type = PlayerActionType.Attack,
                EndTimeStamp = Time.time + duration,
                ReducerType = typeof(Reducer.Attack)
            }
        );
    }

    public void ActivateCustomAbility(int abilityCustomId, ulong target)
    {
        InterruptLocalAction(PlayerActionType.Attack.GetLayer());

        var timestamp = (ulong)ServerTime.CurrentTime;

        var castTime = SpacetimeService.conn.Db.AbilityCustomDesc.Id.Find(abilityCustomId).CastTime;
        if (castTime == 0.0)
        {
            SpacetimeService.conn.Reducers.AbilityCustomActivateStart(abilityCustomId, target, timestamp);
        }
        else
        {
            ProcessPlayerQueueRequest(PlayerActionType.Attack.GetLayer(),
                new QueuedReducerCall() { Call = () => SpacetimeService.conn.Reducers.AbilityCustomActivateStart(abilityCustomId, target, timestamp), ReducerType = typeof(Reducer.AbilityCustomActivateStart) },
                new QueuedReducerCall()
                {
                    Call = () => SpacetimeService.conn.Reducers.AbilityCustomActivate(abilityCustomId, target, timestamp),
                    Type = PlayerActionType.AbilityCustom,
                    EndTimeStamp = Time.time + castTime,
                    ReducerType = typeof(Reducer.AbilityCustomActivate)
                }
            );
        }
    }

    public void ConvertCollectibleIntoDeed(int vaultIndex)
    {
        var request = new PlayerConvertCollectibleToDeedRequest { VaultIndex = vaultIndex, };
        SpacetimeService.conn.Reducers.ConvertCollectibleToDeed(request);
    }

    public void ConvertDeedIntoCollectible(int pocketIndex)
    {
        var request = new PlayerConvertDeedToCollectibleRequest { PocketIndex = pocketIndex, };
        SpacetimeService.conn.Reducers.ConvertDeedToCollectible(request);
    }

    public void AcceptTravelerTradeOrder(ulong tradeOrderEntityId, ulong shopEntityId, int amount)
    {
        var request = new PlayerBarterStallOrderAccept
        {
            ShopEntityId = shopEntityId,
            TradeOrderEntityId = tradeOrderEntityId,
            Amount = amount,
        };
        SpacetimeService.conn.Reducers.BarterStallOrderAccept(request);
    }

    public void ActivateCollectible(int vaultIndex, bool activated)
    {
        var request = new PlayerCollectibleActivateRequest { VaultIndex = vaultIndex, Activated = activated };

        SpacetimeService.conn.Reducers.CollectibleActivate(request);
    }


    public void DeployDeployable(int vaultIndex, SmallHexTile coord, HexDirection direction)
    {
        var request = new DeployableDeployRequest
        {
            VaultIndex = vaultIndex,
            Coord = coord,
            Direction = (int)direction
        };

        var duration = 0f;
        var collectibles = SpacetimeService.conn.Db.VaultState.EntityId.Find(Player.LocalEntityId).Collectibles;
        var collectibleId = collectibles[request.VaultIndex].Id;
        var collectible = CollectibleDesc.Get(collectibleId);
        if (collectible.CollectibleType == CollectibleType.Deployable)
        {
            if (Player.Local.FloatCoordinates.Dimension != Dimensions.OVERWORLD)
            {
                if (DeployableDesc.TryGetFromCollectible(collectibleId, out var deployable) && !deployable.CanEnterPortals)
                {
                    UIState.ShowBannerNotification("This deployable can't be deployed in interiors", NotificationSeverity.ActionDenied);
                    return;
                }
                if (!DimensionNetworkState.CanDeployDeployables())
                {
                    UIState.ShowBannerNotification("You can't deploy deployables in this interior", NotificationSeverity.ActionDenied);
                    return;
                }
            }

            var deployableDesc = SpacetimeService.conn.Db.DeployableDesc.DeployFromCollectibleId.Find(collectibleId);
            duration = deployableDesc.DeployTime;
        }

        ProcessPlayerQueueRequest(PlayerActionType.DeployDeployable.GetLayer(),
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.DeployableDeployStart(request),
                ReducerType = typeof(Reducer.DeployableDeployStart)
            },
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.DeployableDeploy(request),
                Type = PlayerActionType.DeployDeployable,
                EndTimeStamp = Time.time + duration,
                ReducerType = typeof(Reducer.DeployableDeploy)
            }
        );
    }

    public void PlaceablePlace(SmallHexTile coord, PlaceablePlacementDesc placeablePlacementDesc, HexDirection direction, bool replaceOldestInFullGroup = false, bool massPlace = false)
    {
        var placementTarget = unchecked((ulong)(uint)HashCode.Combine(coord, direction, placeablePlacementDesc.Id, massPlace));

        ProcessPlayerQueueRequest(PlayerActionType.PlacePlaceable.GetLayer(),
            new QueuedReducerCall
            {
                Call = () =>
                {
                    if (massPlace) SpacetimeService.conn.Reducers.PlaceableMassPlaceStart(CreateRequest());
                    else SpacetimeService.conn.Reducers.PlaceablePlaceStart(CreateRequest());
                },
                Target = placementTarget,
                ReducerType = massPlace ? typeof(Reducer.PlaceableMassPlaceStart) : typeof(Reducer.PlaceablePlaceStart)
            },
            new QueuedReducerCall
            {
                Call = () =>
                {
                    if (massPlace) SpacetimeService.conn.Reducers.PlaceableMassPlace(CreateRequest());
                    else SpacetimeService.conn.Reducers.PlaceablePlace(CreateRequest());
                },
                Type = PlayerActionType.PlacePlaceable,
                EndTimeStamp = Time.time + placeablePlacementDesc.RequiredTime,
                Target = placementTarget,
                ReducerType = massPlace ? typeof(Reducer.PlaceableMassPlace) : typeof(Reducer.PlaceablePlace)
            }
        );
        return;

        PlayerPlaceablePlaceRequest CreateRequest()
        {
            return new PlayerPlaceablePlaceRequest
            {
                Coordinates = coord,
                PlaceablePlacementId = placeablePlacementDesc.Id,
                FacingDirection = (int)direction,
                ReplaceOldestInFullGroup = replaceOldestInFullGroup,
                Timestamp = (ulong)ServerTime.CurrentTime,
            };
        }
    }

    public void PlaceableInteract(ulong targetEntityId, PlaceableInteractionDesc interaction, ulong? previousTimestamp = null)
    {
        var (serverStartTimestamp, serverEndTimestamp, clientEndTimestamp) = GetRequestTiming(previousTimestamp, interaction.TimeRequirement);
        ProcessPlayerQueueRequest(PlayerActionType.InteractPlaceable.GetLayer(),
            new QueuedReducerCall
            {
                Call = () => SpacetimeService.conn.Reducers.PlaceableInteractStart(CreateRequest(serverStartTimestamp)),
                ReducerType = typeof(Reducer.PlaceableInteractStart)
            },
            new QueuedReducerCall
            {
                Call = () => SpacetimeService.conn.Reducers.PlaceableInteract(CreateRequest(serverEndTimestamp)),
                Type = PlayerActionType.InteractPlaceable,
                EndTimeStamp = clientEndTimestamp,
                Target = targetEntityId,
                ReducerType = typeof(Reducer.PlaceableInteract)
            }
        );
        return;

        PlayerPlaceableInteractRequest CreateRequest(ulong timestamp)
        {
            return new PlayerPlaceableInteractRequest
            {
                InteractionId = interaction.Id,
                TargetEntityId = targetEntityId,
                Timestamp = timestamp,
            };
        }
    }

    public void EmpireDeploySiegeEngine(SmallHexTile coord, HexDirection direction, ulong buildingEntityId)
    {
        var request = new EmpireStartSiegeRequest
        {
            BuildingEntityId = buildingEntityId,
            Coord = coord,
            Direction = (int)direction
        };

        var duration = SpacetimeService.conn.Db.DeployableDesc.Id.Find(1000).DeployTime; // 1000 is SiegeEngine

        ProcessPlayerQueueRequest(PlayerActionType.DeployDeployable.GetLayer(),
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.EmpireDeploySiegeEngineStart(request),
                ReducerType = typeof(Reducer.EmpireDeploySiegeEngineStart)
            },
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.EmpireDeploySiegeEngine(request),
                Type = PlayerActionType.DeployDeployable,
                EndTimeStamp = Time.time + duration,
                ReducerType = typeof(Reducer.EmpireDeploySiegeEngine)
            }
        );
    }

    public void EmpireSiegeDepletedWatchtower(SmallHexTile coord, HexDirection direction, ulong buildingEntityId)
    {
        var request = new EmpireStartSiegeRequest
        {
            BuildingEntityId = buildingEntityId,
            Coord = coord,
            Direction = (int)direction
        };

        SpacetimeService.conn.Reducers.EmpireSiegeDepletedWatchtower(request);
    }

    public void SetDefaultDeployable(int deployableCollectibleId)
    {
        var request = new PlayerSetDefaultDeployableRequest { DeployableCollectibleId = deployableCollectibleId, };

        SpacetimeService.conn.Reducers.PlayerSetDefaultDeployable(request);
    }


    public void MountDeployable(ulong deployableEntityId)
    {
        LocalPlayerAction.BlockMovement = true;

        var request = new PlayerDeployableMountRequest { DeployableEntityId = deployableEntityId };

        ProcessPlayerQueueRequest(PlayerActionType.DeployableMove.GetLayer(), new QueuedReducerCall() { Call = () => SpacetimeService.conn.Reducers.DeployableMount(request) });
    }

    public void DismountDeployable(FloatHexTile? disembarkPosition, bool isPassenger)
    {
        if (disembarkPosition == null)
        {
            return;
        }

        LocalPlayerAction.BlockMovement = true;

        // NOTE: It might be possible to cheat the disembark position from the client and use it to teleport into forbidden places.
        // Might want to add some pathfinding or validation on server.

        // Stop the deployable movement where it stands
        if (!isPassenger)
        {
            Player.Local.Deployable.InterruptMoveAnimation();
        }

        var ocDisembark = disembarkPosition.Value.Coordinates.ToOffsetCoordinates();
        var deployablePosition = Player.Local.Deployable.MobileEntity.LocalFloatCoordinates.ToOffsetCoordinates();
        ProcessPlayerQueueRequest(PlayerActionType.DeployableMove.GetLayer(),
            new QueuedReducerCall() { Call = () => SpacetimeService.conn.Reducers.DeployableDismount((OffsetCoordinatesFloat)ocDisembark, (OffsetCoordinatesFloat)deployablePosition) });
    }

    public void Terraform(LargeHexTile terrainCoordinates, int delta, bool startNew, ulong? previousTimestamp = null)
    {
        var recipe = TerraformHandler.GetTerraformRecipe(terrainCoordinates, delta);
        var delay = recipe?.TimePerAction ?? 0f;
        var (serverStartTimestamp, serverEndTimestamp, clientEndTimestamp) = GetRequestTiming(previousTimestamp, delay);

        ProcessPlayerQueueRequest(PlayerActionType.Terraform.GetLayer(),
            new QueuedReducerCall() { Call = () => SpacetimeService.conn.Reducers.TerraformStart(CreateRequest(serverStartTimestamp)), ReducerType = typeof(Reducer.TerraformStart) },
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.Terraform(CreateRequest(serverEndTimestamp)),
                Type = PlayerActionType.Terraform,
                EndTimeStamp = clientEndTimestamp,
                ReducerType = typeof(Reducer.Terraform)
            }
        );
        return;

        PlayerTerraformRequest CreateRequest(ulong timestamp)
        {
            var request = new PlayerTerraformRequest
            {
                Coordinates = terrainCoordinates,
                StartNew = startNew,
                Timestamp = timestamp
            };
            return request;
        }
    }

    public void SetTerraformFinalHeightTarget(LargeHexTile terrainCoordinates, short finalHeightTarget)
    {
        var request = new PlayerTerraformSetFinalTargetRequest()
        {
            Coordinates = terrainCoordinates,
            FinalHeightTarget = finalHeightTarget,
        };

        var buildingId = BuildingState.GetBuildingState(terrainCoordinates.CenterTile).EntityId;
        var progressState = SpacetimeService.conn.Db.TerraformProgressState.EntityId.Find(buildingId);
        if (progressState == null)
        {
            Debug.Log($"Cannot find progress state for {buildingId}");
            return;
        }

        ProcessPlayerQueueRequest(PlayerActionType.Terraform.GetLayer(),
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.TerraformSetFinalTarget(request),
                Type = PlayerActionType.Terraform,
                ReducerType = typeof(Reducer.TerraformSetFinalTarget)
            }
        );
    }

    public void CancelTerraform(LargeHexTile terrainCoordinates)
    {
        var request = new PlayerTerraformCancelRequest { Coordinates = terrainCoordinates };
        SpacetimeService.conn.Reducers.TerraformCancel(request);
    }

    public void ClaimAddTile(SmallHexTile tile, ulong claimEntityId)
    {
        var request = new PlayerClaimAddTileRequest { Coordinates = tile, ClaimEntityId = claimEntityId };

        SpacetimeService.conn.Reducers.ClaimAddTile(request);
    }

    public void ClaimRemoveTile(SmallHexTile tile)
    {
        var request = new PlayerClaimRemoveTileRequest { Coordinates = tile };

        SpacetimeService.conn.Reducers.ClaimRemoveTile(request);
    }

    public void PaveTile(SmallHexTile tile, int tileTypeId)
    {
        var duration = PavingTileDesc.Get(tileTypeId).PavingDuration;

        ProcessPlayerQueueRequest(PlayerActionType.PaveTile.GetLayer(),
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.PavingPlaceTileStart(CreateRequest()),
                ReducerType = typeof(Reducer.PavingPlaceTileStart)
            },
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.PavingPlaceTile(CreateRequest()),
                Type = PlayerActionType.PaveTile,
                EndTimeStamp = Time.time + duration,
                ReducerType = typeof(Reducer.PavingPlaceTile)
            }
        );
        return;

        PlayerPavingPlaceTileRequest CreateRequest()
        {
            var request = new PlayerPavingPlaceTileRequest
            {
                Coordinates = tile,
                TileTypeId = tileTypeId,
                Timestamp = (ulong)ServerTime.CurrentTime,
            };
            return request;
        }
    }

    public void PlacePillarShaping(LargeHexTile tile, int pillarTypeId)
    {
        var duration = PillarShapingDesc.Get(pillarTypeId).Duration;

        ProcessPlayerQueueRequest(PlayerActionType.PlacePillarShaping.GetLayer(),
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.PillarShapingPlacePillarStart(CreateRequest()),
                ReducerType = typeof(Reducer.PillarShapingPlacePillarStart)
            },
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.PillarShapingPlacePillar(CreateRequest()),
                Type = PlayerActionType.PlacePillarShaping,
                EndTimeStamp = Time.time + duration,
                ReducerType = typeof(Reducer.PillarShapingPlacePillar)
            }
        );
        return;

        PlayerPillarShapingPlaceRequest CreateRequest()
        {
            var request = new PlayerPillarShapingPlaceRequest
            {
                Coordinates = tile,
                PillarTypeId = pillarTypeId,
                Timestamp = (ulong)ServerTime.CurrentTime,
            };
            return request;
        }
    }

    public void DestroyPillar(LargeHexTile tile)
    {
        var duration = 3f; // DAB Note: Hardcoded on server

        ProcessPlayerQueueRequest(PlayerActionType.DestroyPillarShaping.GetLayer(),
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.PillarShapingDestroyStart(CreateRequest()),
                ReducerType = typeof(Reducer.PillarShapingDestroyStart)
            },
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.PillarShapingDestroy(CreateRequest()),
                Type = PlayerActionType.DestroyPillarShaping,
                EndTimeStamp = Time.time + duration,
                ReducerType = typeof(Reducer.PillarShapingDestroy)
            }
        );
        return;

        PlayerPillarShapingDestroyRequest CreateRequest()
        {
            var request = new PlayerPillarShapingDestroyRequest
            {
                Coordinates = tile,
                Timestamp = (ulong)ServerTime.CurrentTime,
            };
            return request;
        }
    }

    public void DestroyPavingTile(SmallHexTile tile)
    {
        var duration = 3f; // DAB Note: Hardcoded on server

        ProcessPlayerQueueRequest(PlayerActionType.DestroyPaving.GetLayer(),
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.PavingDestroyTileStart(CreateRequest()),
                ReducerType = typeof(Reducer.PavingDestroyTileStart)
            },
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.PavingDestroyTile(CreateRequest()),
                Type = PlayerActionType.DestroyPaving,
                EndTimeStamp = Time.time + duration,
                ReducerType = typeof(Reducer.PavingDestroyTile)
            }
        );
        return;

        PlayerPavingDestroyTileRequest CreateRequest()
        {
            var request = new PlayerPavingDestroyTileRequest
            {
                Coordinates = tile,
                Timestamp = (ulong)ServerTime.CurrentTime,
            };
            return request;
        }
    }

    public void PlaceResource(SmallHexTile tile, int resourceId)
    {
        //var request = new ActionRequest
        //{
        //    PlaceResource = new PlaceResource
        //    {
        //        Coordinates = new HexCoordinatesMessage
        //        {
        //            X = tile.Coordinates.X,
        //            Z = tile.Coordinates.Z,
        //            Dimension = 1
        //        },
        //        ResourceId = resourceId
        //    }
        //};
        //ServerManager.SendActionRequest(request);
    }

    public void CreateTradeOrder(ulong shopEntityId, List<ItemStack> offeredItems, int offerTradeLimit, List<ItemStack> requestItems)
    {
        var request = new PlayerBarterStallOrderCreateRequest
        {
            ShopEntityId = shopEntityId,
            OfferItems = offeredItems,
            RemainingStock = offerTradeLimit,
            RequiredItems = requestItems
        };
        SpacetimeService.conn.Reducers.BarterStallOrderCreate(request);
    }

    public void DeleteTradeOrder(ulong tradeOrderEntityId, ulong shopEntityId)
    {
        var request = new PlayerBarterStallOrderDeleteRequest
        {
            ShopEntityId = shopEntityId,
            TradeOrderEntityId = tradeOrderEntityId
        };
        SpacetimeService.conn.Reducers.BarterStallOrderDelete(request);
    }

    public void CreateRecruitmentOffer(ulong claimEntityId, int requiredSkillId, int requiredSkillLevel, int quantity,
        bool requiredApproval)
    {
        var request = new PlayerClaimAddRecruitmentRequest
        {
            RequiredApproval = requiredApproval,
            ClaimEntityId = claimEntityId,
            RequiredSkillId = requiredSkillId,
            RequiredSkillLevel = requiredSkillLevel,
            Stock = quantity,
        };
        SpacetimeService.conn.Reducers.ClaimAddRecruitment(request);
    }

    public void DeleteRecruitmentOffer(ulong recruitmentEntityId)
    {
        var request = new PlayerClaimRemoveRecruitmentRequest { RecruitmentEntityId = recruitmentEntityId, };
        SpacetimeService.conn.Reducers.ClaimRemoveRecruitment(request);
    }

    public void ClaimApplyForRecruitment(ulong recruitmentEntityId)
    {
        var request = new PlayerClaimApplyForRecruitmentRequest { RecruitmentEntityId = recruitmentEntityId, };
        SpacetimeService.conn.Reducers.ClaimApplyForRecruitment(request);
    }

    public void ClaimAchievement(int achievementId)
    {
        var request = new PlayerAchievementClaimRequest { AchievementId = achievementId };
        SpacetimeService.conn.Reducers.AchievementClaim(request);
    }

    public void Emote(int emoteId, HexCoordinates? face, bool atFurniture = false)
    {
        var emote = EmoteDesc.Get(emoteId);
        if (emote == null)
        {
            return;
        }

        // Furniture emotes are played from a piece of furniture, walk to the nearest one first
        if (!atFurniture && FurnitureEmoteDesc.TryGet(emoteId, out var furnitureEmote))
        {
            AbilityFurnitureEmote.TryExecuteOnNearest(furnitureEmote);
            return;
        }

        if (emote.ToolType != 0)
        {
            var toolReq = new ToolRequirement { ToolType = emote.ToolType, Level = 0, Power = 0 };
            if (!RecipeUtils.MeetsToolRequirement(toolReq, Player.Local.State))
            {
                UIState.ShowBannerNotification("You don't have the required tool to do that", NotificationSeverity.ActionDenied);
                return;
            }
        }

        if (Player.Local.State.Incapacitated)
        {
            return;
        }

        //check if player is climbing
        if (_player.Animator.TraversalAnimator.IsClimbing)
        {
            UIState.ShowBannerNotification("Cannot emote while climbing", NotificationSeverity.ActionDenied);
            return;
        }

        var isPassenger = false;
        var isDriver = false;

        //validate emotes that cannot be expressed while mounted
        if (MountingState.TryGet(Player.LocalEntityId, out var mountingState))
        {
            if (!emote.AllowWhileMounted)
            {
                UIState.ShowBannerNotification("Cannot use this emote while mounted", NotificationSeverity.ActionDenied);
                return;
            }

            if (DeployableStateV2.TryGet(mountingState.DeployableEntityId, out var deployableState) &&
                DeployableDesc.TryGet(deployableState.DeployableDescriptionId, out var deployable))
            {
                //passenger
                isPassenger = mountingState.DeployableSlot != 0;
                if (isPassenger &&
                    !deployable.AllowEmoteWhilePassenger)
                {
                    UIState.ShowBannerNotification("Cannot use this emote while a passenger", NotificationSeverity.ActionDenied);
                    return;
                }

                //passenger
                isDriver = deployableState.OwnerId == Player.LocalEntityId;
                if (isDriver &&
                    !deployable.AllowEmoteWhileDriver)
                {
                    UIState.ShowBannerNotification("Cannot use this emote while driving", NotificationSeverity.ActionDenied);
                    return;
                }
            }
        }

        //check if player is swimming
        if (!isPassenger &&
            !isDriver)
        {
            if (_player._mobileEntityBehavior.IsSwimming)
            {
                UIState.ShowBannerNotification("Cannot emote while swimming", NotificationSeverity.ActionDenied);
                return;
            }
        }

        var request = new PlayerEmoteRequest
        {
            EmoteId = emoteId,
            Face = face == null ? null : new SmallHexTile(face.Value)
        };

        var duration = emote.Duration;

        if (duration <= 0f) //Looping emote
        {
            duration = 365 * 24 * 60 * 60; //1 year
        }

        var actionType = emote.AllowWhileMoving
            ? PlayerActionType.MobileEmote
            : PlayerActionType.StationaryEmote;

        ProcessPlayerQueueRequest(actionType.GetLayer(),
            new QueuedReducerCall() { Call = () => SpacetimeService.conn.Reducers.EmoteStart(request), ReducerType = typeof(Reducer.EmoteStart) },
            new QueuedReducerCall()
            {
                Call = () => SpacetimeService.conn.Reducers.Emote(request),
                Type = actionType,
                EndTimeStamp = Time.time + duration,
                ReducerType = typeof(Reducer.Emote)
            }
        );
    }

    public void UpdateTarget(ulong entityId, ulong targetEntityId)
    {
        var request = new TargetUpdateRequest { OwnerEntityId = entityId, TargetEntityId = targetEntityId, };
        SpacetimeService.conn.Reducers.TargetUpdate(request);
    }

    public void DiscoverEntities(List<ulong> entityIds)
    {
        var request = new PlayerDiscoverEntitiesRequest { DiscoveredEntitiesId = entityIds };
        SpacetimeService.conn.Reducers.DiscoverEntities(request);
    }

    public void AcquireKnowledgeFromEntities(List<ulong> entityIds)
    {
        var request = new PlayerAcquireKnowledgeFromEntitiesRequest { DiscoveredEntitiesId = entityIds };
        SpacetimeService.conn.Reducers.AcquireKnowledgeFromEntities(request);
    }

    public void EnterPortal(ulong portalEntityIds)
    {
        // Make sure that we end all ongoing moves (possibly queued on a laggy server) before we forcefully change our position.
        InterruptLocalAction(PlayerActionLayer.Base);
        InterruptLocalAction(PlayerActionLayer.UpperBody);
        // Note for Steve: these lines might not look the best place to write, but if this isn't called EVERY time EnterPortal is called
        // it'll end up bricking the character for good
        Player.Local.StopMove(true, true, false);
        PlayerActionController.Shared.CancelMoveInstant();
        // Block movement until we process the teleport, to avoid the player being able to queue a move that will fail right before processing the teleport
        LocalPlayerAction.BlockMovement = true;

        var request = new PlayerPortalEnterRequest { PortalEntityId = portalEntityIds };
        ProcessPlayerQueueRequest(PlayerActionLayer.Base, new QueuedReducerCall() { Call = () => SpacetimeService.conn.Reducers.PortalEnter(request) });
    }

    public void NicknameBuilding(ulong buildingEntityId, string nickname)
    {
        nickname = StringUtils.SanitizeUserInputs(nickname, StringUtils.LENGTH_BUILDNIG_NICKNAME);

        var request = new PlayerBuildingSetNicknameRequest
        {
            BuildingEntityId = buildingEntityId,
            Nickname = nickname,
        };
        SpacetimeService.conn.Reducers.BuildingSetNickname(request);
    }


    private Coroutine _pausePlayCoroutine;

    public void PausePlayTimer(bool paused)
    {
        if (Player.Local != null && GameInitializer.Shared.SignInReceived)
        {
            var request = new PlayerPausePlayTimerRequest { PlayerEntityId = Player.LocalEntityId, Paused = paused };

            // Don't queue this.
            SpacetimeService.conn.Reducers.PausePlayTimer(request);
        }
        else
        {
            if (_pausePlayCoroutine != null)
            {
                Zilean.StopRoutine(WaitForLocalPlayer(paused));
            }

            if (paused)
            {
                _pausePlayCoroutine = Zilean.StartRoutine(WaitForLocalPlayer(paused));
            }
        }
    }

    private IEnumerator WaitForLocalPlayer(bool paused)
    {
        yield return new WaitUntil(() => Player.Local != null);
        PausePlayTimer(paused);
    }

    public void Vote(bool vote, ulong voteEntityId, bool isGlobal)
    {
        if (isGlobal)
        {
            var request = new Global.PlayerVoteAnswerRequest { VoteEntityId = voteEntityId, Accept = vote };
            SpacetimeService.global.Reducers.PlayerVoteAnswer(request);
        }
        else
        {
            var request = new PlayerVoteAnswerRequest { VoteEntityId = voteEntityId, Accept = vote };
            SpacetimeService.conn.Reducers.PlayerVoteAnswer(request);
        }
    }

    public void UseItem(int pocketIndex, ulong argEntityId)
    {
        //if (Player.Local != null)
        //{
        //    var request = new ActionRequest
        //    {
        //        UseItem = new UseItem()
        //        {
        //            PocketIndex = pocketIndex,
        //            ArgEntityId = argEntityId,
        //        }
        //    };
        //    ServerManager.SendActionRequest(request);
        //}
    }

    public void ClaimTechLearn(int techId, ulong claimEntityId)
    {
        var request = new PlayerClaimTechLearnRequest { TechId = techId, ClaimEntityId = claimEntityId };
        SpacetimeService.conn.Reducers.ClaimTechLearn(request);
    }

    public void ClaimTechCancel(int techId, ulong claimEntityId)
    {
        var request = new PlayerClaimTechCancelRequest { ClaimEntityId = claimEntityId };
        SpacetimeService.conn.Reducers.ClaimTechCancel(request);
    }

    public void PlayerDismissAlert(ulong alertEntityId)
    {
        var request = new PlayerDismissAlertRequest { AlertEntityId = alertEntityId };
        SpacetimeService.conn.Reducers.PlayerDismissAlert(request);
    }

    public void RentSetDailyRate(ulong rentEntityId, uint amount)
    {
        var request = new RentSetDailyRateRequest { RentEntityId = rentEntityId, DailyRate = amount, };
        SpacetimeService.conn.Reducers.RentSetDailyRate(request);
    }


    public void RentAddListing(ulong rentEntityId)
    {
        var request = new RentAddListingRequest { RentEntityId = rentEntityId, };
        SpacetimeService.conn.Reducers.RentAddListing(request);
    }

    public void RentUnlist(ulong rentEntityId)
    {
        var request = new RentUnlistRequest { RentEntityId = rentEntityId, };
        SpacetimeService.conn.Reducers.RentUnlist(request);
    }

    public void RentAddTenant(ulong rentEntityId, ulong tenantEntityId)
    {
        var request = new RentAddTenantRequest { RentEntityId = rentEntityId, TenantEntityId = tenantEntityId, };
        SpacetimeService.conn.Reducers.RentAddTenant(request);
    }

    public void RentRemoveTenant(ulong rentEntityId, ulong tenantEntityId)
    {
        var request = new RentRemoveTenantRequest { RentEntityId = rentEntityId, TenantEntityId = tenantEntityId, };
        SpacetimeService.conn.Reducers.RentRemoveTenant(request);
    }

    public void RentCollectEvictionFee(ulong rentEntityId)
    {
        SpacetimeService.conn.Reducers.RentCollectEvictionFee(rentEntityId);
    }

    public void RentPurchase(ulong rentEntityId)
    {
        var request = new RentPurchaseRequest { RentEntityId = rentEntityId, };
        SpacetimeService.conn.Reducers.RentPurchase(request);
    }

    public void RentEvict(ulong rentEntityId)
    {
        var request = new RentEvictRequest { RentEntityId = rentEntityId, };
        SpacetimeService.conn.Reducers.RentEvict(request);
    }

    public void RentTerminate(ulong rentEntityId)
    {
        var request = new RentTerminateRequest { RentEntityId = rentEntityId, };
        SpacetimeService.conn.Reducers.RentTerminate(request);
    }

    public void RentDepositCoins(ulong rentEntityId, uint amount)
    {
        var request = new RentDepositCoinsRequest { RentEntityId = rentEntityId, Amount = amount, };
        SpacetimeService.conn.Reducers.RentDepositCoins(request);
    }

    public void ClaimWithdrawFromTreasury(ulong claimEntityId, uint amount)
    {
        var request = new PlayerClaimWithdrawFromTreasuryRequest { ClaimEntityId = claimEntityId, Amount = amount };
        SpacetimeService.conn.Reducers.ClaimWithdrawFromTreasury(request);
    }

    public void ClaimTreasuryDeposit(ulong claimEntityId, uint amount)
    {
        var request = new PlayerClaimDepositToTreasuryRequest { ClaimEntityId = claimEntityId, Amount = amount };
        SpacetimeService.conn.Reducers.ClaimTreasuryDeposit(request);
    }

    public void EmpireForm(ulong buildingEntityId, string empireName, int iconId, int shapeId, int color1Id, int color2Id)
    {
        var request = new EmpireCreateRequest
        {
            BuildingEntityId = buildingEntityId,
            EmpireName = empireName,
            IconId = iconId,
            ShapeId = shapeId,
            Color1Id = color1Id,
            Color2Id = color2Id
        };
        SpacetimeService.conn.Reducers.EmpireCreate(request);
    }

    public void EmpireChangeEmblem(ulong empireEntityId, int iconId, int shapeId, int color1Id, int color2Id)
    {
        var request = new Global.EmpireChangeEmblemRequest
        {
            EmpireEntityId = empireEntityId,
            IconId = iconId,
            ShapeId = shapeId,
            Color1Id = color1Id,
            Color2Id = color2Id
        };

        SpacetimeService.global.Reducers.EmpireChangeEmblem(request);
    }

    public void EmpireDismantle(ulong buildingEntityId)
    {
        var request = new Global.EmpireDismantleRequest { BuildingEntityId = buildingEntityId, };
        SpacetimeService.global.Reducers.EmpireDismantle(request);
    }

    public void EmpireLeave(ulong buildingEntityId)
    {
        var request = new Global.EmpireLeaveRequest { BuildingEntityId = buildingEntityId, };
        SpacetimeService.global.Reducers.EmpireLeave(request);
    }

    public void EmpirePlayerLeave(ulong empireEntityId)
    {
        var request = new Global.EmpirePlayerLeaveRequest { EmpireEntityId = empireEntityId, };
        SpacetimeService.global.Reducers.EmpirePlayerLeave(request);
    }

    public void EmpirePlayerJoin(ulong empireEntityId)
    {
        var request = new Global.EmpirePlayerJoinRequest { EmpireEntityId = empireEntityId, };
        SpacetimeService.global.Reducers.EmpirePlayerJoin(request);
    }

    public void EmpireSetRankTitle(ulong empireEntityId, int rank, string title)
    {
        var request = new Global.EmpireSetRankTitleRequest { EmpireEntityId = empireEntityId, Rank = (byte)rank, Title = title, };
        SpacetimeService.global.Reducers.EmpireSetRankTitle(request);
    }

    public void EmpireUpdatePermissions(ulong empireEntityId, int rank, List<bool> permissions)
    {
        var request = new Global.EmpireUpdatePermissionsRequest
        {
            EmpireEntityId = empireEntityId,
            Rank = (byte)rank,
            Permissions = permissions,
        };
        SpacetimeService.global.Reducers.EmpireUpdatePermissions(request);
    }

    public void EmpireSetPlayerRank(ulong empireEntityId, ulong playerEntityId, byte rank)
    {
        var request = new Global.EmpireSetPlayerRankRequest
        {
            EmpireEntityId = empireEntityId,
            PlayerEntityId = playerEntityId,
            Rank = rank
        };
        SpacetimeService.global.Reducers.EmpireSetPlayerRank(request);
    }

    public void EmpireQueueCraft(ulong buildingEntityId)
    {
        var request = new EmpireQueueSuppliesRequest { BuildingEntityId = buildingEntityId, };
        SpacetimeService.conn.Reducers.EmpireQueueSupplies(request);
    }

    public void EmpireCollectCraft(ulong buildingEntityId)
    {
        var request = new EmpireCollectHexiteCapsuleRequest { BuildingEntityId = buildingEntityId, };
        SpacetimeService.conn.Reducers.EmpireCollectHexiteCapsule(request);
    }

    public void EmpireMarkForSiege(ulong buildingEntityId, bool enableSiege = true)
    {
        var request = new Global.EmpireMarkForSiegeRequest { BuildingEntityId = buildingEntityId, EnableSiege = enableSiege, };
        SpacetimeService.global.Reducers.EmpireMarkForSiege(request);
    }

    public void EmpireAddSiegeSupplies(ulong buildingEntityId, ulong proxyEmpireEntityId = 0)
    {
        var request = new EmpireAddSiegeSuppliesRequest { BuildingEntityId = buildingEntityId, };
        if (proxyEmpireEntityId != 0)
        {
            request.ProxyEmpireEntityId = proxyEmpireEntityId;
        }

        SpacetimeService.conn.Reducers.EmpireAddSiegeSupplies(request);
    }

    public void EmpireSetDirectiveMessage(ulong empireEntityId, string message)
    {
        var request = new Global.EmpireSetDirectiveMessageRequest { EmpireEntityId = empireEntityId, Message = message };

        SpacetimeService.global.Reducers.EmpireSetDirectiveMessage(request);
    }

    public void EmpireDonateShards(int amount, string onBehalfUsername)
    {
        var request = new Global.EmpireDonateShardsRequest { Amount = (uint)amount, OnBehalfUsername = onBehalfUsername, };
        SpacetimeService.global.Reducers.EmpireDonateShards(request);
    }

    public void EmpireDonateItem(ulong inventoryEntityId, int pocketIndex)
    {
        var request = new EmpireDonateItemRequest { FromPocket = new PocketKey { InventoryEntityId = inventoryEntityId, PocketIndex = pocketIndex } };
        SpacetimeService.conn.Reducers.EmpireDonateItem(request);
    }

    public void PlayerClaimDailyShards()
    {
        SpacetimeService.global.Reducers.PlayerClaimDailyShards();
    }

    public void EmpireSubmit(ulong newEmpireEntityId)
    {
        SpacetimeService.global.Reducers.EmpireSubmit(newEmpireEntityId);
    }

    public void EmpireTransferEmperorship(ulong targetPlayerEntityId)
    {
        SpacetimeService.global.Reducers.EmpireTransferEmperorship(targetPlayerEntityId);
    }

    public void EmpireSetNobilityThreshold(int threshold)
    {
        SpacetimeService.global.Reducers.EmpireSetNobilityThreshold(threshold);
    }

    public void EmpireClaimJoin(ulong buildingEntityId, ulong empireEntityId)
    {
        SpacetimeService.conn.Reducers.EmpireClaimJoin(buildingEntityId, empireEntityId);
    }


    public void MoveEnemy(ulong entityId, FloatHexTile startTile, FloatHexTile endTile, float duration)
    {
        var dimensionId = endTile.Dimension;
        DateTime currentTime = DateTime.UtcNow;
        long unixTime = ((DateTimeOffset)currentTime).ToUnixTimeSeconds();
        //Debug.Log($"[{unixTime}] MoveToTile {endTile.Coordinates.X}, {endTile.Coordinates.Z}");
        var ocStart = startTile.Coordinates.ToOffsetCoordinates();
        var ocEnd = endTile.Coordinates.ToOffsetCoordinates();

        var request = new EnemyMoveRequest
        {
            EntityId = entityId,
            Destination = new OffsetCoordinatesFloat { X = ocEnd.X, Z = ocEnd.Z, Dimension = dimensionId },
            Origin = new OffsetCoordinatesFloat { X = ocStart.X, Z = ocStart.Z, Dimension = dimensionId },
            Duration = duration,
        };
        SpacetimeService.conn.Reducers.EnemyMove(request);
    }

    public void BarterStallSetMarketModeEnabled(ulong shopEntityId, bool enabled)
    {
        var request = new BarterStallSetMarketModeEnabledRequest { ShopEntityId = shopEntityId, Enabled = enabled };

        SpacetimeService.conn.Reducers.BarterStallSetMarketModeEnabled(request);
    }

    public void SetSignText(ulong buildingEntityId, string text)
    {
        text = StringUtils.SanitizeUserInputs(text, 140);

        var request = new BuildingSetSignTextRequest() { BuildingEntityId = buildingEntityId, Text = text, };
        SpacetimeService.conn.Reducers.BuildingSetSignText(request);
    }

    public void InventoryCreatePersonal(ulong buildingEntityId)
    {
        SpacetimeService.conn.Reducers.InventoryCreatePersonal(buildingEntityId);
    }

    public void UseElevator(ulong platformEntityId)
    {
        SpacetimeService.conn.Reducers.PlayerUseElevator(platformEntityId);
    }

    public void PlayerCompleteTask(ulong taskEntityId, ulong npcEntityId)
    {
        var request = new PlayerCompleteTaskRequest { TaskEntityId = taskEntityId, NpcEntityId = npcEntityId };
        SpacetimeService.conn.Reducers.PlayerCompleteTask(request);
    }

    public void PlayerRegionCrossover()
    {
        Player.Local.StopMove();
        SpacetimeService.conn.Reducers.PlayerRegionCrossover();
    }

    public void PlayerQueueJoin()
    {
        SpacetimeService.conn.Reducers.PlayerQueueJoin();
    }

    public void PlayerQueueLeave()
    {
        SpacetimeService.conn?.Reducers.PlayerQueueLeave();
    }

    public void ReportPlayer(ulong playerEntityId, string reportReason, string message)
    {
        var request = new ReportPlayerMessage
        {
            PlayerEntityId = playerEntityId,
            ReportType = reportReason,
            Message = message
        };
        SpacetimeService.conn.Reducers.ReportPlayer(request);
    }

    public void ReportChatMessage(ulong messageId, string reportReason, string message)
    {
        var request = new ReportPlayerChatMessage()
        {
            ChatMessageId = messageId,
            ReportType = reportReason,
            Message = message
        };
        SpacetimeService.conn.Reducers.ReportChatMessage(request);
    }

    public void ReportTargetedChatMessage(ulong messageId, string reportReason, string message)
    {
        SpacetimeService.global.Reducers.ReportTargetedChatMessage(messageId, reportReason, message);
    }

    public void ReportEntity(ulong entityId, string reportType, string message)
    {
        Debug.Log($"Reporting {reportType}: {message}");
        var request = new ReportEntityMessage()
        {
            EntityId = entityId,
            ReportType = reportType,
            Message = message
        };
        SpacetimeService.conn.Reducers.ReportEntity(request);
    }

    public void SetCraftPublic(ulong progressiveActionEntityId, bool isPublic)
    {
        SpacetimeService.conn.Reducers.CraftSetPublic(progressiveActionEntityId, isPublic);
    }

    public void EmpireTakeEmperorship() => SpacetimeService.global.Reducers.EmpireTakeEmperorship();

    public void EmpireMoveCapital(ulong claimEntityId) => SpacetimeService.global.Reducers.EmpireMoveCapital(claimEntityId);

    public void StartSiege(ulong buildingEntityId)
    {
        var coord = LocationState.Get(buildingEntityId).SmallHexTileCoordinates;
        if (SpacetimeService.global.Db.EmpireNodeState.EntityId.Find(buildingEntityId)?.Energy == 0)
        {
            Shared.EmpireSiegeDepletedWatchtower(coord, HexDirection.N, buildingEntityId);
        }
        else
        {
            ConstructionController.EnterDeployMode();
            MainSceneController.Shared.BeingDeployMode(coord, 1000, new Vector2Int(ParametersDesc.Values.EmpireMinSiegeDistance, ParametersDesc.Values.EmpireMaxSiegeDistance),
                                        (coord, dir, _) => LocalPlayerAction.DeploySiegeEngine(coord, dir, buildingEntityId)); // 1000 is Siege Engine
        }
    }

    public void AddAbilityToEmptySlot(AbilityType abilityType)
    {
        if (UserPrefs.LockActionBar)
        {
            UIState.ShowBannerNotification("Action bar is locked", NotificationSeverity.ActionDenied);
            return;
        }

        var drawerIndex = (byte)ActionBar.CurrentIndex;
        var slotIndex = -1;
        for (int i = 0, n = ActionBar.SlotsCount; i < n; i++)
        {
            if (ActionBarState.Get(drawerIndex, i) == null)
            {
                slotIndex = i;
                break;
            }
        }

        if (slotIndex < 0)
        {
            UIState.ShowBannerNotification("No empty action slots", NotificationSeverity.ActionDenied);
        }
        else
        {
            SpacetimeService.conn.Reducers.AbilitySet(drawerIndex, (byte)slotIndex, abilityType);
        }
    }
}