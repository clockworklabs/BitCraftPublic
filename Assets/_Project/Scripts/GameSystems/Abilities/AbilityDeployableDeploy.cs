using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;

public class AbilityDeployableDeploy : AbilityBase
{
    public override string Title => $"Deploy {{0}} to Vault|~{DeployableDesc.Name}";

    private int CollectibleId { get; set; }
    /*
    private DeployableStateV2 DeployableStateV2 => DeployableStateV2.Get(DeployableEntityId);

    protected override FloatHexTile Target => MobileEntityState.Get(DeployableEntityId).Location;

    protected override float ActivationRange => 1;
    */

    private DeployableDesc DeployableDesc => DeployableDesc.GetFromCollectible(CollectibleId);

    public AbilityDeployableDeploy(int collectibleId)
    {
        CollectibleId = collectibleId;
    }

    public override bool IsEnabled()
    {
        if (DeployableDesc == null)
        {
            // Not a deployable
            return false;
        }

        return true;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "You can't do that";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        Player.Local.StopMove();
        var vaultIndex = SpacetimeService.conn.Db.VaultState.EntityId.Find(Player.LocalEntityId).Collectibles.FindIndex(c => c.Id == CollectibleId);
        var dir = HexDirectionExtensions.FromEulerForTiles(Player.Local.transform.eulerAngles);
        RequestManager.Shared.DeployDeployable(vaultIndex, Player.Local.SmallHexTileCoordinates, dir);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: 1000);
    }
}