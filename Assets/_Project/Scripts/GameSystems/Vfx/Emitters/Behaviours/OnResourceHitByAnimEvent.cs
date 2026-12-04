using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Key = BitCraft.VFX.VfxEvents.ResourceHitByAnimEventKey;

namespace BitCraft.VFX.Emitters
{
    [Serializable]
    public class OnResourceHitByAnimEvent : VFXSourceBehaviour
    {
        [SerializeField]
        private string animEventName;

        [SerializeField]
        private VfxInstance vfxOnHit;

        [SerializeField]
        private ShakeVfx shake;

        // Used when vfxOnHit is not baked into the prefab; spawned on the first hit.
        [SerializeField]
        private DeferredVfxInstance deferredVfxOnHit;

        private SubscriptionDictionary<Key, Player>.SubscriptionToken _token;

        public override void OnEnable()
        {
            var key = new Key { AnimEventName = animEventName, ResourceEntityId = EntityId };

            _token = VfxEvents.OnResourceHitByAnimationEvent.Subscribe(key, OnTriggered);
        }

        public override void OnDisable()
        {
            VfxEvents.OnResourceHitByAnimationEvent.Unsubscribe(_token);
            shake?.StopShake();
        }

        public override string GetDescription()
        {
            return
                $"Performs certain actions when a player is extracting from this resource, and that player has a certain " +
                $"animation event trigger on them, such as an axe hit.";
        }

        private void OnTriggered(Player extractingPlayer)
        {
            var hitVfx = vfxOnHit != null ? vfxOnHit : deferredVfxOnHit?.GetOrSpawn();
            if (hitVfx != null)
            {
                hitVfx.Play();
            }

            if (shake.shakeEnabled)
            {
                Vector3? axis = null;
                if (extractingPlayer != null)
                {
                    var shakeAxis = Transform.position - extractingPlayer.transform.position;
                    shakeAxis.y = 0f;
                    shakeAxis.Normalize();

                    axis = shakeAxis;
                }


                shake.TryShake(Source, axis);
            }
        }

        [Button("Test", Icon = SdfIconType.Play)]
        public void TestHit()
        {
            OnTriggered(null);
        }
    }
}
