using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;
using System.Collections.Generic;

public class AbilityOpenChest : AbilityBase
{
    public override string Title => $"Open Chest";

    private ulong LootChestEntityId { get; set; }

    private LootChestState LootChestState => LootChestState.Get(LootChestEntityId);

    protected override float ActivationRange => 1f;

    protected override FloatHexTile Target => (FloatHexTile)LocationState.Get(LootChestEntityId).SmallHexTileCoordinates;

    public AbilityOpenChest(ulong lootchestEntityId)
    {
        LootChestEntityId = lootchestEntityId;
    }

    public override bool IsEnabled()
    {
        if (LootChestState == null)
        {
            // Not an lootchest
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
        PlayerActionController.Shared.CancelMoveInstant();
        UIState.OpenInterior(LootChestEntityId);
        PlayerActionController.Shared.SelectCell(null);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: 1000);
    }

}