using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.VFX.Emitters
{
    public class InventoryVisualsVfx : VFXSourceBehaviour
    {
        [SerializeField]
        private List<GameObject> visuals;

        [ShowInInspector, PropertyRange(0, 1), OnValueChanged(nameof(ShowMeshes)), ShowIf(nameof(HasVisuals))]
        private float DebugVisuals { get; set; }

        private bool HasVisuals => visuals is { Count: > 0 };
        private SubscriptionDictionary<ulong, InventoryState>.SubscriptionToken? _token;

        public override void OnEnable()
        {
            if (!SpacetimeService.conn.IsActive || EntityId == 0)
            {
                return;
            }

            var inventory = InventoryState.GetByOwner(EntityId);
            if (inventory != null)
            {
                UpdateFromGameState(inventory);
            }
            _token = VfxEvents.OnInventoryUpdate.Subscribe(EntityId, UpdateFromGameState);
        }

        public override void OnDisable()
        {
            if (_token != null)
            {
                VfxEvents.OnInventoryUpdate.Unsubscribe(_token.Value);
            }
        }

        public override string GetDescription()
        {
            return "Enables GameObjects on this entity depending on its inventory state. " +
                   "For example, displaying cargo on a cart.";
        }

        private void UpdateFromGameState(InventoryState inventory)
        {
            var itemCount = inventory.Pockets.Count(p => p.Contents != null);
            var itemPercent = 1.0f * itemCount / inventory.Pockets.Count;
            ShowMeshes(itemPercent);
        }

        private void ShowMeshes(float percent)
        {
            if (visuals == null || visuals.Count == 0)
            {
                return;
            }

            for (var i = 0; i < visuals.Count; i++)
            {
                var enable = percent > 1.0f * i / visuals.Count;
                if (visuals[i].activeSelf != enable)
                {
                    visuals[i].SetActive(enable);
                }
            }
        }

        [Button(ButtonStyle.Box, Icon = SdfIconType.Search), HideIf(nameof(HasVisuals))]
        private void AutoPopulate(Transform objectsRoot)
        {
            if (objectsRoot == null)
            {
                return;
            }

            visuals = Enumerable.Range(0, objectsRoot.childCount)
                .Select(i => objectsRoot.GetChild(i).gameObject).ToList();
        }
    }
}