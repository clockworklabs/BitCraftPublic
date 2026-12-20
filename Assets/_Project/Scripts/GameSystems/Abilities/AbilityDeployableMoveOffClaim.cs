using BitCraft;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using RishUI.MemoryManagement;
using System;

public class AbilityDeployableMoveOffClaim : AbilityBase
{
    public override string Title => $"Move {{0}} Off Claim|~{DeployableStateV2.Description.Name}";
    private ulong DeployableEntityId { get; set; }
    private DeployableStateV2 DeployableStateV2 => DeployableStateV2.Get(DeployableEntityId);

    public AbilityDeployableMoveOffClaim(ulong deployableEntityId)
    {
        DeployableEntityId = deployableEntityId;
    }

    public override bool IsEnabled()
    {
        if (DeployableStateV2 == null)
        {
            // Not a deployable
            return false;
        }

        if (SpacetimeService.global.Db.EmpireSiegeEngineState.EntityId.Find(DeployableEntityId) != null)
        {
            // Siege engines can't be moved off-claim by anyone
            return false;
        }

        var tile = MobileEntityState.Get(DeployableEntityId).Location.ParentSmallTile;
        var claimEntityId = ClaimTileState.TryGetClaimOnTile(tile);
        if (claimEntityId == 0)
        {
            // Can only offer this option if on a claim
            return false;
        }

        if (DeployableStateV2.OwnerId != Player.LocalEntityId)
        {
            var claim = ClaimState.Get(claimEntityId);
            var member = claim.GetMemberEntry(Player.LocalEntityId);
            if (member == null || !member.CoOwnerPermission)
            {
                // Only claim co-owners or deployable owner can request deployable removal
                return false;
            }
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
        using (ManagedContext.New())
        {
            UIState.ShowTakeover(new SimpleTakeover
            {
                title = "Move Off Claim",
                message = $"Are you sure you want to move '{{0}}' off claim?|~{I18N.DontLocalize(DeployableStateV2.CensoredNickname)}",
                submitText = "Yes",
                submitAction = () => RequestManager.Shared.MoveDeployableOffClaim(DeployableEntityId),
                showCancel = true
            });
        }
        PlayerActionController.Shared.SelectCell(null);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(priority: -510);
    }
}