using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityRead : AbilityPocketBase
{
    public override string Title => "Read";

    public AbilityRead(int pocketIndex, ulong owningInventoryEntityId)
    {
        PocketIndex = pocketIndex;
        OwningInventoryEntityId = owningInventoryEntityId;
    }

    public override bool IsEnabled()
    {
        if (ItemId == 0)
        {
            return false;
        }

        if (OwningInventoryEntityId != Player.Local.Inventory.EntityId)
        {
            // Not in player inventory
            return false;
        }
        if (IsCargo)
        {
            // Cargos can't be deeds or knowledge scrolls
            return false;
        }

        if (KnowledgeScrollDesc.Get(ItemId) == null)
        {
            // Not a knowledge to learn
            return false;
        }

        return true;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            // This should not ever be printed as the IsEnabled() should filter out this option
            errorMessage = "You can't do that";
            return false;
        }

        if (!Player.Local.State.CanRead())
        {
            errorMessage = "You haven't learned to read yet";
            return false;
        }

        if (KnowledgeScrollDesc.TryGet(ItemId, out var knowledge))
        {
            if (knowledge.SecondaryKnowledgeId != 0 && Discovery.AcquiredSecondaryKnowledge(knowledge.SecondaryKnowledgeId))
            {
                errorMessage = "You already know this lore";
                return false;
            }
        }

        errorMessage = null;
        return true;
    }

    protected override void Execute()
    {
        LocalPlayerAction.ReadItem(PocketIndex);
        UIState.Open(ModalType.Compendium, new CompendiumModalProps
        {
            initialTab = CompendiumModal.Tab.Knowledge,
            initialSelectedEntityId = ItemId
        });
    }

    public override void RegisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
    }

    public override void UnregisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
    }

    private void OnInventoryUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
    {
        if (newValue.EntityId != OwningInventoryEntityId)
        {
            return;
        }
        OnUpdated?.Invoke();
    }

}