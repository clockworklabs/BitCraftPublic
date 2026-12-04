using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityCompendium : AbilityPocketBase
{
    // Note: Compendium can be opened from outside the ability in UI/Main/Game/EntitiesFrames/...
    // Todo: Implement abilities there?

    public override string Title => "Open in Compendium";

    private ulong EntityId { get; set; }


    public AbilityCompendium(int pocketIndex, ulong owningInventoryEntityId, UIPocketKey.Type pocketType)
    {
        PocketIndex = pocketIndex;
        OwningInventoryEntityId = owningInventoryEntityId;
        PocketType = pocketType;
    }

    public AbilityCompendium(ulong entityId)
    {
        EntityId = entityId;
        PocketType = UIPocketKey.Type.None;
    }

    public override bool IsEnabled()
    {
        if (!OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.CompendiumWindow))
        {
            return false;
        }
        if (EntityId == 0)
        {
            return false;
        }

        if (ResourceState.TryGet(EntityId, out var resource))
        {
            return resource.Resource.CompendiumEntry;
        }
        if (BuildingState.TryGet(EntityId, out var building))
        {
            return building.Description.ShowInCompendium;
        }
        if (ProjectSiteState.TryGet(EntityId, out var projectSite))
        {
            return true; // by default, all project sites are compendium-friendly
        }
        return false;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "You haven't learned to use the compendium yet";
            return false;
        }

        errorMessage = null;
        return true;
    }

    protected override void Execute()
    {
        int inspectedId = 0;
        var tab = CompendiumModal.Tab.Items;

        if (EntityId != 0)
        {
            if (ResourceState.TryGet(EntityId, out var resource))
            {
                tab = CompendiumModal.Tab.Resources;
                inspectedId = resource.ResourceId;
            }
            else if (BuildingState.TryGet(EntityId, out var building))
            {
                tab = CompendiumModal.Tab.Structures;
                inspectedId = building.BuildingDescriptionId;
            }
            else if (ProjectSiteState.TryGet(EntityId, out var projectSite))
            {
                tab = CompendiumModal.Tab.Structures;
                inspectedId = projectSite.CurrentProject.OutputId;  // that's the previous code, but will that work with plant growth projects?
            }
        }
        else
        {
            tab = CompendiumModal.Tab.Items;
            if (PocketType == UIPocketKey.Type.Equipment)
            {
                inspectedId = EquipmentState.ActiveEquipmentSlots(OwningInventoryEntityId)?[PocketIndex]?.ItemId ?? 0;
            }
            else if (PocketType == UIPocketKey.Type.DroppedInventory)
            {
                inspectedId = PocketIndex;
            }
            else
            {
                var inventory = InventoryState.Get(OwningInventoryEntityId);
                if (inventory.IsPocketCargo(PocketIndex))
                {
                    tab = CompendiumModal.Tab.Cargo;
                }
                inspectedId = inventory.Pockets[PocketIndex].Contents.ItemId;
            }
        }

        UIState.Open(ModalType.Compendium, new CompendiumModalProps
        {
            initialTab = tab,
            initialSelectedEntityId = inspectedId
        });
    }

    public override void RegisterEvents()
    {
        OnboardingFeatures.OnFeatureEnabled += OnOnboardingFeatureEnabled;
    }

    public override void UnregisterEvents()
    {
        OnboardingFeatures.OnFeatureEnabled -= OnOnboardingFeatureEnabled;
    }

    private void OnOnboardingFeatureEnabled(OnboardingFeatures.Feature feature)
    {
        if (feature == OnboardingFeatures.Feature.CompendiumWindow)
        {
            OnUpdated?.Invoke();
        }
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(priority: -200);
    }
}