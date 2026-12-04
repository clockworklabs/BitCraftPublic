using BitCraft;
using BitCraft.UI.Randy;

public class AbilityDebugShowFootprint : AbilityBase
{
    public override string Title => "Show Footprint";

    private ulong EntityId { get; set; }

    public AbilityDebugShowFootprint(ulong entityId)
    {
        EntityId = entityId;
    }

    public override bool IsEnabled()
    {
#if BITCRAFT_PRODUCTION
        return false;
#else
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
        FootprintRenderer.DebugShowEntityFootprint(EntityId);
#endif
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(priority: -3);
    }


}