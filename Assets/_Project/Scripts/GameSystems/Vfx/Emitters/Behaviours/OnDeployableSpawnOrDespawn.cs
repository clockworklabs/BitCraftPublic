using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.VFX.Emitters
{
    public class OnDeployableSpawnOrDespawn : VFXSourceBehaviour
    {
        [SerializeField]
        private VfxReference vfx;

        private SubscriptionDictionary<VfxEvents.DespawnDeployableEventKey>.SubscriptionToken _token;

        public override void OnEnable()
        {
            if (!SpacetimeService.conn.IsActive || EntityId == 0)
            {
                return;
            }

            var key = new VfxEvents.DespawnDeployableEventKey() { DeployableEntityId = EntityId };
            _token = VfxEvents.OnDeployableDespawn.Subscribe(key, OnSpawnOrDespawn);

            OnSpawnOrDespawn();
        }

        public override void OnDisable()
        {
            VfxEvents.OnDeployableDespawn.Unsubscribe(_token);
        }

        public override string GetDescription()
        {
            return "Fires off a once-off VFX when this deployable is spawned or de-spawned to " +
                   "hide it popping in or out of existence.";
        }

        private void OnSpawnOrDespawn()
        {
            Vfx.PlayOneShot(vfx, Transform);
        }
    }
}