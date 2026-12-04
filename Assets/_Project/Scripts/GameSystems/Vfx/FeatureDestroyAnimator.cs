using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.VFX
{
    /// <summary>
    /// This is used to delay the destruction of certain features that require it.
    /// For example, when a tree is chopped, we don't want the VEM to destroy it immediately, instead the VEM
    /// hands control of the feature over to this manager, which will destroy it in time.
    /// </summary>
    public class FeatureDestroyAnimator : MonoBehaviour
    {
        public struct DestroyingFeature
        {
            public Feature Feature;
            public float TimeRemaining;
            public Action OnAnimationDone;
        }

        public static FeatureDestroyAnimator Instance;

        private List<DestroyingFeature> _features = new();
        private const float DefaultDestroyLifetime = 15;

        public void Take(Feature feature, float lifetime = DefaultDestroyLifetime)
        {
            Action onAnimationDone = null;
            if (feature.FeatureEntity != null)
            {
                onAnimationDone = () => OnDepleteAnimationDone(feature);
                feature.FeatureEntity.OnDepleteAnimationDone += onAnimationDone;
            }

            _features.Add(new DestroyingFeature
            {
                Feature = feature,
                TimeRemaining = lifetime,
                OnAnimationDone = onAnimationDone,
            });
        }

        private void Awake()
        {
            if (Instance)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Update()
        {
            for (int i = _features.Count - 1; i >= 0; i--)
            {
                var feature = _features[i];
                feature.TimeRemaining -= Time.deltaTime;
                _features[i] = feature;

                if (feature.TimeRemaining <= 0)
                    DestroyFeatureAt(i);
            }
        }

        private void OnDepleteAnimationDone(Feature feature)
        {
            for (int i = 0; i < _features.Count; i++)
            {
                if (_features[i].Feature == feature)
                {
                    DestroyFeatureAt(i);
                    return;
                }
            }
        }

        private void DestroyFeatureAt(int index)
        {
            var entry = _features[index];
            _features.RemoveAt(index);
            if (entry.Feature.FeatureEntity != null)
            {
                entry.Feature.FeatureEntity.OnDepleteAnimationDone -= entry.OnAnimationDone;
            }

            entry.Feature.DestroyFeature(true);
        }
    }
}