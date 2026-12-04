using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;

public class AbilityEmote : AbilityBase
{
    public override string Title => $"{EmoteDesc.Name}";

    private int EmoteId { get; set; }

    private EmoteDesc EmoteDesc => EmoteDesc.Get(EmoteId);

    public AbilityEmote(int emoteId)
    {
        EmoteId = emoteId;
    }

    public override bool IsEnabled()
    {
        if (VaultState.Get(Player.LocalEntityId).GetCollectibleWithId(EmoteDesc.EnabledByCollectibleId) == null)
        {
            // Unknown to player
            return false;
        }

        return true;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "You don't know this emote";
            return false;
        }

        if (!EmoteDesc.AllowWhileMounted && Player.Local.Deployable != null)
        {
            errorMessage = "Cannot do this while mounted";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        if (!EmoteDesc.AllowWhileMoving)
        {
            PlayerActionController.Shared.CancelMoveInstant();
        }
        // todo, face towards cursor or target?
        RequestManager.Shared.Emote(EmoteDesc.Id, null);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: 1000);
    }
}