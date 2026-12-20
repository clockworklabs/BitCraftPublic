using System;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft
{
    /// <summary>Controls prefab children using the building's subscribed fuel state.</summary>
    [DisallowMultipleComponent]
    public sealed class InfrastructureActiveVisuals : MonoBehaviour
    {
        [SerializeField, Tooltip("Children enabled while this infrastructure has fuel.")]
        private GameObject[] activeObjects = Array.Empty<GameObject>();
        [SerializeField, Tooltip("Children enabled while this infrastructure is inactive.")]
        private GameObject[] inactiveObjects = Array.Empty<GameObject>();

        private ulong entityId;
        private DbConnection connection;
        private uint expiryTimer;

        // Model activation happens before the BuildingEntity ID is assigned.
        // Bind explicitly after assignment, including when a pooled model is reused.
        public void Initialize(ulong buildingEntityId)
        {
            StopWatching();
            entityId = buildingEntityId;
            if (isActiveAndEnabled) StartWatching();
        }

        private void OnEnable() => StartWatching();
        private void OnDisable()
        {
            StopWatching();
            SetVisuals(false);
        }
        private void OnDestroy() => StopWatching();

        private void StartWatching()
        {
            StopWatching();
            SetVisuals(false);
            if (entityId == 0 || SpacetimeService.conn == null) return;
            connection = SpacetimeService.conn;
            connection.Db.InfrastructureFuelState.OnInsert += OnFuelChanged;
            connection.Db.InfrastructureFuelState.OnUpdate += OnFuelUpdated;
            connection.Db.InfrastructureFuelState.OnDelete += OnFuelChanged;
            connection.Db.BuildingState.OnUpdate += OnBuildingUpdated;
            connection.Db.BuildingState.OnDelete += OnBuildingDeleted;
            connection.Db.BuildingDesc.OnInsert += OnDescriptionChanged;
            connection.Db.BuildingDesc.OnUpdate += OnDescriptionUpdated;
            connection.Db.BuildingDesc.OnDelete += OnDescriptionChanged;
            Refresh();
        }

        private void StopWatching()
        {
            CancelExpiry();
            if (connection == null) return;
            connection.Db.InfrastructureFuelState.OnInsert -= OnFuelChanged;
            connection.Db.InfrastructureFuelState.OnUpdate -= OnFuelUpdated;
            connection.Db.InfrastructureFuelState.OnDelete -= OnFuelChanged;
            connection.Db.BuildingState.OnUpdate -= OnBuildingUpdated;
            connection.Db.BuildingState.OnDelete -= OnBuildingDeleted;
            connection.Db.BuildingDesc.OnInsert -= OnDescriptionChanged;
            connection.Db.BuildingDesc.OnUpdate -= OnDescriptionUpdated;
            connection.Db.BuildingDesc.OnDelete -= OnDescriptionChanged;
            connection = null;
        }

        private void CancelExpiry()
        {
            if (expiryTimer == 0) return;
            Timer.ClearTimeout(expiryTimer);
            expiryTimer = 0;
        }

        private void Refresh()
        {
            CancelExpiry();
            var building = connection?.Db.BuildingState.EntityId.Find(entityId);
            var description = building == null ? null : connection.Db.BuildingDesc.Id.Find(building.BuildingDescriptionId);
            var state = connection?.Db.InfrastructureFuelState.EntityId.Find(entityId);
            if (description == null || state == null || description.InfrastructureRadius <= 0 ||
                !description.HasCategory(BuildingCategory.Infrastructure))
            {
                SetVisuals(false);
                return;
            }

            var elapsedMs = Math.Max(0, ServerTime.CurrentTime - state.UpdatedAt.MicrosecondsSinceUnixEpoch / 1000);
            var remaining = Mathf.Clamp(state.Fuel - description.InfrastructureFuelDrainPerHour * (float)(elapsedMs / 3600000.0), 0, description.InfrastructureMaxFuel);
            SetVisuals(remaining > 0);
            if (remaining > 0 && description.InfrastructureFuelDrainPerHour > 0)
            {
                // No per-frame polling. Refresh again if float rounding causes the
                // callback to land just before the server's exact exhaustion time.
                var seconds = remaining / description.InfrastructureFuelDrainPerHour * 3600;
                expiryTimer = Timer.SetTimeout(Mathf.Max(0.05f, seconds), OnExpiry);
            }
        }

        private void OnExpiry()
        {
            expiryTimer = 0;
            if (isActiveAndEnabled) Refresh();
        }

        private void SetVisuals(bool active)
        {
            SetObjects(activeObjects, active);
            SetObjects(inactiveObjects, !active);
        }

        private void SetObjects(GameObject[] objects, bool enabled)
        {
            if (objects == null) return;
            foreach (var target in objects)
            {
                // Never disable this controller or an ancestor containing it.
                if (target == null || target == gameObject || transform.IsChildOf(target.transform)) continue;
                if (target.activeSelf != enabled) target.SetActive(enabled);
            }
        }

        private void OnFuelChanged(EventContext ctx, InfrastructureFuelState row) { if (row.EntityId == entityId) Refresh(); }
        private void OnFuelUpdated(EventContext ctx, InfrastructureFuelState previous, InfrastructureFuelState row) => OnFuelChanged(ctx, row);
        private void OnBuildingUpdated(EventContext ctx, BuildingState previous, BuildingState row) { if (row.EntityId == entityId) Refresh(); }
        private void OnBuildingDeleted(EventContext ctx, BuildingState row)
        {
            if (row.EntityId != entityId) return;
            CancelExpiry();
            SetVisuals(false);
        }
        private void OnDescriptionChanged(EventContext ctx, BuildingDesc row)
        {
            var building = connection?.Db.BuildingState.EntityId.Find(entityId);
            if (building?.BuildingDescriptionId == row.Id) Refresh();
        }
        private void OnDescriptionUpdated(EventContext ctx, BuildingDesc previous, BuildingDesc row) => OnDescriptionChanged(ctx, row);
    }
}