using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;
using UnityEngine;
using ListExtensions = Unity.Collections.ListExtensions;

namespace BitCraft.UI.Randy.WorldSpace
{
    // TODO: We should probably rename. This name is just matching Randy's comp.
    public partial class DamageDrops : RishElement, IMountingListener
    {
        private List<DropProps> Drops { get; } = new();
        private Dictionary<ulong, CountdownId> Expirations { get; } = new();
        private ulong NextDropId { get; set; }

        private const float MaxDropLifetime = 5;

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.HealthState.OnUpdate += Sappy.HealthState_OnUpdate;
            SpacetimeService.conn.Db.ProjectSiteState.OnUpdate += Sappy.ProjectSiteState_OnUpdate;
            SpacetimeService.conn.Db.ProgressiveActionState.OnUpdate += Sappy.ProgressiveActionState_OnUpdate;
            SpacetimeService.conn.Db.AttackEvent.OnInsert += Sappy.AttackEvent_OnInsert;
            SpacetimeService.conn.Db.EnvironmentDamageEvent.OnInsert += Sappy.EnvironmentDamageEvent_OnInsert;
            SpacetimeService.conn.Db.ExtractEvent.OnInsert += Sappy.ExtractEvent_OnInsert;
            BackgroundModeManager.Toggled += OnBackgroundModeToggled;
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.HealthState.OnUpdate -= Sappy.HealthState_OnUpdate;
            SpacetimeService.conn.Db.ProjectSiteState.OnUpdate -= Sappy.ProjectSiteState_OnUpdate;
            SpacetimeService.conn.Db.ProgressiveActionState.OnUpdate -= Sappy.ProgressiveActionState_OnUpdate;
            SpacetimeService.conn.Db.AttackEvent.OnInsert -= Sappy.AttackEvent_OnInsert;
            SpacetimeService.conn.Db.EnvironmentDamageEvent.OnInsert -= Sappy.EnvironmentDamageEvent_OnInsert;
            SpacetimeService.conn.Db.ExtractEvent.OnInsert -= Sappy.ExtractEvent_OnInsert;
            BackgroundModeManager.Toggled -= OnBackgroundModeToggled;

            ClearAll();
        }

        protected override Element Render()
        {
            var children = new Children();
            foreach (var props in Drops)
            {
                children.Add(Drop.Create(key: props.id, props: props));
            }

            return Div.Create(
                name: "damage-drops",
                className: "absolute-fill",
                children: children);
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, HealthState>.UpdateEventHandler))]
        private void HealthState_OnUpdate(EventContext _, HealthState oldValue, HealthState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            var gainedHealth = Mathf.FloorToInt(newValue.Health - oldValue.Health);
            if (gainedHealth <= 0)
            {
                return;
            }

            Add(newValue.EntityId, new DropDetails
            {
                text = gainedHealth.ToString(),
                color = Drop.Color.Green
            });
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, ProjectSiteState>.UpdateEventHandler))]
        private void ProjectSiteState_OnUpdate(EventContext dbEvent, ProjectSiteState oldValue, ProjectSiteState newValue)
        {
            var delta = newValue.Progress - oldValue.Progress;
            if (delta == 0f)
            {
                // We can have 0 progress but more items in the site, in which case we don't want to show "Failed"
                if (newValue.Items.Count != oldValue.Items.Count)
                {
                    return;
                }
                for (int i = 0, n = newValue.Items.Count; i < n; i++)
                {
                    if (newValue.Items[i].ItemId != oldValue.Items[i].ItemId || newValue.Items[i].Quantity != oldValue.Items[i].Quantity)
                    {
                        return;
                    }
                }

                if (newValue.Cargos.Count != oldValue.Cargos.Count)
                {
                    return;
                }

                for (int i = 0, n = newValue.Cargos.Count; i < n; i++)
                {
                    if (newValue.Cargos[i].ItemId != oldValue.Cargos[i].ItemId || newValue.Cargos[i].Quantity != oldValue.Cargos[i].Quantity)
                    {
                        return;
                    }
                }
            }

            var crit = newValue.LastCritOutcome >= 2;

            Add(newValue.EntityId, new DropDetails
            {
                text = Mathf.Abs(Mathf.FloorToInt(delta)).ToString(),
                color = Drop.Color.Blue,
                crit = crit
            });
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, ProgressiveActionState>.UpdateEventHandler))]
        private void ProgressiveActionState_OnUpdate(EventContext dbEvent, ProgressiveActionState oldValue, ProgressiveActionState newValue)
        {
            if ((newValue.OwnerEntityId != Player.LocalEntityId && !SpacetimeService.IsTriggeredByMyIdentity(dbEvent)) || newValue.Preparation) return;

            var crit = newValue.LastCritOutcome >= 2;
            float damage = newValue.Progress - oldValue.Progress;

            ulong entityId;
            if (BuildingState.TryGet(newValue.BuildingEntityId, out var building) && BuildingDesc.TryGet(building.BuildingDescriptionId, out var buildingDesc) && buildingDesc.HasCategory(BuildingCategory.Crafting))
            {
                entityId = newValue.BuildingEntityId;
            }
            else
            {
                entityId = newValue.OwnerEntityId;
            }

            Add(entityId, new DropDetails
            {
                text = Mathf.Abs(Mathf.FloorToInt(damage)).ToString(),
                color = Drop.Color.Blue,
                crit = crit
            });
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, AttackEvent>.RowEventHandler))]
        private void AttackEvent_OnInsert(EventContext _, AttackEvent outcome)
        {
            var attackerEntityId = outcome.AttackerEntityId;
            var defenderEntityId = outcome.DefenderEntityId;

            if ((attackerEntityId != Player.LocalEntityId && defenderEntityId != Player.LocalEntityId) ||
                !CombatActionDesc.TryGet(outcome.CombatActionId, out var combatActionDesc) ||
                combatActionDesc.AccuracyMultiplier == 0f)
            {
                return;
            }

            Add(defenderEntityId, new DropDetails
            {
                text = outcome.IsDodge ? "Miss" : Mathf.Abs(outcome.Damage).ToString(),
                color = outcome.IsDodge ? Drop.Color.Yellow : defenderEntityId == Player.LocalEntityId ? Drop.Color.Red : Drop.Color.Orange,
                crit = outcome.IsCrit
            });
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, EnvironmentDamageEvent>.RowEventHandler))]
        private void EnvironmentDamageEvent_OnInsert(EventContext _, EnvironmentDamageEvent damageEvent)
        {
            if (damageEvent.PlayerEntityId != Player.LocalEntityId)
            {
                return;
            }

            Add(damageEvent.PlayerEntityId, new DropDetails
            {
                text = (-Mathf.CeilToInt(damageEvent.Damage)).ToString(),
                color = Drop.Color.Red
            });
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, ExtractEvent>.RowEventHandler))]
        private void ExtractEvent_OnInsert(EventContext _, ExtractEvent outcome)
        {
            if (outcome.ActorEntityId != Player.LocalEntityId)
            {
                return;
            }

            var textValue = Mathf.Abs(outcome.Damage).ToString();
            if (outcome.IsCrit)
            {
                textValue += "!";
            }
            Add(outcome.TargetEntityId, new DropDetails
            {
                text = textValue,
                color = outcome.IsCrit ? Drop.Color.Yellow : Drop.Color.Orange,
                crit = false,
            });
        }

        private void Add(ulong entityId, DropDetails details)
        {
            if (BackgroundModeManager.IsEnabled) return;

            var vem = MainSceneController.Shared.VisibleEntityManager;

            SmallHexTile? hexTile;
            Vector3 offset;
            if (LocationState.TryGet(entityId, out var location))
            {
                // TODO: We could get from static data a height offset
                hexTile = location.SmallHexTileCoordinates;
                offset = Vector3.zero;
            }
            else if (vem.Enemies.TryGetValue(entityId, out var enemy))
            {
                // TODO: We could get from the VEM a transform to put the numbers on
                hexTile = null;
                offset = enemy.transform.position;
            }
            else if (vem.Players.TryGetValue(entityId, out var player))
            {
                // TODO: We could get from the head transform
                hexTile = null;
                offset = player.transform.position;
            }
            else if (MobileEntityState.TryGet(entityId, out var mobileEntity))
            {
                hexTile = mobileEntity.Location.ParentSmallTile;
                offset = Vector3.zero;
            }
            else
            {
                return;
            }

            var id = ++NextDropId;

            Drops.Add(new DropProps
            {
                id = id,
                details = details,
                hexTile = hexTile,
                offset = offset,
                onCompletion = Remove
            });

            // Start expiry when the event arrives, even if its off-screen animation never mounts.
            // New events must not extend the lifetime of older drops.
            Expirations.Add(id, DoMotion.Countdown(MaxDropLifetime, () => Remove(id)));

            Dirty();
        }

        private void Remove(ulong id)
        {
            if (Expirations.TryGetValue(id, out var expiration))
            {
                expiration.Stop();
                Expirations.Remove(id);
            }

            var index = Drops.FindIndex(props => props.id == id);
            if (index < 0) return;

            ListExtensions.RemoveAtSwapBack(Drops, index);
            Dirty();
        }

        private void ClearAll()
        {
            foreach (var expiration in Expirations.Values)
            {
                expiration.Stop();
            }
            Expirations.Clear();

            if (Drops.Count <= 0) return;

            Drops.Clear();
            Dirty();
        }

        private void OnBackgroundModeToggled(bool isEnabled)
        {
            if (!isEnabled) return;

            ClearAll();
        }
    }
}