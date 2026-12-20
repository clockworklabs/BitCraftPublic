using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private const string StorePanelTitle = "Store";

        private partial class InteractionPanel
        {
            [RequiresManagedContext]
            private Element RenderStore(Interaction row)
            {
                if (!BuildingDesc.TryGet(Props.entityId, out var building)) return Element.Null;

                const double slotDepthUnit = 6000;
                var storage = new Children();
                foreach (var function in building.Functions)
                {
                    if (function.StorageSlots > 0)
                        storage.Add(P.Create(className: "text-center",
                            text: $"Item slots: {{0}} · Depth: {{1}}×|~{function.StorageSlots}|~{function.ItemSlotSize / slotDepthUnit:0.##}"));

                    if (function.CargoSlots <= 0) continue;
                    storage.Add(P.Create(className: "text-center",
                        text: $"Cargo slots: {{0}} · Depth: {{1}}×|~{function.CargoSlots}|~{function.CargoSlotSize / slotDepthUnit:0.##}"));

                    if (function.AllowedItemIdPerSlot.Count == 0) continue;
                    var allowedCargo = row.Inputs.Where(cargo => function.AllowedItemIdPerSlot.Contains(cargo.Id));
                    storage.Add(P.Create(className: "text-center", text: "Limited to specific cargo"));
                    var cargoLinks = CreateLinks(allowedCargo, EntityDetailTab.Use, row.Id);
                    if (cargoLinks.Count > 0) storage.Add(Grid.Create(gap: 1, children: cargoLinks));
                }

                return EntityDetailPanel.Create(title: Props.title, children: VStack.Create(gap: 2, children: storage));
            }
        }

        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddBuildingUsePanels()
            {
                foreach (var building in BuildingDesc.Enumerator.Where(building => building.ShowInCompendium))
                {
                    yield return null;
                    var entry = One(Building(building.Id));
                    if (building.Functions.Any(function => function.CargoSlots > 0 || function.StorageSlots > 0))
                    {
                        var cargo = building.Functions.Where(function => function.CargoSlots > 0)
                            .SelectMany(function => function.AllowedItemIdPerSlot).Select(Cargo);
                        Add(StorePanelTitle, cargo, entry, linkedUses: true, order: 40);
                    }
                    if (building.Functions.Any(function => function.TradeOrders > 0)) Add("Trade with players", entry, order: 40);
                    if (building.Functions.Any(function => function.HousingSlots > 0)) Add("Access housing", entry, order: 40);
                }
            }
        }
    }
}