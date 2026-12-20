using System;
using System.Linq;
using System.Text.RegularExpressions;
using BitCraft.Spacetime;
using RishUI;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class InfrastructureModal : RishElement<InfrastructureModalProps, InfrastructureModalState>, IMountingListener, IPropsListener
    {
        private uint timerId;
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Reducers.OnInfrastructureRefuel += OnRefuel;
        }
        void IPropsListener.PropsDidChange()
        {
            Refresh();
            if (timerId == 0) timerId = Timer.SetInterval(Interval.Second, Refresh);
        }
        void IPropsListener.PropsWillChange() { }
        void IMountingListener.ElementWillUnmount()
        {
            Timer.ClearInterval(timerId);
            timerId = 0;
            SpacetimeService.conn.Reducers.OnInfrastructureRefuel -= OnRefuel;
        }

        private BuildingDesc Description => BuildingState.Get(Props.entityId)?.Description;
        private static string FuelLabel(BuildingDesc description) => string.IsNullOrWhiteSpace(description?.InfrastructureFuelLabel)
            ? "Fuel" : description.InfrastructureFuelLabel.Trim();
        private void Refresh()
        {
            var desc = Description;
            var fuel = SpacetimeService.conn.Db.InfrastructureFuelState.EntityId.Find(Props.entityId);
            var elapsedHours = fuel == null ? 0 : Math.Max(0, ServerTime.CurrentTime - fuel.UpdatedAt.MicrosecondsSinceUnixEpoch / 1000) / 3600000.0;
            SetFuel(desc == null || fuel == null ? 0 : Mathf.Clamp((float)(fuel.Fuel - elapsedHours * desc.InfrastructureFuelDrainPerHour), 0, desc.InfrastructureMaxFuel));
        }

        protected override Element Render()
        {
            var desc = Description;
            if (desc == null) return Element.Null;
            var label = FuelLabel(desc);
            var time = State.fuel <= 0 ? $"Inactive — add {{0}}|~{label}" : desc.InfrastructureFuelDrainPerHour > 0
                ? $"{{0}} remaining|~{TimeFormat.Long(State.fuel / desc.InfrastructureFuelDrainPerHour * 3600)}"
                : $"Active — no {{0}} drain|~{label}";
            var fuels = desc.InfrastructureFuels;
            return InteriorModal.Create(
                entityId: Props.entityId,
                title: desc.Name,
                size: Modal.Size.MD,
                content: VStack.Create(gap: 4, className: "p-4", children: new Children
                {
                    DropContainer.Create(
                        title: label,
                        spriteAddress: fuels?.Count > 0 ? ItemDesc.Get(fuels[0].ItemId)?.IconAssetName : string.Empty,
                        canDrop: CanDrop,
                        onDrop: Deposit,
                        content: VStack.Create(gap: 3, children: new Children
                        {
                            HStack.Create(className: "w-100", gap: 2, children: new Children
                            {
                                P.Create(text: $"{{0}} / {{1}} {{2}}|~{State.fuel:0.##}|~{desc.InfrastructureMaxFuel:0.##}|~{label}"),
                                FlexibleRTL.Create(className: "flex-grow-1"),
                                P.Create(className: "text-center-right", text: $"{{0}} {{1}}/hour|~{desc.InfrastructureFuelDrainPerHour:0.##}|~{label}")
                            }),
                            EffortProgressBar.Create(className: "w-100", value: (int)(State.fuel * 100), total: Math.Max(1, (int)(desc.InfrastructureMaxFuel * 100)), hideLabel: true),
                            P.Create(text: time),
                            P.Create(text: $"Drag an accepted {{0}} item onto this bar.|~{label}")
                        })),
                    P.Create(text: fuels == null ? string.Empty : string.Join("\n", fuels.Select(f =>
                        $"{{0}}: +{{1}} {{2}}|~{ItemDesc.Get(f.ItemId)?.Name}|~{f.Fuel:0.##}|~{label}" +
                        (f.Outputs.Count == 0 ? string.Empty : $"; returns {{0}}|~{string.Join(", ", f.Outputs.Select(o => $"{{0}} {{1}}|~{o.Quantity}|~{ItemDesc.Get(o.ItemId)?.Name}"))}")))),
                    SmallButton.Create(label: $"Add {{0}}|~{label}", disabled: State.fuel >= desc.InfrastructureMaxFuel, action: AddFuel),
                    P.Create(text: $"Adds one {{0}} item per click. Uses your inventory first, then nearby deployables. Highest {{1}} value first within each source.|~{label}|~{label}")
                }));
        }

        private bool CanDrop(UIPocketKey pocket) => !pocket.IsCargo && pocket.inventoryEntityId != 0 &&
            State.fuel < (Description?.InfrastructureMaxFuel ?? 0) &&
            Description?.InfrastructureFuels?.Any(f => f.ItemId == pocket.GetContentsItemId()) == true;
        private void Deposit(UIPocketKey pocket) => SpacetimeService.conn.Reducers.InfrastructureRefuel(Props.entityId, pocket.inventoryEntityId, pocket.index);
        private void AddFuel() => SpacetimeService.conn.Reducers.InfrastructureRefuel(Props.entityId, 0, -1);
        private void OnRefuel(ReducerEventContext context, ulong buildingEntityId, ulong sourceInventoryId, int pocketIndex)
        {
            if (buildingEntityId != Props.entityId) return;
            if (context.Event.Status is Status.Failed(var error))
                UIState.ShowBannerNotification(Regex.Replace(error, @"\bfuel\b", _ => FuelLabel(Description), RegexOptions.IgnoreCase), NotificationSeverity.ReducerError);
            Refresh();
        }
    }

    [RishValueType]
    public struct InfrastructureModalProps { public ulong entityId; }
    [RishValueType]
    public struct InfrastructureModalState { public float fuel; }
}