using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class BuildingLabels : RishElement<BuildingWorldLabelProps>, IMountingListener
    {
        private static BuildingCategory[] GenericCategories { get; }

        private HashSet<ulong> SignpostBuildings { get; } = new();
        private HashSet<ulong> GenericBuildings { get; } = new();
        private HashSet<ulong> CraftingStations { get; } = new();
        private HashSet<ulong> HousingBuildings { get; } = new();

        static BuildingLabels()
        {
            GenericCategories = Enum.GetValues(typeof(BuildingCategory)).Cast<BuildingCategory>()
                .Where(category => category is not (BuildingCategory.Sign or BuildingCategory.Wall or BuildingCategory.Gate or BuildingCategory.Ornamental or BuildingCategory.AncientRuins or BuildingCategory.TradingPost))
                .ToArray();
        }

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.BuildingState.OnInsert += Sappy.BuildingState_OnInsert;
            SpacetimeService.conn.Db.BuildingState.OnDelete += Sappy.BuildingState_OnDelete;

            Setup();
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.BuildingState.OnInsert -= Sappy.BuildingState_OnInsert;
            SpacetimeService.conn.Db.BuildingState.OnDelete -= Sappy.BuildingState_OnDelete;

            SignpostBuildings.Clear();
            GenericBuildings.Clear();
            CraftingStations.Clear();
            HousingBuildings.Clear();
        }

        protected override Element Render()
        {
            var children = new Children();
            foreach (var entityId in CraftingStations)
            {
                children.Add(CraftingStationLabel.Create(
                    key: entityId,
                    entityId: entityId,
                    show: Props.showTooltips,
                    onlyShowLabelsForPersonalCrafts: Props.onlyShowLabelsForPersonalCrafts,
                    showCraftsRequiringHelp: Props.showCraftsRequiringHelp));
            }

            if (!Props.onlyShowLabelsForPersonalCrafts)
            {
                if (Props.showSignposts)
                {
                    foreach (var entityId in SignpostBuildings)
                    {
                        children.Add(GenericLabel.Create(
                            key: entityId,
                            entityId: entityId,
                            show: Props.showTooltips));
                    }
                }

                foreach (var entityId in GenericBuildings)
                {
                    children.Add(GenericLabel.Create(
                        key: entityId,
                        entityId: entityId,
                        show: Props.showTooltips));
                }
                foreach (var entityId in HousingBuildings)
                {
                    children.Add(PlayerHousingLabel.Create(
                        key: entityId,
                        entityId: entityId,
                        show: Props.showTooltips));
                }
            }

            return Div.Create(name: "building-labels", className: "absolute-fill", children: children);
        }

        private void Setup()
        {
            foreach (var state in SpacetimeService.conn.Db.BuildingState.Iter())
            {
                Add(state);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, BuildingState>.RowEventHandler))]
        private void BuildingState_OnInsert(EventContext context, BuildingState row) => Add(row);
        [SapTarget(typeof(RemoteTableHandle<EventContext, BuildingState>.RowEventHandler))]
        private void BuildingState_OnDelete(EventContext context, BuildingState row) => Remove(row.EntityId);

        private void Add(BuildingState building)
        {
            if (!BuildingDesc.TryGet(building.BuildingDescriptionId, out var desc))
            {
                return;
            }

            if (desc.HasCategory(BuildingCategory.Crafting))
            {
                if (CraftingStations.Add(building.EntityId))
                {
                    Dirty();
                }
            }
            else if (desc.HasCategory(BuildingCategory.PlayerHousing))
            {
                if (HousingBuildings.Add(building.EntityId))
                {
                    Dirty();
                }
            }
            else if (desc.HasCategory(BuildingCategory.Sign))
            {
                if (SignpostBuildings.Add(building.EntityId))
                {
                    Dirty();
                }               
            }
            else if (desc.HasAnyOfTheCategories(GenericCategories))
            {
                if (GenericBuildings.Add(building.EntityId))
                {
                    Dirty();
                }
            }
        }

        private void Remove(ulong entityId)
        {
            if (GenericBuildings.Remove(entityId))
            {
                Dirty();
            }
            else if (CraftingStations.Remove(entityId))
            {
                Dirty();
            }
            else if (HousingBuildings.Remove(entityId))
            {
                Dirty();
            }
        }
    }

    [RishValueType]
    public struct BuildingWorldLabelProps
    {
        public bool showTooltips;
        public bool onlyShowLabelsForPersonalCrafts;
        public bool showCraftsRequiringHelp;
        public bool showSignposts;
    }
}