using System.Collections;
using UnityEngine;
using UnityEngine.VFX;
using ParticleSystem = UnityEngine.ParticleSystem;

namespace BitCraft.VFX.Emitters
{
    public class FishSchoolVfx : VFXSourceBehaviour
    {
        [SerializeField]
        private VisualEffect visualEffect;

        [SerializeField]
        private ParticleSystem ripples;

        private SubscriptionDictionary<VfxEvents.ExtractDepletionKey, VfxEvents.ExtractDepletionArgs>.SubscriptionToken _token;
        private FeatureEntity _featureEntity;

        private static readonly int ScatterPropId = Shader.PropertyToID("Scatter");

        public override void Initialize(VFXSource source)
        {
            base.Initialize(source);
            _featureEntity = source.GetComponentInParent<FeatureEntity>();
            if (_featureEntity)
                _featureEntity.KeepAliveDuringDeplete = true;
        }

        public override void OnEnable()
        {
            _token = VfxEvents.OnExtractDepleted.Subscribe(
                new VfxEvents.ExtractDepletionKey() { ExtractEntityId = EntityId }, OnDepleted);
        }

        public override void OnDisable()
        {
            VfxEvents.OnExtractDepleted.Unsubscribe(_token);
        }

        public override string GetDescription()
        {
            return "Makes this school of fish scatter when depleted, then despawns it entirely.";
        }

        private void OnDepleted(VfxEvents.ExtractDepletionArgs args)
        {
            if (args.Player == null)
            {
                return;
            }

            Source.StartCoroutine(DestroyAnim());
        }

        private IEnumerator DestroyAnim()
        {
            ripples.Stop(true);
            visualEffect.SetBool(ScatterPropId, true);
            yield return new WaitForSeconds(4.0f);
            _featureEntity.InvokeDepleteAnimationDone();
        }
    }
}