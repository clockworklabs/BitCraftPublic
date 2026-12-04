using System.Collections;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using BitCraft.VFX.Fishing;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.VFX.Emitters
{
    public class DuringExtractAnimation : VFXSourceBehaviour
    {
        [SerializeField]
        private AnimationSet performanceAnimationSet;

        [SerializeField]
        private VfxReference loopingParticles;

        [SerializeField]
        private Transform particleFollowTransform;

        [SerializeField, Unit(Units.Second)]
        private float startDelay;

        private SubscriptionDictionary<ulong, VfxEvents.PlayerActionStateUpdateArgs>.SubscriptionToken _actionStateToken;
        private SubscriptionDictionary<ulong>.SubscriptionToken _extractAnimToken;
        private bool _inAnimLoop;
        private VfxInstance _vfxInstance;
        private Coroutine _loopRoutine;

        public override void OnEnable()
        {
            _actionStateToken = VfxEvents.OnActionStateUpdate.Subscribe(EntityId, OnActionStateUpdate);
            _extractAnimToken = VfxEvents.OnExtractAnimationEnded.Subscribe(EntityId, OnExtractAnimEnded);
        }

        public override void OnDisable()
        {
            VfxEvents.OnActionStateUpdate.Unsubscribe(_actionStateToken);
            VfxEvents.OnExtractAnimationEnded.Unsubscribe(_extractAnimToken);
        }

        public override string GetDescription()
        {
            return "Plays looping particles while the player is doing an animation set of a extraction recipe.";
        }

        private void OnActionStateUpdate(VfxEvents.PlayerActionStateUpdateArgs args)
        {
            if (IsPerformanceStart(args))
            {
                _inAnimLoop = true;
                _loopRoutine = SharedGameObject.Instance.StartCoroutine(DelayThenPlay());
            }
        }

        private void OnExtractAnimEnded()
        {
            if (_inAnimLoop)
            {
                _inAnimLoop = false;
                StopAllFx();
            }
        }

        private IEnumerator DelayThenPlay()
        {
            yield return new WaitForSeconds(startDelay);

            _vfxInstance = Vfx.CreateInstance(loopingParticles, GameObject);
            _vfxInstance.transform.position = particleFollowTransform.position;
            _vfxInstance.Follow(particleFollowTransform, true);
            _vfxInstance.Play();
        }

        private void StopAllFx()
        {
            if (_loopRoutine != null)
            {
                SharedGameObject.Instance.StopCoroutine(_loopRoutine);
                _loopRoutine = null;
            }

            if (_vfxInstance != null)
            {
                _vfxInstance.StopAndRelease();
                _vfxInstance = null;
            }
        }

        private bool IsPerformanceStart(VfxEvents.PlayerActionStateUpdateArgs args)
        {
            if (_inAnimLoop)
            {
                return false;
            }

            if (args.reducer is not Reducer.ExtractStart extractReducer)
            {
                return false;
            }

            var recipeId = extractReducer.Request.RecipeId;
            var recipe = ExtractionRecipeDesc.Get(recipeId);
            if (recipe == null)
            {
                return false;
            }

            return RecipePerformance.GetWithDefault(recipe.RecipePerformanceId).animationSet == performanceAnimationSet;
        }
    }
}