using BitCraft.Spacetime;
using RishUI;
using System.Collections.Generic;

namespace BitCraft.UI.Randy
{
    public partial class DeployableInfo : RishElement<DeployableInfoProps>
    {
        protected override Element Render()
        {
            if (!DeployableDesc.TryGet(Props.id, out var deployableDesc))
            {
                return Element.Null;
            }
            if (!CollectibleDesc.TryGet(deployableDesc.DeployFromCollectibleId, out var collectibleDesc))
            {
                return Element.Null;
            }

            var children = new List<Element>();
            if (deployableDesc.Capacity >= 1)
            {
                children.Add(P.Create(text: "Driver Seats: 1"));
            }
            if (deployableDesc.Capacity >= 2)
            {
                children.Add(P.Create(text: $"Passenger Seats: {{0}}|~{deployableDesc.Capacity - 1}"));
            }

            if (deployableDesc.Capacity > 0)
            {
                if (deployableDesc.DeployableType == DeployableType.Boat)
                {
                    children.Add(P.Create(text: $"Speed: {{0}}|~{deployableDesc.Speed[(int)SurfaceType.Lake].Speed}"));
                    children.Add(P.Create(text: $"Water Climb Height: {{0}}|~{deployableDesc.Pathfinding.MaxSwimHeightDelta}"));
                }
                else
                {
                    children.Add(P.Create(text: $"Speed: {{0}}|~{deployableDesc.Speed[(int)SurfaceType.Ground].Speed}"));
                }
            }

            if (deployableDesc.Storage > 0)
            {
                children.Add(P.Create(text: $"Item Storage Slots: {{0}}|~{deployableDesc.Storage}"));
                children.Add(P.Create(text: $"Item Slot Depth: {{0}}x|~{deployableDesc.ItemSlotSize / 6000}"));
            }
            if (deployableDesc.Stockpile > 0)
            {
                children.Add(P.Create(text: $"Cargo Storage Slots: {{0}}|~{deployableDesc.Stockpile}"));
                children.Add(P.Create(text: $"Cargo Slot Depth: {{0}}x|~{deployableDesc.CargoSlotSize / 6000}"));
            }

            var stats = new RishList<EntityStat>();
            foreach (var stat in deployableDesc.Stats)
            {
                stats.Add(EntityStat.FromCsvStatEntry(stat));
            }

            children.Add(stats.Count > 0 ? EntityStats.Create(stats: stats) : Element.Null);

            return VStack.Create(
                className: "text-center",
                gap: 1,
                children: children);
        }
    }

    [RishValueType]
    public struct DeployableInfoProps
    {
        public int id;
        public bool showHeader;
        public bool showFrame;
        public bool showActions;
        public bool hideButtons;
        public RishString primaryAction;
        public bool hideOpenInCompendium;
    }
}