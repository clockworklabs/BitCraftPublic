using System.Collections;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using BitCraft.VFX.Fishing;
using UnityEngine;

namespace BitCraft.VFX.Emitters
{
    public class FishingVfx : VFXSourceBehaviour
    {
        [SerializeField]
        private float lineSpawnDelay = 0.5f;

        [SerializeField]
        private AnimationSet fishingAnimationSet;

        [SerializeField]
        private VfxReference fishingLine;

        [SerializeField]
        private Transform rodLineAnchor;

        private SubscriptionDictionary<ulong, VfxEvents.PlayerActionStateUpdateArgs>.SubscriptionToken _actionStateToken;
        private SubscriptionDictionary<ulong>.SubscriptionToken _extractAnimToken;
        private bool _fishing;
        private VfxInstance _fishingVfxInstance;
        private FishingFxPrefab _fishingFxPrefab;
        private Coroutine _fishingCoroutine;

        public override void OnEnable()
        {
            _actionStateToken = VfxEvents.OnActionStateUpdate.Subscribe(EntityId, OnActionStateUpdate);
            _extractAnimToken = VfxEvents.OnExtractAnimationEnded.Subscribe(EntityId, OnExtractAnimEnded);
        }

        public override void OnDisable()
        {
            VfxEvents.OnActionStateUpdate.Unsubscribe(_actionStateToken);
            VfxEvents.OnExtractAnimationEnded.Unsubscribe(_extractAnimToken);
            StopAllFx();
        }

        public override string GetDescription()
        {
            return "Performs vfx for fishing, such as the fishing line, bobber, and ripples.";
        }

        private void OnActionStateUpdate(VfxEvents.PlayerActionStateUpdateArgs args)
        {
            if (IsFishingStart(args, out var targetPos))
            {
                _fishing = true;
                _fishingCoroutine = SharedGameObject.Instance.StartCoroutine(FishingAnimation(targetPos));
            }
        }

        private void OnExtractAnimEnded()
        {
            if (_fishing)
            {
                StopAllFx();
            }
        }

        private IEnumerator FishingAnimation(Vector3? targetPos)
        {
            yield return new WaitForSeconds(lineSpawnDelay);

            if (targetPos != null)
            {
                _fishingVfxInstance = Vfx.CreateInstance(fishingLine, GameObject);
                _fishingFxPrefab = _fishingVfxInstance.GetComponent<FishingFxPrefab>();
                _fishingFxPrefab.EnableFx(rodLineAnchor, targetPos.Value);
            }
        }

        private void StopAllFx()
        {
            _fishing = false;

            if (_fishingCoroutine != null)
            {
                if (SharedGameObject.Instance != null)
                {
                    SharedGameObject.Instance.StopCoroutine(_fishingCoroutine);
                }
                _fishingCoroutine = null;
            }

            if (_fishingFxPrefab != null)
            {
                _fishingFxPrefab.DisableFx();
            }

            if (_fishingVfxInstance != null)
            {
                _fishingVfxInstance.ReleaseImmediate();
            }

            _fishingVfxInstance = null;
            _fishingFxPrefab = null;
        }

        private bool IsFishingStart(VfxEvents.PlayerActionStateUpdateArgs args, out Vector3? targetPosition)
        {
            targetPosition = null;

            if (_fishing)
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

            if (LocationState.TryGet(extractReducer.Request.TargetEntityId, out var locationState))
            {
                targetPosition = TerrainChunks.Position(locationState.SmallHexTileCoordinates);
            }

            return RecipePerformance.GetWithDefault(recipe.RecipePerformanceId).animationSet == fishingAnimationSet;
        }
    }
}