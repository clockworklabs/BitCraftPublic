using Sirenix.OdinInspector;
using UnityEngine;
using Key = BitCraft.VFX.VfxEvents.ExtractDepletionKey;
using Token = BitCraft.VFX.SubscriptionDictionary<BitCraft.VFX.VfxEvents.ExtractDepletionKey, BitCraft.VFX.VfxEvents.ExtractDepletionArgs>.SubscriptionToken;

namespace BitCraft.VFX.Emitters
{
    public class OnResourceDepleted : VFXSourceBehaviour
    {
        [SerializeField]
        private VfxReference vfx;

        private Token _token;
        private FeatureEntity _feature;

        public override void OnEnable()
        {
            var key = new Key() { ExtractEntityId = EntityId };
            _token = VfxEvents.OnExtractDepleted.Subscribe(key, OnDepleted);
        }

        public override void OnDisable()
        {
            VfxEvents.OnExtractDepleted.Unsubscribe(_token);
        }

        public override string GetDescription()
        {
            return "Plays VFX when this resource is depleted, and the entire resource will disappear instantly.";
        }

        private void OnDepleted(VfxEvents.ExtractDepletionArgs args)
        {
            if (args.Player == null)
            {
                return;
            }

            PlayVFX();
        }

        private void PlayVFX()
        {
            Vfx.PlayOneShot(vfx, Transform);

            _feature = Source.GetComponentInParent<FeatureEntity>();
            if (!_feature)
                return;
            _feature.gameObject.SetActive(false);
        }

        [Button(Icon = SdfIconType.Play), HorizontalGroup("Buttons")]
        private void Test()
        {
            PlayVFX();
        }

        [Button(Icon = SdfIconType.ArrowClockwise), HorizontalGroup("Buttons")]
        private void Reset()
        {
            if (!_feature)
                return;

            _feature.gameObject.SetActive(true);
        }
    }
}