using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD
    {
        public partial class DeployableTarget : RishElement<DeployableTargetProps, DeployableTargetState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.DeployableCollectibleState.OnUpdate += OnDeployableCollectibleUpdate;
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate += OnPlayerUsernameUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
                SpacetimeService.conn.Db.MountingState.OnInsert += OnMountingInsert;
                SpacetimeService.conn.Db.MountingState.OnDelete += OnMountingDelete;
                SpacetimeService.conn.Db.MountingState.OnUpdate += OnMountingUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.DeployableCollectibleState.OnUpdate -= OnDeployableCollectibleUpdate;
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate -= OnPlayerUsernameUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
                SpacetimeService.conn.Db.MountingState.OnInsert -= OnMountingInsert;
                SpacetimeService.conn.Db.MountingState.OnDelete -= OnMountingDelete;
                SpacetimeService.conn.Db.MountingState.OnUpdate -= OnMountingUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                var state = DeployableCollectibleState.Get(Props.entityId);
                SetupStaticData(state);
                Setup(state);
                SetupInventory(InventoryState.Get(Props.entityId));
                SetPassengersCount(SpacetimeService.conn.Db.MountingState.DeployableEntityId.Filter(Props.entityId).Count());
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                PropertyProps secondaryInfo1;
                if (State.totalStorageCapacity > 0)
                {
                    var iconsText = State.itemsTotalVolume > 0 ? $"{{0}}/{{1}} Items ({{2}}%)|~{State.itemsPockets}|~{State.itemsTotalPockets}|~{Mathf.FloorToInt(State.itemsVolume / (float)State.itemsTotalVolume * 100)}" : string.Empty;
                    var cargosText = State.cargosTotalVolume > 0 ? $"{{0}}/{{1}} Cargos ({{2}}%)|~{State.cargosPockets}|~{State.cargosTotalPockets}|~{Mathf.FloorToInt(State.cargosVolume / (float)State.cargosTotalVolume * 100)}" : string.Empty;
                    var div = State is { itemsTotalVolume: > 0, cargosTotalVolume: > 0 } ? " | " : string.Empty;

                    secondaryInfo1 = new PropertyProps
                    {
                        text = $"{{0}}{{1}}{{2}}|~{iconsText}|~{div}|~{cargosText}",
                        icon = BasicIcons.Store
                    };
                }
                else
                {
                    secondaryInfo1 = default;
                }

                PropertyProps secondaryInfo2;
                if (State.passengersCapacity > 0)
                {
                    secondaryInfo2 = new PropertyProps
                    {
                        text = $"{{0}}/{{1}} Passengers|~{State.passengersCount}|~{State.passengersCapacity}",
                        icon = BasicIcons.User
                    };
                }
                else
                {
                    secondaryInfo2 = default;
                }

                return AbstractTarget.Create(
                    entityId: Props.entityId,
                    portrait: ConceptPortrait.Create(conceptFrame: CollectibleConcept.Create(id: State.descriptionId)),
                    name: State.name,
                    primaryInfo: $"Owned by {{0}}|~{State.ownerUsername}",
                    secondaryInfo1: secondaryInfo1,
                    secondaryInfo2: secondaryInfo2);
            }

            private void OnDeployableCollectibleUpdate(EventContext ctx, DeployableCollectibleState oldValue, DeployableCollectibleState newValue)
            {
                if (newValue.DeployableEntityId != Props.entityId) return;

                Setup(newValue);
            }
            private void OnPlayerUsernameUpdate(EventContext ctx, PlayerUsernameState oldValue, PlayerUsernameState newValue)
            {
                if (newValue.EntityId != State.ownerEntityId) return;

                SetupOwnerUsername(newValue.Username);
            }

            private void OnInventoryUpdate(EventContext ctx, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId != Player.LocalEntityId || newValue.InventoryIndex != 1) return;

                SetupInventory(newValue);
            }

            private void OnMountingInsert(EventContext ctx, MountingState insertedValue)
            {
                if (insertedValue.DeployableEntityId != Props.entityId) return;

                SetPassengersCount(State.passengersCount + 1);
            }

            private void OnMountingDelete(EventContext ctx, MountingState deletedValue)
            {
                if (deletedValue.DeployableEntityId != Props.entityId) return;

                SetPassengersCount(State.passengersCount - 1);
            }

            private void OnMountingUpdate(EventContext ctx, MountingState oldValue, MountingState newValue)
            {
                if (newValue.DeployableEntityId == oldValue.DeployableEntityId) return;

                if (newValue.DeployableEntityId == Props.entityId)
                {
                    SetPassengersCount(State.passengersCount + 1);
                }
                else
                {
                    SetPassengersCount(State.passengersCount - 1);
                }
            }

            private void SetupStaticData(DeployableCollectibleState state)
            {
                var collectibleId = state.CollectibleId;
                SetDescriptionId(collectibleId);

                string name;
                int passengersCapacity;
                if (DeployableDesc.TryGetFromCollectible(state.CollectibleId, out var description))
                {
                    name = description.Name;
                    passengersCapacity = description.Capacity;
                }
                else
                {
                    name = null;
                    passengersCapacity = 0;
                }

                SetName(name);
                SetPassengersCapacity(passengersCapacity);
            }

            private void Setup(DeployableCollectibleState state) => SetOwnerEntityId(state?.OwnerEntityId ?? 0);
            private void SetupOwnerUsername(string username) => SetOwnerUsername(username);

            private void SetupInventory(InventoryState state)
            {
                int itemsTotalVolume = 0, itemsVolume = 0, itemsTotalPockets = 0, itemsPockets = 0, cargosTotalVolume = 0, cargosVolume = 0, cargosTotalPockets = 0, cargosPockets = 0;
                if (state != null)
                {
                    var pockets = state.Pockets;
                    var cargoIndex = state.CargoIndex;
                    for (int i = 0, n = pockets.Count; i < n; i++)
                    {
                        var pocket = pockets[i];
                        var totalVolume = pocket.Volume;
                        var contents = pocket.Contents;
                        var volume = contents?.Volume ?? 0;
                        if (cargoIndex >= 0 && i >= cargoIndex)
                        {
                            cargosTotalVolume += totalVolume;
                            cargosVolume += volume;
                            cargosTotalPockets += 1;
                            if (contents != null)
                            {
                                cargosPockets += 1;
                            }
                        }
                        else
                        {
                            itemsTotalVolume += totalVolume;
                            itemsVolume += volume;
                            itemsTotalPockets += 1;
                            if (contents != null)
                            {
                                itemsPockets += 1;
                            }
                        }
                    }
                }

                SetItemsTotalVolume(itemsTotalVolume);
                SetItemsVolume(itemsVolume);
                SetItemsTotalPockets(itemsTotalPockets);
                SetItemsPockets(itemsPockets);
                SetCargosTotalVolume(cargosTotalVolume);
                SetCargosVolume(cargosVolume);
                SetCargosTotalPockets(cargosTotalPockets);
                SetCargosPockets(cargosPockets);
            }

            private async void SetOwnerEntityId(ulong value)
            {
                RishSetOwnerEntityId(value);

                string username = null;
                if (value > 0)
                {
                    if (PlayerUsernameState.TryGet(value, out var usernameState))
                    {
                        username = usernameState.Username;
                    }
                    else
                    {
                        var results = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {value}");
                        if (results.Length == 0)
                        {
                            Debug.LogError($"Did not find PlayerState with id {Props.entityId}");
                            return;
                        }

                        username = results[0].Username;
                    }
                }
                SetupOwnerUsername(username);
            }
        }

        [RishValueType]
        public struct DeployableTargetProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct DeployableTargetState
        {
            public int descriptionId;

            public RishString name;
            public int passengersCapacity;
            public int itemsTotalPockets;
            public int itemsTotalVolume;
            public int cargosTotalPockets;
            public int cargosTotalVolume;

            public int passengersCount;
            public int itemsPockets;
            public int itemsVolume;
            public int cargosPockets;
            public int cargosVolume;
            public ulong ownerEntityId;
            public RishString ownerUsername;

            public int totalStorageCapacity => itemsTotalVolume + cargosTotalVolume;
        }
    }
}