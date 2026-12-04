using Sirenix.OdinInspector;
using UnityEngine;
using Key = BitCraft.VFX.VfxEvents.EnemyKilledKey;
using Token = BitCraft.VFX.SubscriptionDictionary<BitCraft.VFX.VfxEvents.EnemyKilledKey>.SubscriptionToken;

namespace BitCraft.VFX.Emitters
{
    public class OnEnemyKilled : VFXSourceBehaviour
    {
        [SerializeField]
        private VfxReference vfx;

        private Token _token;
        private EnemyEntity _entity;

        public override void OnEnable()
        {
            var key = new Key() { EnemyEntityId = EntityId };
            _token = VfxEvents.OnEnemyKilled.Subscribe(key, OnKilled);
        }

        public override void OnDisable()
        {
            VfxEvents.OnEnemyKilled.Unsubscribe(_token);
        }

        public override string GetDescription()
        {
            return "Plays VFX 3 seconds after the enemy is killed";
        }

        private void OnKilled()
        {
            Vfx.PlayOneShot(vfx, Transform);
        }
    }
}