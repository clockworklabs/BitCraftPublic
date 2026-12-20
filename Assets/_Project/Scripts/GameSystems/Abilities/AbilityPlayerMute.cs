using BitCraft;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Collections.Generic;
using System.Linq;

public class AbilityPlayerMute : AbilityBase
{
    public override string Title => $"Mute {{0}} ({{1}})|~{I18N.DontLocalize(PlayerUsernameState.CensoredUsername)}|~{PlayerState.Level}";

    private ulong PlayerEntityId { get; set; }

    private PlayerUsernameState PlayerUsernameState => PlayerUsernameState.Get(PlayerEntityId);

    private PlayerState PlayerState => PlayerState.Get(PlayerEntityId);

    public AbilityPlayerMute(ulong playerEntityId)
    {
        PlayerEntityId = playerEntityId;
    }

    public override bool IsEnabled()
    {
        if (PlayerEntityId == Player.LocalEntityId || PlayerState == null)
        {
            return false;
        }

        if (BlockedPlayers.IsBlocked(PlayerEntityId))
        {
            // Already muted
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
        BlockedPlayers.BlockWithTakeover(PlayerEntityId);
    }
    public override ContextualEntry ToContextual()
    {
        return CreateContextual(priority: -410);
    }
}