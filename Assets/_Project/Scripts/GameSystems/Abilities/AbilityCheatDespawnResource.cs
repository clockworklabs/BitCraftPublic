using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityCheatDespawnResource : AbilityBase
{
    public override string Title => $"[GM] Despawn {ResourceDesc.Get(ResourceState?.ResourceId ?? 0)?.Name} !!!";

    private ulong ResourceEntityId { get; set; }
    private ResourceState ResourceState => ResourceState.Get(ResourceEntityId);


    public AbilityCheatDespawnResource(ulong resourceEntityId)
    {
        ResourceEntityId = resourceEntityId;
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

        if (ResourceState == null)
        {
            // Not a resource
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
        RequestManager.Shared.CheatRemoveEntityResource(ResourceEntityId);
#endif
    }
    public override ContextualEntry ToContextual()
    {
        // Above debug options, below everything else
        return CreateContextual(priority: -60);
    }

}