using BitCraft;
using BitCraft.Spacetime;
using BotClient.Bots.Components;

namespace BotClient.Bots;

public class BotActions(BitCraft.Global.DbConnection globalConnection, DbConnection regionConnection, ulong entityId)
{
    public readonly Pathfinder Pathfinder = new(regionConnection, entityId);

    #region Constructor

    public void Init()
    {
        Pathfinder.Init(entityId, regionConnection.Db.MobileEntityState.EntityId.Find(entityId)!.Location);
    }

    #endregion

    #region Miscellaneous

    private static async Task<bool> CallReducerWithStart(Action startReducer, Action reducer, TimeSpan delay, CancellationTokenSource cancellationTokenSource, TaskCompletionSource<bool> taskCompletionSource)
    {
        startReducer();

        try
        {
            await Task.Delay(delay, cancellationTokenSource.Token);

            reducer();
        }
        catch (TaskCanceledException)
        {
            taskCompletionSource.TrySetResult(false);
        }

        return await taskCompletionSource.Task;
    }

    private void ProcessStartReducerHandler(ReducerEventContext eventContext, CancellationTokenSource cancellationTokenSource)
    {
        eventContext.HandleReducer(
            regionConnection,
            entityId,
            null,
            cancellationTokenSource.Cancel);
    }

    private void ProcessReducerHandler(ReducerEventContext eventContext, TaskCompletionSource<bool> taskCompletionSource)
    {
        eventContext.HandleReducer(
            regionConnection,
            entityId,
            () => taskCompletionSource.TrySetResult(true),
            () => taskCompletionSource.TrySetResult(false));
    }

    private void ProcessReducerHandler(BitCraft.Global.ReducerEventContext eventContext, TaskCompletionSource<bool> taskCompletionSource)
    {
        eventContext.HandleReducer(
            globalConnection,
            entityId,
            () => taskCompletionSource.TrySetResult(true),
            () => taskCompletionSource.TrySetResult(false));
    }

    private async Task<bool> EatFoodAsync(int foodItemId)
    {
        Logger.Verbose(entityId, $"Going to eat food with name: {regionConnection.Db.ItemDesc.Id.Find(foodItemId)?.Name}");

        var taskCompletionSource = new TaskCompletionSource<bool>();
        var inventory = regionConnection.Db.InventoryState.OwnerEntityId.Filter(entityId).First(x => x.InventoryIndex == 0);
        var pocketIndex = inventory.Pockets.FindIndex(x => x.Contents?.ItemType == ItemType.Item && x.Contents.ItemId == foodItemId);

        regionConnection.Reducers.OnEat += OnEat;
        regionConnection.Reducers.Eat(new PlayerEatRequest { PocketIndex = pocketIndex });

        var result = await taskCompletionSource.Task;
        regionConnection.Reducers.OnEat -= OnEat;

        return result;

        void OnEat(ReducerEventContext eventContext, PlayerEatRequest request) => ProcessReducerHandler(eventContext, taskCompletionSource);
    }

    private static bool ShouldClearInventory(int maxFilledItemSlots, InventoryState inventoryState) => inventoryState.Pockets[inventoryState.CargoIndex].Contents != null ||
                                                                                                       inventoryState.Pockets.Count(x => x.Contents != null) >= maxFilledItemSlots;

    private bool CanBuildInBiome(LargeHexTile largeHexTile)
    {
        var terrainChunk = regionConnection.Db.TerrainChunkState.ChunkIndex.Find(largeHexTile.ChunkCoordinates.ChunkIndex);
        if (terrainChunk == null)
        {
            return false;
        }

        foreach (var biome in regionConnection.Db.BiomeDesc.Iter())
        {
            if (biome.DisallowPlayerBuild &&
                largeHexTile != null &&
                terrainChunk != null &&
                (!terrainChunk.TryGetBiomePercentage(largeHexTile, (Biome)biome.BiomeType, out var biomePercentage) ||
                 biomePercentage > 0f))
            {
                return false;
            }
        }

        return true;
    }

    private SmallHexTile GetWanderDestination()
    {
        var wandererDestination = AppSettings.Instance.WanderDestination;
        if (wandererDestination == null || wandererDestination.Length != 2)
        {
            return GetRandomDestination(Pathfinder.LocalFloatCoordinates.ParentSmallTile, 5, 15);
        }

        var destination = LargeHexTile.FromOffsetCoordinates(wandererDestination[0], wandererDestination[1], Dimensions.OVERWORLD).CenterTile;
        return Pathfinder.LocalFloatCoordinates.DistanceTo(destination) > 3 ? destination : GetRandomDestination(Pathfinder.LocalFloatCoordinates.ParentSmallTile, 5, 15);
    }

    public static SmallHexTile GetRandomDestination(SmallHexTile origin, int minDistance, int maxDistance)
    {
        var negativeX = Random.Shared.Next(0, 2) == 1;
        var negativeZ = Random.Shared.Next(0, 2) == 1;
        var randomX = Random.Shared.Next(minDistance, maxDistance + 1);
        var randomZ = Random.Shared.Next(minDistance, maxDistance + 1);
        randomX = negativeX ? -randomX : randomX;
        randomZ = negativeZ ? -randomZ : randomZ;

        return origin + new SmallHexTile(new OffsetCoordinates(randomX, randomZ, origin.Dimension));
    }

    public async Task IdleForRandomDurationAsync(int minSeconds, int maxSeconds)
    {
        var seconds = Random.Shared.Next(minSeconds, maxSeconds + 1);

        Logger.Verbose(entityId, $"Going idle for {seconds} seconds");
        await Task.Delay(TimeSpan.FromSeconds(seconds));
    }

    public async Task<bool> WanderAsync(int runningChance)
    {
        var destination = GetWanderDestination();
        var isRunning = Random.Shared.Next(0, 100) < runningChance;

        return await Pathfinder.MoveToDestination(destination, isRunning);
    }

    public async Task<bool> WanderAroundDestinationAsync(SmallHexTile destinationCenter, int radiusAroundCenter, int runningChance)
    {
        var destination = destinationCenter + new SmallHexTile(Random.Shared.Next(-radiusAroundCenter, radiusAroundCenter), Random.Shared.Next(-radiusAroundCenter, radiusAroundCenter), 0);
        var isRunning = Random.Shared.Next(0, 100) < runningChance;

        return await Pathfinder.MoveToDestination(destination, isRunning);
    }

    public async Task<bool> EquipToolsAsync(IEnumerable<int> toolItemIds)
    {
        var toolbelt = regionConnection.Db.InventoryState.OwnerEntityId.Filter(entityId).First(x => x.InventoryIndex == 1);

        var missingToolItemIds = toolItemIds.Where(id => toolbelt.Pockets.All(x => x.Contents?.ItemType != ItemType.Item || x.Contents.ItemId != id)).ToArray();
        if (missingToolItemIds.Length == 0)
        {
            return true;
        }

        Logger.Verbose(entityId, $"Going to equip {missingToolItemIds.Length} missing tools");

        var taskCompletionSourceByToolId = new Dictionary<int, TaskCompletionSource<bool>>();
        regionConnection.Reducers.OnCheatItemStackGrantAndEquip += OnCheatItemStackGrantAndEquip;

        foreach (var toolItemId in missingToolItemIds)
        {
            regionConnection.Reducers.CheatItemStackGrantAndEquip(
                entityId,
                toolItemId,
                1,
                false);

            taskCompletionSourceByToolId.Add(toolItemId, new TaskCompletionSource<bool>());
        }

        var results = await Task.WhenAll(taskCompletionSourceByToolId.Values.Select(x => x.Task));
        regionConnection.Reducers.OnCheatItemStackGrantAndEquip -= OnCheatItemStackGrantAndEquip;

        return results.All(x => x);

        void OnCheatItemStackGrantAndEquip(ReducerEventContext eventContext, ulong playerEntityId, int itemId, int quantity, bool isCargo)
        {
            if (playerEntityId == entityId)
            {
                ProcessReducerHandler(eventContext, taskCompletionSourceByToolId[itemId]);
            }
        }
    }

    public async Task<bool> EatFoodAsync(int minStamina, int minSatiation, int foodItemId)
    {
        if (regionConnection.Db.StaminaState?.EntityId.Find(entityId)?.Stamina >= minStamina &&
            regionConnection.Db.SatiationState?.EntityId.Find(entityId)?.Satiation >= minSatiation)
        {
            return true;
        }

        var itemStack = new ItemStack(foodItemId, 1, ItemType.Item, null);
        if (!await CheatItemsAsync(new[] { itemStack }))
        {
            return false;
        }

        return await EatFoodAsync(foodItemId);
    }

    public async Task<bool> ClearInventoryAsync(int maxFilledItemSlots)
    {
        var inventory = regionConnection.Db.InventoryState.OwnerEntityId.Filter(entityId).First(x => x.InventoryIndex == 0);

        if (!ShouldClearInventory(maxFilledItemSlots, inventory))
        {
            return true;
        }

        Logger.Verbose(entityId, "Going to clear inventory");

        var taskCompletionSourceByPocketIndex = new Dictionary<int, TaskCompletionSource<bool>>();
        regionConnection.Reducers.OnCheatDeleteItem += OnCheatDeleteItem;

        for (var i = 0; i < inventory.Pockets.Count; i++)
        {
            var pocket = inventory.Pockets[i];
            if (pocket.Contents == null)
            {
                continue;
            }

            regionConnection.Reducers.CheatDeleteItem(inventory.EntityId, i);
            taskCompletionSourceByPocketIndex.Add(i, new TaskCompletionSource<bool>());
        }

        var results = await Task.WhenAll(taskCompletionSourceByPocketIndex.Values.Select(x => x.Task));
        regionConnection.Reducers.OnCheatDeleteItem -= OnCheatDeleteItem;

        return results.All(x => x);

        void OnCheatDeleteItem(ReducerEventContext eventContext, ulong inventoryEntityId, int pocketIndex)
        {
            if (inventoryEntityId == inventory.EntityId)
            {
                ProcessReducerHandler(eventContext, taskCompletionSourceByPocketIndex[pocketIndex]);
            }
        }
    }

    public async Task<bool> CheatItemsAsync(ItemStack[] itemStacks)
    {
        Logger.Verbose(entityId, $"Going to cheat {itemStacks.Length} item(s)");

        var taskCompletionSourceByItemId = new Dictionary<int, TaskCompletionSource<bool>>();

        regionConnection.Reducers.OnCheatItemStackGrant += OnCheatItemStackGrant;

        foreach (var itemStack in itemStacks)
        {
            regionConnection.Reducers.CheatItemStackGrant(
                entityId,
                itemStack.ItemId,
                itemStack.Quantity,
                itemStack.ItemType == ItemType.Cargo);
            
            taskCompletionSourceByItemId.Add(itemStack.ItemId, new TaskCompletionSource<bool>());
        }

        var results = await Task.WhenAll(taskCompletionSourceByItemId.Values.Select(x => x.Task));
        regionConnection.Reducers.OnCheatItemStackGrant -= OnCheatItemStackGrant;

        return results.All(x => x);

        void OnCheatItemStackGrant(ReducerEventContext eventContext, ulong playerEntityId, int itemId, int quantity, bool isCargo)
        {
            if (playerEntityId == entityId)
            {
                ProcessReducerHandler(eventContext, taskCompletionSourceByItemId[itemId]);
            }
        }
    }

    public async Task<bool> ActivateCollectiblesAsync(IEnumerable<int> collectibleIds)
    {
        var vaultState = regionConnection.Db.VaultState.EntityId.Find(entityId);
        if (vaultState == null)
        {
            return false;
        }

        var missingCollectibles = collectibleIds.Where(id => vaultState.Collectibles.All(x => x.Id != id || !x.Activated)).ToArray();
        if (missingCollectibles.Length == 0)
        {
            return true;
        }

        Logger.Verbose(entityId, $"Going to activate {missingCollectibles.Length} collectibles");

        var taskCompletionSourceByCollectibleId = new Dictionary<int, TaskCompletionSource<bool>>();
        regionConnection.Reducers.OnCheatToggleActiveCollectible += OnCheatToggleActiveCollectible;

        foreach (var collectibleId in missingCollectibles)
        {
            regionConnection.Reducers.CheatToggleActiveCollectible(new CheatToggleActiveCollectibleRequest
            {
                OwnerEntityId = entityId,
                ItemDeedId = collectibleId
            });

            taskCompletionSourceByCollectibleId.Add(collectibleId, new TaskCompletionSource<bool>());
        }

        var results = await Task.WhenAll(taskCompletionSourceByCollectibleId.Values.Select(x => x.Task));
        regionConnection.Reducers.OnCheatToggleActiveCollectible -= OnCheatToggleActiveCollectible;

        return results.All(x => x);

        void OnCheatToggleActiveCollectible(ReducerEventContext eventContext, CheatToggleActiveCollectibleRequest request)
        {
            if (request.OwnerEntityId == entityId)
            {
                ProcessReducerHandler(eventContext, taskCompletionSourceByCollectibleId[request.ItemDeedId]);
            }
        }
    }

    public async Task<bool> Teleport(FloatHexTile destination)
    {
        var taskCompletionSource = new TaskCompletionSource<bool>();

        regionConnection.Reducers.CheatTeleportFloat(new CheatTeleportFloatRequest
        {
            PlayerEntityId = entityId,
            Destination = destination.ToFloatOffsetCoordinates()
        });
        regionConnection.Reducers.OnCheatTeleportFloat += Reducers_OnCheatTeleportFloat;

        var result = await taskCompletionSource.Task;
        regionConnection.Reducers.OnCheatTeleportFloat -= Reducers_OnCheatTeleportFloat;

        return result;

        void Reducers_OnCheatTeleportFloat(ReducerEventContext eventContext, CheatTeleportFloatRequest cheatTeleportFloatRequest) => ProcessReducerHandler(eventContext, taskCompletionSource);
    }

    public async Task<bool> SetUsername(string username)
    {
        var taskCompletionSource = new TaskCompletionSource<bool>();

        globalConnection.Reducers.PlayerSetName(new BitCraft.Global.PlayerSetNameRequest { Username = username });
        globalConnection.Reducers.OnPlayerSetName += Reducers_OnPlayerSetName;

        var result = await taskCompletionSource.Task;
        globalConnection.Reducers.OnPlayerSetName -= Reducers_OnPlayerSetName;

        return result;

        void Reducers_OnPlayerSetName(BitCraft.Global.ReducerEventContext eventContext, BitCraft.Global.PlayerSetNameRequest playerSetNameRequest) => ProcessReducerHandler(eventContext, taskCompletionSource);
    }

    #endregion

    #region Extracting

    private ResourceState FindAdjacentResource(FloatHexTile playerLocation, int[] resourceDescriptionIds)
    {
        foreach (var smallHexTile in SmallHexTile.CoordinatesInRadius(playerLocation.ParentSmallTile, 1))
        {
            if (!FootprintTileState.TryGetFootprintsOnLocation(smallHexTile, out var footprints))
            {
                continue;
            }

            foreach (var footprint in footprints)
            {
                var resourceState = regionConnection.Db.ResourceState.EntityId.Find(footprint.OwnerEntityId);
                if (resourceState != null && resourceDescriptionIds.Contains(resourceState.ResourceId))
                {
                    return resourceState;
                }
            }
        }

        return null;
    }

    private ResourceState FindNearestResource(FloatHexTile playerLocation, int resourceDescId)
    {
        var minDistance = float.MaxValue;
        ResourceState nearestResource = null;

        foreach (var resourceState in regionConnection.Db.ResourceState.ResourceId.Filter(resourceDescId))
        {
            var locationState = regionConnection.Db.LocationState.EntityId.Find(resourceState.EntityId);
            if (locationState == null)
            {
                continue;
            }

            var distance = playerLocation.DistanceTo(locationState.SmallHexTileCoordinates);

            if (distance < minDistance)
            {
                minDistance = distance;
                nearestResource = resourceState;
            }
        }

        return nearestResource;
    }

    private float CalculateExtractDuration(ExtractionRecipeDesc extractionRecipeDesc)
    {
        var stats = regionConnection.Db.CharacterStatsState.EntityId.Find(entityId);
        var skillSpeed = stats?.GetSkillSpeed(extractionRecipeDesc.GetSkillType()) ?? 1f;
        var gatherSpeed = stats?.GetStat(CharacterStatType.GatheringSpeed) ?? 1f;
        var gatherTimeMultiplier = 1f / (skillSpeed + gatherSpeed - 1f);
        var duration = extractionRecipeDesc.TimeRequirement * gatherTimeMultiplier;

        return duration;
    }

    public async Task<ResourceState> MoveToNearestResourceAsync(int[] resourceDescIds)
    {
        var resourceState = FindAdjacentResource(Pathfinder.LocalFloatCoordinates, resourceDescIds);
        if (resourceState != null)
        {
            return resourceState;
        }

        var randomResourceDescId = resourceDescIds[Random.Shared.Next(0, resourceDescIds.Length)];

        resourceState = FindNearestResource(Pathfinder.LocalFloatCoordinates, randomResourceDescId);
        if (resourceState == null)
        {
            return null;
        }

        var locationState = regionConnection.Db.LocationState.EntityId.Find(resourceState.EntityId);
        if (locationState == null)
        {
            return null;
        }

        var footprint = resourceState.Footprint(regionConnection, locationState.SmallHexTileCoordinates);
        if (!await Pathfinder.MoveToFootprint(footprint, false))
        {
            return null;
        }

        return resourceState;
    }

    public async Task<bool> ExtractAsync(ResourceState resourceState, ExtractionRecipeDesc extractionRecipeDesc)
    {
        var resourceName = regionConnection.Db.ResourceDesc.Id.Find(resourceState.ResourceId)?.Name;
        if (resourceName != null)
        {
            Logger.Verbose(entityId, $"Going to extract resource with name: {resourceName}");
        }

        var cancellationTokenSource = new CancellationTokenSource();
        var taskCompletionSource = new TaskCompletionSource<bool>();
        var request = new PlayerExtractRequest
        {
            RecipeId = extractionRecipeDesc.Id,
            TargetEntityId = resourceState.EntityId
        };

        regionConnection.Reducers.OnExtractStart += OnExtractStart;
        regionConnection.Reducers.OnExtract += OnExtract;

        var result = await CallReducerWithStart(
            () => regionConnection.Reducers.ExtractStart(request),
            () => regionConnection.Reducers.Extract(request),
            TimeSpan.FromSeconds(CalculateExtractDuration(extractionRecipeDesc)),
            cancellationTokenSource,
            taskCompletionSource);

        regionConnection.Reducers.OnExtractStart -= OnExtractStart;
        regionConnection.Reducers.OnExtract -= OnExtract;

        return result;

        void OnExtractStart(ReducerEventContext eventContext, PlayerExtractRequest playerExtractRequest) => ProcessStartReducerHandler(eventContext, cancellationTokenSource);
        void OnExtract(ReducerEventContext eventContext, PlayerExtractRequest playerExtractRequest) => ProcessReducerHandler(eventContext, taskCompletionSource);
    }

    #endregion

    #region Crafting

    private BuildingState FindAdjacentBuilding(FloatHexTile playerLocation, int[] buildingDescriptionIds)
    {
        foreach (var smallHexTile in SmallHexTile.CoordinatesInRadius(playerLocation.ParentSmallTile, 1))
        {
            if (!FootprintTileState.TryGetFootprintsOnLocation(smallHexTile, out var footprints))
            {
                continue;
            }

            foreach (var footprint in footprints)
            {
                var buildingState = regionConnection.Db.BuildingState.EntityId.Find(footprint.OwnerEntityId);
                if (buildingState != null && buildingDescriptionIds.Contains(buildingState.BuildingDescriptionId))
                {
                    return buildingState;
                }
            }
        }

        return null;
    }

    private BuildingState FindNearestBuilding(FloatHexTile playerLocation, int[] buildingDescIds)
    {
        var minDistance = float.MaxValue;
        BuildingState nearestBuilding = null;

        foreach (var buildingDescId in buildingDescIds)
        {
            foreach (var building in regionConnection.Db.BuildingState.BuildingDescriptionId.Filter(buildingDescId))
            {
                var locationState = regionConnection.Db.LocationState.EntityId.Find(building.EntityId);
                if (locationState == null)
                {
                    continue;
                }

                var distance = playerLocation.DistanceTo(locationState.SmallHexTileCoordinates);
                if (distance < minDistance)
                {
                    minDistance = distance;
                    nearestBuilding = building;
                }
            }
        }

        return nearestBuilding;
    }

    private float CalculateCraftDuration(CraftingRecipeDesc craftingRecipeDesc)
    {
        var stats = regionConnection.Db.CharacterStatsState.EntityId.Find(entityId);
        var skillSpeed = stats?.GetSkillSpeed(craftingRecipeDesc.GetSkillType()) ?? 1f;
        var craftingSpeed = stats?.GetStat(CharacterStatType.GatheringSpeed) ?? 1f;
        var craftTimeMultiplier = 1f / (skillSpeed + craftingSpeed - 1f);
        var duration = craftingRecipeDesc.TimeRequirement * craftTimeMultiplier;

        return duration;
    }

    public async Task<BuildingState> MoveToNearestBuildingAsync(int[] buildingDescIds, int runningChance)
    {
        var buildingState = FindAdjacentBuilding(Pathfinder.LocalFloatCoordinates, buildingDescIds);
        if (buildingState != null)
        {
            return buildingState;
        }

        buildingState = FindNearestBuilding(Pathfinder.LocalFloatCoordinates, buildingDescIds);
        if (buildingState == null)
        {
            return null;
        }

        var locationState = regionConnection.Db.LocationState.EntityId.Find(buildingState.EntityId);
        if (locationState == null)
        {
            return null;
        }

        var footprint = buildingState.Footprint(regionConnection, locationState.SmallHexTileCoordinates);
        var isRunning = Random.Shared.Next(0, 100) < runningChance;
        if (!await Pathfinder.MoveToFootprint(footprint, isRunning))
        {
            return null;
        }

        return buildingState;
    }

    public async Task<bool> CraftCollectAllAsync(ulong buildingEntityId)
    {
        Logger.Verbose(entityId, $"Going to collect all crafts for building with entityId: {buildingEntityId}");

        var taskCompletionSource = new TaskCompletionSource<bool>();

        regionConnection.Reducers.OnCraftCollectAll += OnCraftCollectAll;
        regionConnection.Reducers.CraftCollectAll(new PlayerCraftCollectAllRequest { BuildingEntityId = buildingEntityId });

        var result = await taskCompletionSource.Task;
        regionConnection.Reducers.OnCraftCollectAll -= OnCraftCollectAll;

        return result;

        void OnCraftCollectAll(ReducerEventContext eventContext, PlayerCraftCollectAllRequest craftCollectAllRequest) => ProcessReducerHandler(eventContext, taskCompletionSource);
    }

    public async Task<bool> CraftContinueAsync(CraftingRecipeDesc craftingRecipeDesc, ProgressiveActionState progressiveActionState)
    {
        Logger.Verbose(entityId, $"Going to continue crafting recipe with name: {craftingRecipeDesc.GetRecipeName(regionConnection)} ({progressiveActionState.Progress}/{craftingRecipeDesc.ActionsRequired * progressiveActionState.CraftCount})");

        var cancellationTokenSource = new CancellationTokenSource();
        var taskCompletionSource = new TaskCompletionSource<bool>();
        var request = new PlayerCraftContinueRequest { ProgressiveActionEntityId = progressiveActionState.EntityId };

        regionConnection.Reducers.OnCraftContinueStart += OnCraftContinueStart;
        regionConnection.Reducers.OnCraftContinue += OnCraftContinue;

        var result = await CallReducerWithStart(
            () => regionConnection.Reducers.CraftContinueStart(request),
            () => regionConnection.Reducers.CraftContinue(request),
            TimeSpan.FromSeconds(CalculateCraftDuration(craftingRecipeDesc)),
            cancellationTokenSource,
            taskCompletionSource);

        regionConnection.Reducers.OnCraftContinueStart -= OnCraftContinueStart;
        regionConnection.Reducers.OnCraftContinue -= OnCraftContinue;

        return result;

        void OnCraftContinueStart(ReducerEventContext eventContext, PlayerCraftContinueRequest playerCraftContinueRequest) => ProcessStartReducerHandler(eventContext, cancellationTokenSource);
        void OnCraftContinue(ReducerEventContext eventContext, PlayerCraftContinueRequest playerCraftContinueRequest) => ProcessReducerHandler(eventContext, taskCompletionSource);
    }

    public async Task<bool> CraftStartAsync(BuildingState buildingState, CraftingRecipeDesc craftingRecipeDesc, int count)
    {
        Logger.Verbose(entityId, $"Going to start {count} crafts of recipe with name: {craftingRecipeDesc.GetRecipeName(regionConnection)}");

        var cancellationTokenSource = new CancellationTokenSource();
        var taskCompletionSource = new TaskCompletionSource<bool>();
        var request = new PlayerCraftInitiateRequest
        {
            RecipeId = craftingRecipeDesc.Id,
            BuildingEntityId = buildingState.EntityId,
            Count = count,
        };

        regionConnection.Reducers.OnCraftInitiateStart += OnCraftInitiateStart;
        regionConnection.Reducers.OnCraftInitiate += OnCraftInitiate;

        var result = await CallReducerWithStart(
            () => regionConnection.Reducers.CraftInitiateStart(request),
            () => regionConnection.Reducers.CraftInitiate(request),
            TimeSpan.FromSeconds(CalculateCraftDuration(craftingRecipeDesc)),
            cancellationTokenSource,
            taskCompletionSource);

        regionConnection.Reducers.OnCraftInitiateStart -= OnCraftInitiateStart;
        regionConnection.Reducers.OnCraftInitiate -= OnCraftInitiate;

        return result;

        void OnCraftInitiateStart(ReducerEventContext eventContext, PlayerCraftInitiateRequest playerCraftInitiateRequest) => ProcessStartReducerHandler(eventContext, cancellationTokenSource);
        void OnCraftInitiate(ReducerEventContext eventContext, PlayerCraftInitiateRequest playerCraftInitiateRequest) => ProcessReducerHandler(eventContext, taskCompletionSource);
    }

    #endregion

    #region Building

    private ProjectSiteState FindAdjacentProjectSite(FloatHexTile playerLocation, int[] constructionRecipeDescIds)
    {
        foreach (var smallHexTile in SmallHexTile.CoordinatesInRadius(playerLocation.ParentSmallTile, 1))
        {
            if (!FootprintTileState.TryGetFootprintsOnLocation(smallHexTile, out var footprints))
            {
                continue;
            }

            foreach (var footprint in footprints)
            {
                var projectSiteState = regionConnection.Db.ProjectSiteState.EntityId.Find(footprint.OwnerEntityId);
                if (projectSiteState != null && constructionRecipeDescIds.Contains(projectSiteState.ConstructionRecipeId))
                {
                    return projectSiteState;
                }
            }
        }

        return null;
    }

    private ProjectSiteState FindNearestProjectSite(FloatHexTile playerLocation, int[] constructionRecipeDescIds)
    {
        var minDistance = float.MaxValue;
        ProjectSiteState nearestProjectSite = null;

        foreach (var projectSite in regionConnection.Db.ProjectSiteState.Iter())
        {
            if (!constructionRecipeDescIds.Contains(projectSite.ConstructionRecipeId))
            {
                continue;
            }

            var locationState = regionConnection.Db.LocationState.EntityId.Find(projectSite.EntityId);
            if (locationState == null)
            {
                continue;
            }

            var distance = playerLocation.DistanceTo(locationState.SmallHexTileCoordinates);
            if (distance < minDistance)
            {
                minDistance = distance;
                nearestProjectSite = projectSite;
            }
        }

        return nearestProjectSite;
    }

    private bool TryFindRandomBuildLocation(FloatHexTile playerLocation, ConstructionRecipeDesc constructionRecipeDesc, out List<(SmallHexTile, FootprintType)> footprint)
    {
        var buildingDesc = regionConnection.Db.BuildingDesc.Id.Find(constructionRecipeDesc.BuildingDescriptionId);
        if (buildingDesc == null)
        {
            footprint = null;
            return false;
        }

        var attempts = 0;
        while (attempts < 5)
        {
            var center = GetRandomDestination(playerLocation.ParentSmallTile, 10, 20);

            footprint = buildingDesc.Footprint.Select(footprintTile => (new SmallHexTile(center.Coordinates.X + footprintTile.X, center.Coordinates.Z + footprintTile.Z, center.Dimension),
                                                                        footprintTile.FootprintType)).ToList();

            if (buildingDesc.Footprint.All(footprintTile => CanBuildOnFootprintTile(center, new SmallHexTile(center.Coordinates.X + footprintTile.X, center.Coordinates.Z + footprintTile.Z, center.Dimension))))
            {
                return true;
            }

            attempts++;
        }

        footprint = null;
        return false;
    }

    private bool CanBuildOnFootprintTile(SmallHexTile center, SmallHexTile tile)
    {
        if (FootprintTileState.TryGetFootprintsOnLocation(tile, out _))
        {
            return false;
        }

        if (!CanBuildInBiome(center.ParentLargeTile))
        {
            return false;
        }

        var (tileElevation, tileWaterLevel) = TerrainChunks.GetElevationAndWaterLevelShort(tile.ParentLargeTile);
        if (tileWaterLevel > tileElevation)
        {
            return false;
        }

        var centerElevation = TerrainChunks.GetElevation(center.ParentLargeTile);

        return centerElevation == tileElevation;
    }

    private List<PocketKey> GetProjectSiteAddMaterialsPockets(ConstructionRecipeDesc constructionRecipeDesc)
    {
        var inventory = regionConnection.Db.InventoryState.OwnerEntityId.Filter(entityId).First(x => x.InventoryIndex == 0);
        var pockets = inventory.ExtractPockets(constructionRecipeDesc.ConsumedItemStacks.Select(x => (ItemStack)x), entityId);

        if (constructionRecipeDesc.ConsumedCargoStacks.FirstOrDefault(s => s.ItemId == inventory.Pockets[inventory.CargoIndex].Contents?.ItemId) != null)
        {
            pockets.Add(new PocketKey
            {
                InventoryEntityId = inventory.EntityId,
                PocketIndex = inventory.CargoIndex,
            });
        }

        return pockets;
    }

    private float CalculateBuildDuration(ConstructionRecipeDesc constructionRecipeDesc)
    {
        var stats = regionConnection.Db.CharacterStatsState.EntityId.Find(entityId);
        var skillSpeed = stats?.GetSkillSpeed(constructionRecipeDesc.GetSkillType()) ?? 1f;
        var buildSpeed = stats?.GetStat(CharacterStatType.BuildingSpeed) ?? 1f;
        var buildTimeMultiplier = 1f / (skillSpeed + buildSpeed - 1f);
        var duration = constructionRecipeDesc.TimeRequirement * buildTimeMultiplier;

        return duration;
    }

    public async Task<ProjectSiteState> MoveToNearestProjectSiteAsync(int[] constructionRecipeDescIds)
    {
        var projectSiteState = FindAdjacentProjectSite(Pathfinder.LocalFloatCoordinates, constructionRecipeDescIds);
        if (projectSiteState != null)
        {
            return projectSiteState;
        }

        projectSiteState = FindNearestProjectSite(Pathfinder.LocalFloatCoordinates, constructionRecipeDescIds);
        if (projectSiteState == null)
        {
            return null;
        }

        var locationState = regionConnection.Db.LocationState.EntityId.Find(projectSiteState.EntityId);
        if (locationState == null)
        {
            return null;
        }

        var footprint = projectSiteState.Footprint(regionConnection, locationState.SmallHexTileCoordinates);
        if (!await Pathfinder.MoveToFootprint(footprint, false))
        {
            return null;
        }

        return projectSiteState;
    }

    public async Task<SmallHexTile> MoveToNearestFreeBuildLocationAsync(ConstructionRecipeDesc constructionRecipeDesc)
    {
        if (!TryFindRandomBuildLocation(Pathfinder.LocalFloatCoordinates, constructionRecipeDesc, out var footprint))
        {
            return default;
        }

        if (!await Pathfinder.MoveToFootprint(footprint, false))
        {
            return default;
        }

        return footprint[0].Item1;
    }

    public async Task<bool> ProjectSitePlaceAsync(SmallHexTile location, ConstructionRecipeDesc constructionRecipeDesc)
    {
        Logger.Verbose(entityId, $"Going to place project with name: {constructionRecipeDesc.Name} at: {location}");

        var taskCompletionSource = new TaskCompletionSource<bool>();

        regionConnection.Reducers.OnProjectSitePlace += OnProjectSitePlace;
        regionConnection.Reducers.ProjectSitePlace(new PlayerProjectSitePlaceRequest
        {
            Coordinates = location,
            FacingDirection = 0,
            ConstructionRecipeId = constructionRecipeDesc.Id,
            ResourcePlacementRecipeId = 0
        });

        var result = await taskCompletionSource.Task;
        regionConnection.Reducers.OnProjectSitePlace -= OnProjectSitePlace;

        return result;

        void OnProjectSitePlace(ReducerEventContext eventContext, PlayerProjectSitePlaceRequest playerProjectSitePlaceRequest) => ProcessReducerHandler(eventContext, taskCompletionSource);
    }

    public async Task<bool> ProjectSiteAddMaterialsAsync(ProjectSiteState projectSiteState, ConstructionRecipeDesc constructionRecipeDesc)
    {
        if (projectSiteState.Items.Count > 0 || projectSiteState.Cargos.Count > 0)
        {
            return true;
        }

        Logger.Verbose(entityId, $"Going to add materials for project with name: {constructionRecipeDesc.Name}");

        var itemStacks = constructionRecipeDesc.ConsumedItemStacks.Select(x => new ItemStack(x.ItemId, x.Quantity, x.ItemType, null)).ToArray();
        if (!await CheatItemsAsync(itemStacks))
        {
            return false;
        }

        var taskCompletionSource = new TaskCompletionSource<bool>();

        regionConnection.Reducers.OnProjectSiteAddMaterials += OnProjectSiteAddMaterials;
        regionConnection.Reducers.ProjectSiteAddMaterials(new PlayerProjectSiteAddMaterialsRequest
        {
            OwnerEntityId = projectSiteState.EntityId,
            Pockets = GetProjectSiteAddMaterialsPockets(constructionRecipeDesc)
        });

        var result = await taskCompletionSource.Task;
        regionConnection.Reducers.OnProjectSiteAddMaterials -= OnProjectSiteAddMaterials;

        return result;

        void OnProjectSiteAddMaterials(ReducerEventContext eventContext, PlayerProjectSiteAddMaterialsRequest playerProjectSiteAddMaterialsRequest) => ProcessReducerHandler(eventContext, taskCompletionSource);
    }

    public async Task<bool> ProjectSiteAdvanceAsync(ProjectSiteState projectSiteState, ConstructionRecipeDesc constructionRecipeDesc)
    {
        Logger.Verbose(entityId, $"Going to advance project with name: {constructionRecipeDesc.Name} ({projectSiteState.Progress}/{constructionRecipeDesc.ActionsRequired})");

        var cancellationTokenSource = new CancellationTokenSource();
        var taskCompletionSource = new TaskCompletionSource<bool>();
        var request = new PlayerProjectSiteAdvanceProjectRequest { OwnerEntityId = projectSiteState.EntityId };

        regionConnection.Reducers.OnProjectSiteAdvanceProjectStart += OnProjectSiteAdvanceProjectStart;
        regionConnection.Reducers.OnProjectSiteAdvanceProject += OnProjectSiteAdvanceProject;

        var result = await CallReducerWithStart(
            () => regionConnection.Reducers.ProjectSiteAdvanceProjectStart(request),
            () => regionConnection.Reducers.ProjectSiteAdvanceProject(request),
            TimeSpan.FromSeconds(CalculateBuildDuration(constructionRecipeDesc)),
            cancellationTokenSource,
            taskCompletionSource);

        regionConnection.Reducers.OnProjectSiteAdvanceProjectStart -= OnProjectSiteAdvanceProjectStart;
        regionConnection.Reducers.OnProjectSiteAdvanceProject -= OnProjectSiteAdvanceProject;

        return result;

        void OnProjectSiteAdvanceProjectStart(ReducerEventContext eventContext, PlayerProjectSiteAdvanceProjectRequest playerProjectSiteAdvanceProjectRequest) => ProcessStartReducerHandler(eventContext, cancellationTokenSource);
        void OnProjectSiteAdvanceProject(ReducerEventContext eventContext, PlayerProjectSiteAdvanceProjectRequest playerProjectSiteAdvanceProjectRequest) => ProcessReducerHandler(eventContext, taskCompletionSource);
    }

    #endregion

    #region Paving

    public bool CanPaveOnTile(SmallHexTile tile, PavingTileDesc pavingTileDesc)
    {
        if (FootprintTileState.TryGetFootprintsOnLocation(tile, out _))
        {
            return false;
        }

        if (!CanBuildInBiome(tile.ParentLargeTile))
        {
            return false;
        }

        if (PavedTileState.TryGetComponentAtLocation(tile, out var pavedTileState) && pavedTileState.TileTypeId == pavingTileDesc.Id)
        {
            return false;
        }

        var (tileElevation, tileWaterLevel) = TerrainChunks.GetElevationAndWaterLevelShort(tile.ParentLargeTile);
        if (tileWaterLevel > tileElevation)
        {
            return false;
        }

        return !tile.IsSlantedCorner();
    }

    public async Task<bool> PaveAsync(SmallHexTile location, PavingTileDesc pavingTileDesc)
    {
        Logger.Verbose(entityId, $"Going to place pavement with name: {pavingTileDesc.Name} at: {location}");

        var itemStacks = pavingTileDesc.ConsumedItemStacks.Select(x => new ItemStack(x.ItemId, x.Quantity, x.ItemType, null)).ToArray();
        if (!await CheatItemsAsync(itemStacks))
        {
            return false;
        }

        var cancellationTokenSource = new CancellationTokenSource();
        var taskCompletionSource = new TaskCompletionSource<bool>();
        var request = new PlayerPavingPlaceTileRequest
        {
            Coordinates = location,
            TileTypeId = pavingTileDesc.Id
        };

        regionConnection.Reducers.OnPavingPlaceTileStart += OnPavingPlaceTileStart;
        regionConnection.Reducers.OnPavingPlaceTile += OnPavingPlaceTile;

        var result = await CallReducerWithStart(
            () => regionConnection.Reducers.PavingPlaceTileStart(request),
            () => regionConnection.Reducers.PavingPlaceTile(request),
            TimeSpan.FromSeconds(pavingTileDesc.PavingDuration),
            cancellationTokenSource,
            taskCompletionSource);

        regionConnection.Reducers.OnPavingPlaceTileStart -= OnPavingPlaceTileStart;
        regionConnection.Reducers.OnPavingPlaceTile -= OnPavingPlaceTile;

        return result;

        void OnPavingPlaceTileStart(ReducerEventContext eventContext, PlayerPavingPlaceTileRequest pavingPlaceTileRequest) => ProcessStartReducerHandler(eventContext, cancellationTokenSource);
        void OnPavingPlaceTile(ReducerEventContext eventContext, PlayerPavingPlaceTileRequest pavingPlaceTileRequest) => ProcessReducerHandler(eventContext, taskCompletionSource);
    }

    #endregion

    #region Region Teleporting

    public async Task<bool> WaystoneTeleportAsync(BuildingState origin, BuildingState destination)
    {
        Logger.Verbose(entityId, $"Going to waystone teleport from {origin.EntityId} to {origin.EntityId}");

        var cancellationTokenSource = new CancellationTokenSource();
        var taskCompletionSource = new TaskCompletionSource<bool>();
        var request = new PlayerTeleportWaystoneRequest
        {
            EntityIdFrom = origin.EntityId,
            EntityIdTo = destination.EntityId
        };

        regionConnection.Reducers.OnPlayerTeleportWaystoneStart += OnPlayerTeleportWaystoneStart;
        regionConnection.Reducers.OnPlayerTeleportWaystone += OnPlayerTeleportWaystone;

        var result = await CallReducerWithStart(
            () => regionConnection.Reducers.PlayerTeleportWaystoneStart(request),
            () => regionConnection.Reducers.PlayerTeleportWaystone(request),
            TimeSpan.FromSeconds(regionConnection.Db.ParametersDesc.Version.Find(0)!.TeleportChannelTimeWaystone),
            cancellationTokenSource,
            taskCompletionSource);

        regionConnection.Reducers.OnPlayerTeleportWaystoneStart -= OnPlayerTeleportWaystoneStart;
        regionConnection.Reducers.OnPlayerTeleportWaystone -= OnPlayerTeleportWaystone;

        return result;

        void OnPlayerTeleportWaystoneStart(ReducerEventContext eventContext, PlayerTeleportWaystoneRequest playerTeleportWaystoneRequest) => ProcessStartReducerHandler(eventContext, cancellationTokenSource);
        void OnPlayerTeleportWaystone(ReducerEventContext eventContext, PlayerTeleportWaystoneRequest playerTeleportWaystoneRequest) => ProcessReducerHandler(eventContext, taskCompletionSource);
    }

    #endregion
}