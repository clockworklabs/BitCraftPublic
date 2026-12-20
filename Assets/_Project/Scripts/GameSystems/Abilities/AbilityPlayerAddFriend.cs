using BitCraft;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Collections.Generic;
using System.Linq;

public class AbilityPlayerAddFriend : AbilityBase
{
    public override string Title => $"Add {{0}} to Friends|~{I18N.DontLocalize(CensoredUserName)}";

    private ulong PlayerEntityId { get; set; }

    private string CensoredUserName => PlayerUsernameState.Get(PlayerEntityId).CensoredUsername;

    private PlayerState PlayerState => PlayerState.Get(PlayerEntityId);

    public AbilityPlayerAddFriend(ulong playerEntityId)
    {
        PlayerEntityId = playerEntityId;
    }

    public override bool IsEnabled()
    {
        if (PlayerEntityId == Player.LocalEntityId || PlayerState == null)
        {
            return false;
        }

        if (SpacetimeService.global.Db.FriendsState.OwnerFriendEntityId.Filter((Player.LocalEntityId, PlayerEntityId)).Any())
        {
            // Already a friend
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
        SpacetimeService.global.Reducers.AddFriend(PlayerEntityId);
    }
    public override ContextualEntry ToContextual()
    {
        return CreateContextual(priority: -420);
    }
}