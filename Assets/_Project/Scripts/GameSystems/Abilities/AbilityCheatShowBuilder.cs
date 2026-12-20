using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using RishUI.MemoryManagement;

public class AbilityCheatShowBuilder : AbilityBase
{
    public override string Title => $"[GM] Show Builder";

    private BuildingState BuildingState => BuildingState.Get(BuildingEntityId);

    private ulong BuildingEntityId { get; set; }

    public AbilityCheatShowBuilder(ulong buildingEntityId)
    {
        BuildingEntityId = buildingEntityId;
    }

    public override bool IsEnabled()
    {
#if BITCRAFT_PRODUCTION
        return false;
#else
        if (CheatModes.IsGameMaster == false)
        {
            return false;
        }

        if (BuildingState == null)
        {
            // Not a building
            return false;
        }

        return true;
#endif
    }


    public override bool Evaluate(out string errorMessage)
    {
        errorMessage = "";
#if BITCRAFT_PRODUCTION
        return false;
#else
        if (!IsEnabled())
        {
            return false;
        }

        return true;
#endif
    }

    protected override void Execute()
    {
#if !BITCRAFT_PRODUCTION
        var player = BuildingState?.ConstructedByPlayerEntityId ?? 0;
        if (player != 0)
        {
            ShowBuilder(player);
        }
#endif
    }

    private async void ShowBuilder(ulong playerEntityId)
    {
        var result = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = '{playerEntityId}'").SetTimeout(5000);
        string playerName = null;
        if (result.success && result.result.Length > 0)
        {
            playerName = result.result[0].Username;
        }

        using (ManagedContext.New())
        {
            UIState.ShowTakeover(new SimpleTakeover
            {
                message = playerName != null ? $"This building was constructed by {{0}} entityId = {{1}}|~{playerName}|~{playerEntityId}" : $"Could not find a player for entityId {{0}}|~{playerEntityId}",
                submitText = "OK"
            });
        }
    }
    public override ContextualEntry ToContextual()
    {
        // Above debug options, below everything else
        return CreateContextual(priority: -20);
    }

}