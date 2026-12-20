using BitCraft;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Collections.Generic;
using System.Linq;

public class AbilityPlayerOpenTrade : AbilityBase
{
    public override string Title => $"Trade with {{0}} ({{1}})|~{I18N.DontLocalize(CensoredUserName)}|~{PlayerState.Level}";

    private ulong PlayerEntityId { get; set; }

    private string CensoredUserName => PlayerUsernameState.Get(PlayerEntityId).CensoredUsername;

    private PlayerState PlayerState => PlayerState.Get(PlayerEntityId);

    public AbilityPlayerOpenTrade(ulong playerEntityId)
    {
        PlayerEntityId = playerEntityId;
    }

    public override bool IsEnabled()
    {
        if (PlayerEntityId == Player.LocalEntityId || PlayerState == null)
        {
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
        if (SpacetimeService.global.Db.BlockedPlayerState.OwnerBlockedEntityId.Filter((PlayerEntityId, Player.LocalEntityId)).FirstOrDefault() != null)
        {
            // Not in Evaluate() to avoid showing the player that the target blocked them until the last moment
            UIState.ShowBannerNotification("You cannot trade with a player that blocked you", NotificationSeverity.ActionDenied);
        }
        else
        {
            RequestManager.Shared.PlayerInitiateTradeSession(PlayerEntityId);
            PlayerActionController.Shared.SelectCell(null);
        }
    }
    public override ContextualEntry ToContextual()
    {
        return CreateContextual(priority: -440);
    }
}