using System.Collections.Generic;
using UnityEngine;
using Key = BitCraft.VFX.VfxEvents.MountDeployableEventKey;
using ArgsStruct = BitCraft.VFX.VfxEvents.MountDeployableEventArgs;

namespace BitCraft.VFX.Emitters
{
    public class OnDeployableMounted : VFXSourceBehaviour
    {
        [SerializeField]
        private VfxReference vfx;

        [SerializeField]
        private List<int> deployableIdsToIgnore;

        private SubscriptionDictionary<Key, ArgsStruct>.SubscriptionToken _token;

        public override void OnEnable()
        {
            var key = new Key() { PlayerEntityId = EntityId };
            _token = VfxEvents.OnDeployableMounted.Subscribe(key, OnMount);
        }

        public override void OnDisable()
        {
            VfxEvents.OnDeployableMounted.Unsubscribe(_token);
        }

        public override string GetDescription()
        {
            return
                "Fires off a once-off VFX when this player mounts a deployable. The VFX will play around the player, " +
                "and on the deployable slot they get teleported into.";
        }

        private void OnMount(VfxEvents.MountDeployableEventArgs args)
        {
            if (deployableIdsToIgnore.Contains(args.DeployableTypeId))
                return;

            // Rather than spawning it parented to nothing, we'd rather inherit the size of the player, then move it.
            var inst = Vfx.PlayOneShot(vfx, Transform);
            inst.transform.position = args.SourcePos;

            inst = Vfx.PlayOneShot(vfx, Transform);
            inst.transform.position = args.DestinationPos;
        }
    }
}