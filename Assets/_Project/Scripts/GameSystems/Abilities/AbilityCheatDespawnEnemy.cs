using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityCheatDespawnEnemy : AbilityBase
{
    public override string Title => $"[GM] Despawn {EnemyState.Description?.Name} !!!";

    private ulong EnemyEntityId { get; set; }
    private EnemyState EnemyState => EnemyState.Get(EnemyEntityId);


    public AbilityCheatDespawnEnemy(ulong enemyEntityId)
    {
        EnemyEntityId = enemyEntityId;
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

        if (EnemyState == null)
        {
            // Not a enemy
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
        RequestManager.Shared.CheatRemoveEntityEnemy(EnemyEntityId);
#endif
    }
    public override ContextualEntry ToContextual()
    {
        // Above debug options, below everything else
        return CreateContextual(priority: -50);
    }

}