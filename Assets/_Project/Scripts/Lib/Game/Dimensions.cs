using System;
using BitCraft.Spacetime;
using BitCraft;
using UnityEngine;

public static class Dimensions
{
    public const uint OVERWORLD = 1;

    public static uint CurrentDimensionId => SubscriptionQueries.PendingSubscriptionCoordinates?.Dimension ?? CurrentDimension?.DimensionId ?? 0;
    public static DimensionDescriptionState CurrentDimension { get; private set; }
    public delegate void DimensionChangeHandler(DimensionDescriptionState sourceDimension, DimensionDescriptionState targetDimension);
    public static event DimensionChangeHandler OnBeforeDimensionChange;
    public static event DimensionChangeHandler OnAfterDimensionChanged;
    public static event Action OnDimensionCollapseTimerStart;
    public static bool IsChangingDimensions { get; private set; }
    public static float LastDimensionChangeTime { get; private set; }

    private static DimensionDescriptionState _nextDimension;
    private static DimensionDescriptionState _previousDimension;

    public static void Init()
    {
        SubscriptionQueries.OnSubscriptionsUpdated -= OnSubscriptionsUpdated;
        SubscriptionQueries.OnSubscriptionsUpdated += OnSubscriptionsUpdated;
        SpacetimeService.conn.Db.DimensionDescriptionState.OnUpdate += OnDimensionDescriptionUpdate;
    }


    private static void OnDimensionDescriptionUpdate(EventContext dbEvent, DimensionDescriptionState oldValue, DimensionDescriptionState newValue)
    {
        if (newValue.DimensionId == SubscriptionQueries.CurrentChunkCoords.Dimension)
        {
            if (CurrentDimensionId != newValue.DimensionId)
            {
                Log.Info($"Dimension updated. New dimension id: {newValue.DimensionId} (interior instance id: {newValue.InteriorInstanceId})");
            }
            CurrentDimension = newValue;

            bool timerStarted = oldValue.CollapseTimestamp < (ulong)ServerTime.CurrentTime && newValue.CollapseTimestamp > (ulong)ServerTime.CurrentTime;
            if (timerStarted)
            {
                OnDimensionCollapseTimerStart?.Invoke();
            }
        }
    }

    // For Mob Monitor
    public static void SetCurrentDimension(DimensionDescriptionState dim)
    {
        CurrentDimension = dim;
    }

    private static void OnSubscriptionsUpdated()
    {
        CurrentDimension = SpacetimeService.conn.Db.DimensionDescriptionState.DimensionId.Find(SubscriptionQueries.CurrentChunkCoords.Dimension);
        if (CurrentDimension == null)
        {
            Debug.LogError($"Player {Player.LocalEntityId} is in a null dimension with Id {SubscriptionQueries.CurrentChunkCoords.Dimension}. This might cause a crash/exception down the line.");
        }
    }

    public static bool IsInBounds(DimensionDescriptionState dim, SmallHexTile coord)
    {
        if (dim == null) return false;
        var chunkCoord = coord.ChunkCoordinates;
        var oc = coord.ToOffsetCoordinates();
        return oc.X > dim.DimensionPositionLargeX & oc.Z > dim.DimensionPositionLargeZ & chunkCoord.X < dim.DimensionPositionLargeX + dim.DimensionSizeLargeX & chunkCoord.Z < dim.DimensionPositionLargeZ + dim.DimensionSizeLargeZ;
    }

    public static bool IsInBounds(SmallHexTile coord)
    {
        return IsInBounds(CurrentDimension, coord);
    }

    public static bool IsInBounds(DimensionDescriptionState dim, LargeHexTile coord)
    {
        if (dim == null) return false;
        var chunkCoord = coord.ChunkCoordinates;
        var oc = coord.ToOffsetCoordinates();
        return oc.X >= dim.DimensionPositionLargeX && oc.Z >= dim.DimensionPositionLargeZ && chunkCoord.X < dim.DimensionPositionLargeX + dim.DimensionSizeLargeX && chunkCoord.Z < dim.DimensionPositionLargeZ + dim.DimensionSizeLargeZ;
    }

    public static bool IsInBounds(LargeHexTile coord)
    {
        return IsInBounds(CurrentDimension, coord);
    }

    public static async void OnBeforeTeleport(uint targetDimension)
    {
        DimensionDescriptionState next;
        _previousDimension = CurrentDimension;
        Log.Info($"Dimensions.OnBeforeTeleport {CurrentDimensionId} -> {targetDimension}");

        if (targetDimension == CurrentDimensionId)
        {
            next = CurrentDimension;
        }
        else
        {
            var results = await SpacetimeService.conn.Db.DimensionDescriptionState.RemoteQuery(
                $"WHERE dimension_id = {targetDimension}");

            if (results.Length > 0)
            {
                next = results[0];
            }
            else
            {
                throw new Exception($"Attempted to fetch DimensionDescription of dimension with ID {targetDimension}, and received nothing!");
            }
        }

        _nextDimension = next;
        OnBeforeDimensionChange?.Invoke(_previousDimension, _nextDimension);
    }

    public static void StartDimensionChange()
    {
        if (IsChangingDimensions)
        {
            return;
        }

        Log.Info("Dimensions.StartDimensionChange");
        IsChangingDimensions = true;
        CameraController.Instance.GoToWorld(false);
        ConstructionController.ExitMoveBuildingMode();
        SubscriptionQueries.OnSubscriptionsUpdated += SubscriptionQueries_OnSubscriptionsUpdated;
    }

    private static void SubscriptionQueries_OnSubscriptionsUpdated()
    {
        if (!SubscriptionQueries.IsWaitingOnSubscriptionUpdate)
        {
            SubscriptionQueries.OnSubscriptionsUpdated -= SubscriptionQueries_OnSubscriptionsUpdated;
            MainSceneController.Shared.RefreshHexTerrain(OnDimensionChanged);
        }
    }

    public static void OnDimensionChanged()
    {
        Log.Info("Dimensions.OnDimensionChanged");
        AtmosphericManager.Shared.UpdateVisibility();
        BitCraft.CameraController.Instance.UpdateSkyboxAndPostProcessing();
        Discovery.ForceUpdate();
        Discovery.ForceRefresh();
        Player.Local.RefreshPosition();
        Player.Local.InvokeLargeTileChanged();
        WorldPathFinder.CacheInterior();
        BitCraft.UI.Randy.UIState.SetPlayerTarget(0);

        IsChangingDimensions = false;
        LastDimensionChangeTime = Time.time;
        OnAfterDimensionChanged?.Invoke(_previousDimension, _nextDimension);
    }

    public static bool ShouldHideMap()
    {
        return CurrentDimensionId != OVERWORLD;
    }
}