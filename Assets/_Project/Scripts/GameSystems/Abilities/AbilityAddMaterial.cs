using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;
using System.Collections.Generic;

public class AbilityAddMaterial : AbilityBase
{
    private ulong OwningInventoryEntityId { get; set; }
    private int PocketIndex { get; set; }
    private List<ulong> OpenProjectSitesId { get; } = new();


    public override string Title => "Add Material";

    private int ItemId => InventoryState.Get(OwningInventoryEntityId)?.GetPocketContents(PocketIndex)?.ItemId ?? 0;
    private bool IsCargo => PocketIndex >= InventoryState.Get(OwningInventoryEntityId)?.CargoIndex;


    /// <param name="pocketIndex">First pocket containing a matching itemId</param>
    /// <param name="itemId">Matching pocket in inventory</param>
    public AbilityAddMaterial(int pocketIndex, ulong owningInventoryEntityId)
    {
        PocketIndex = pocketIndex;
        OwningInventoryEntityId = owningInventoryEntityId;
        OnWindowsChanged();
    }

    public override bool IsEnabled()
    {
        // Only show option if materials can indeed be added
        return OwningInventoryEntityId == (Player.Local.Inventory?.EntityId ?? 0) && Evaluate(out _);
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (PocketIndex < 0)
        {
            errorMessage = "You do not carry this item";
            return false;
        }

        var contents = Player.Local.Inventory?.GetPocketContents(PocketIndex);
        if (contents == null || contents.Quantity <= 0)
        {
            errorMessage = "You do not carry this item";
            return false;
        }

        foreach (var buildingEntityId in OpenProjectSitesId)
        {
            var projectSite = ProjectSiteState.Get(buildingEntityId);
            if (IsCargo && !projectSite.NeedsCargo(ItemId))
            {
                continue;
            }
            if (!IsCargo && !projectSite.NeedsItem(ItemId))
            {
                continue;
            }
            // Some project site require this material
            errorMessage = null;
            return true;
        }

        errorMessage = "This material is not needed";
        return false;
    }

    protected override void Execute()
    {
        var materials = new List<PocketKey> { new()
        {
            InventoryEntityId = OwningInventoryEntityId,
            PocketIndex = PocketIndex
        }};

        foreach (var buildingEntityId in OpenProjectSitesId)
        {
            var projectSite = ProjectSiteState.Get(buildingEntityId);
            if (IsCargo && !projectSite.NeedsCargo(ItemId))
            {
                continue;
            }
            if (!IsCargo && !projectSite.NeedsItem(ItemId))
            {
                continue;
            }

            RequestManager.Shared.AddProjectMaterials(buildingEntityId, materials);
            break;
        }
    }

    public override void RegisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoriesUpdate;
        UIState.OnInteriorsStateChanged += OnWindowsChanged;
    }

    public override void UnregisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoriesUpdate;
        UIState.OnInteriorsStateChanged -= OnWindowsChanged;
    }

    private void OnInventoriesUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
    {
        if (newValue.EntityId == OwningInventoryEntityId)
        {
            OnUpdated?.Invoke();
            return;
        }
    }

    private void OnWindowsChanged()
    {
        OpenProjectSitesId.Clear();
        for (int i = 0, n = UIState.InteriorsCount; i < n; i++)
        {
            var buildingEntityId = UIState.GetInterior(i);
            var projectSite = ProjectSiteState.Get(buildingEntityId);
            if (projectSite == null)
            {
                continue;
            }

            OpenProjectSitesId.Add(buildingEntityId);
        }
        OnUpdated?.Invoke();
    }

}