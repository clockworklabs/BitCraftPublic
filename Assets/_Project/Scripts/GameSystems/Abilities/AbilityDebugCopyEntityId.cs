using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using UnityEngine;

public class AbilityDebugCopyEntityId : AbilityBase
{
    public override string Title => $"{{0}} - {{1}}|~{_entityType}|~{EntityId}";
    private string _entityType { get; set; }

    private ulong EntityId { get; set; }

    public AbilityDebugCopyEntityId(string entityType, ulong entityId)
    {
        _entityType = entityType;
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
        GUIUtility.systemCopyBuffer = EntityId.ToString();
#endif
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(priority: -2);
    }
}