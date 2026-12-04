using Sirenix.OdinInspector;
using UnityEngine;
using Key = BitCraft.VFX.VfxEvents.BuildingEventKey;
using Token = BitCraft.VFX.SubscriptionDictionary<BitCraft.VFX.VfxEvents.BuildingEventKey, BitCraft.VFX.VfxEvents.BuildingEventArgs>.SubscriptionToken;

namespace BitCraft.VFX.Emitters
{
    public class OnBuildingAppear : VFXSourceBehaviour
    {
        [SerializeField]
        private VfxReference vfx;

        private Token _token;
        private FeatureEntity _feature;

        public override void OnEnable()
        {
            if (EntityId == 0)
            {
                return; // Building blueprints have an ID of 0 and shouldn't play fx.
            }

            var key = new Key() { EntityId = EntityId };
            _token = VfxEvents.OnBuildingEvent.Subscribe(key, OnBuildingEvent);

            // The spawn event may have fired just before we got to subscribe
            if (VfxEvents.WasJustSpawned(EntityId))
            {
                Vfx.PlayOneShot(vfx, Transform);
            }
        }

        public override void OnDisable()
        {
            VfxEvents.OnBuildingEvent.Unsubscribe(_token);
        }

        public override string GetDescription()
        {
            return "Plays a once-off VFX when this building spawns, is moved, or is destroyed.";
        }

        private void OnBuildingEvent(VfxEvents.BuildingEventArgs args)
        {
            Vfx.PlayOneShot(vfx, Transform);

            if (args.EventType == VfxEvents.BuildingEventType.Moved)
            {
                var inst = Vfx.PlayOneShot(vfx, Transform);
                inst.transform.position = args.PreMovePos;
            }
        }
    }
}