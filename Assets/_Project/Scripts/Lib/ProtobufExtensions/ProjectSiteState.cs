using System.Collections.Generic;
using System;
using UnityEngine;
using System.Linq;
using Unity.Collections;


namespace BitCraft.Spacetime
{

    public partial class ProjectSiteState
    {
        private static Dictionary<ulong, IProject> OngoingProjects = new Dictionary<ulong, IProject>();

        public static void RegisterHandlers()
        {
            SpacetimeService.conn.Db.ProjectSiteState.OnInsert += ProjectSiteState_OnInsert;
            SpacetimeService.conn.Db.ProjectSiteState.OnDelete += ProjectSiteState_OnDelete;
        }

        private static void ProjectSiteState_OnDelete(EventContext dbEvent, ProjectSiteState deletedValue)
        {
            OngoingProjects.Remove(deletedValue.EntityId);
            UI.Randy.UIState.CloseInterior(deletedValue.EntityId);
        }

        private static void ProjectSiteState_OnInsert(EventContext dbEvent, ProjectSiteState insertedValue)
        {
            if (insertedValue.ConstructionRecipeId != 0)
            {
                OngoingProjects[insertedValue.EntityId] = new BuildingProject(insertedValue.ConstructionRecipeId);
            }
            else if (insertedValue.ResourcePlacementRecipeId != 0)
            {
                OngoingProjects[insertedValue.EntityId] = new ResourceProject(insertedValue.ResourcePlacementRecipeId);
            }
        }

        public static ProjectSiteState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.ProjectSiteState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out ProjectSiteState result)
        {
            result = SpacetimeService.conn.Db.ProjectSiteState.EntityId.Find(EntityId);
            return result != null;
        }

        // cache footprint, and corresponding building center and direction of when it was computed
        private (int x, int z, int direction, bool inited) _position = (0, 0, 0, false);
        private List<(SmallHexTile, FootprintType)> _footprint;
        public List<(SmallHexTile, FootprintType)> Footprint
        {
            get
            {
                if (_position.inited)
                {
                    return _footprint;
                }

                List<FootprintTile> footprint = CurrentProject.Footprints;

                var location = GameState.Coordinates(EntityId);
                var center = location.Coordinates;
                var coordinates = center.ToOffsetCoordinates();
                var x = coordinates.X;
                var z = coordinates.Z;
                _position = (x, z, Direction, true);
                _footprint = footprint.Select(
                    footprintTile => (new SmallHexTile(center.X + footprintTile.X, center.Z + footprintTile.Z, center.Dimension)
                        .RotateAround(new SmallHexTile(center), Direction / 2), footprintTile.FootprintType))
                    .Select(a => (a.Item1, (FootprintType)a.FootprintType)) // DAB Note: //TODOn't
                    .ToList();

                return _footprint;
            }
        }

        public static ProjectSiteState GetProjectSiteAt(SmallHexTile coord) //TODO optimize once footprints are ported to GameState 2.0
        {
            if (FootprintTileState.TryGetFootprintsOnLocation(coord, out var footprints))
            {
                foreach (var footprint in footprints)
                {
                    if (footprint.FootprintType == FootprintType.Hitbox || footprint.FootprintType == FootprintType.Walkable)
                    {
                        var entity = footprint.OwnerEntityId;
                        TryGet(entity, out var site);
                        return site;
                    }
                }
            }
            return null;
        }

        public int NeedsQuantityOfItem(int itemId)
        {
            var stacks = CurrentProject.ConsumedItemStacks;
            var quantity = 0;
            for (var i = 0; i != stacks.Count; ++i)
            {
                var itemStack = stacks[i];
                if (itemStack.ItemId == itemId)
                {
                    quantity = itemStack.Quantity;
                    break;
                }
            }
            if (quantity == 0)
            {
                return 0;
            }

            for (var i = 0; i != Items.Count; ++i)
            {
                if (Items[i].ItemId == itemId)
                {
                    return quantity - Items[i].Quantity;
                }
            }

            return quantity;
        }

        public int NeedsQuantityOfCargo(int cargoId)
        {
            var stacks = CurrentProject.ConsumedCargoStacks;
            var quantity = 0;
            for (var i = 0; i != stacks.Count; ++i)
            {
                var itemStack = stacks[i];
                if (itemStack.ItemId == cargoId)
                {
                    quantity = itemStack.Quantity;
                    break;
                }
            }

            if (quantity == 0)
            {
                return 0;
            }

            for (var i = 0; i != Cargos.Count; ++i)
            {
                if (Cargos[i].ItemId == cargoId)
                {
                    return quantity - Cargos[i].Quantity;
                }
            }

            return quantity;
        }

        public bool NeedsItem(int itemId) => NeedsQuantityOfItem(itemId) > 0;
        public bool NeedsCargo(int cargoId) => NeedsQuantityOfCargo(cargoId) > 0;

        public int CurrentActionLimit()
        {
            var totalMaterials = 0;
            var consumedItemStacks = CurrentProject.ConsumedItemStacks;
            var consumedCargoStacks = CurrentProject.ConsumedCargoStacks;
            for (var i = 0; i != consumedItemStacks.Count; ++i)
            {
                totalMaterials += consumedItemStacks[i].Quantity;
            }
            for (var i = 0; i != consumedCargoStacks.Count; ++i)
            {
                totalMaterials += consumedCargoStacks[i].Quantity;
            }

            var currentMaterials = 0;
            for (var i = 0; i != Items.Count; ++i)
            {
                currentMaterials += Items[i].Quantity;
            }
            for (var i = 0; i != Cargos.Count; ++i)
            {
                currentMaterials += Cargos[i].Quantity;
            }

            var actionsRequired = CurrentProject.ActionsRequired;
            var materialProgress = Mathf.FloorToInt(((float)currentMaterials / totalMaterials) * actionsRequired);
            return Math.Clamp(materialProgress, 0, actionsRequired);
        }

        public FixedList512Bytes<ConstructionMaterial> GetConstructionMaterials()
        {
            FixedList512Bytes<ConstructionMaterial> requiredMaterials = new FixedList512Bytes<ConstructionMaterial>();
            var consumedItemStacks = CurrentProject.ConsumedItemStacks;
            for (var i = 0; i != consumedItemStacks.Count; ++i)
            {
                var itemStack = consumedItemStacks[i];
                var current = 0;
                for (var j = 0; j != Items.Count; ++j)
                {
                    if (Items[j].ItemId == itemStack.ItemId)
                    {
                        current = Items[j].Quantity;
                    }
                }

                requiredMaterials.Add(new ConstructionMaterial
                {
                    id = itemStack.ItemId,
                    requiredAmount = itemStack.Quantity,
                    currentAmount = current,
                });
            }

            var consumedCargoStacks = CurrentProject.ConsumedCargoStacks;
            for (var i = 0; i != consumedCargoStacks.Count; ++i)
            {
                var cargoStack = consumedCargoStacks[i];
                var current = 0;
                for (var j = 0; j != Cargos.Count; ++j)
                {
                    if (Cargos[j].ItemId == cargoStack.ItemId)
                    {
                        current = Cargos[j].Quantity;
                    }
                }

                requiredMaterials.Add(new ConstructionMaterial
                {
                    id = cargoStack.ItemId,
                    requiredAmount = cargoStack.Quantity,
                    currentAmount = current,
                    isCargo = true
                });
            }

            return requiredMaterials;
        }

        public IProject CurrentProject
        {
            get
            {
                if (!OngoingProjects.TryGetValue(EntityId, out var r))
                {
                    Debug.LogError($"No project site {EntityId}");
                }
                return r;
            }
        }
    }


    public struct ConstructionMaterial
    {
        public int id;
        public int requiredAmount;
        public int currentAmount;
        public bool isCargo;
    }

}

