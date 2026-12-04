using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.Audio
{
    public class RecipePerformanceAudio
    {
        private class PerformanceAudioData
        {
            public RecipePerformance CurrentPerformance;
            public AudioInstance LoopingAudioInstance;
        }

        private readonly Dictionary<ulong, PerformanceAudioData> _playerPerformances = new();

        public RecipePerformanceAudio()
        {
            SpacetimeService.conn.Db.PlayerActionState.OnUpdate += PlayerActionStateOnUpdate;
            SpacetimeService.OnConnect += OnConnect;
            AnimationAudio.OnAnimationEvent += OnAnimationEvent;
            AnimationAudio.OnAnimationStateChanged += OnAnimationStateChanged;
        }

        private void OnConnect(DbConnection connection, Identity identity, string arg3)
        {
            connection.Db.PlayerActionState.OnUpdate += PlayerActionStateOnUpdate;
        }

        private void OnAnimationStateChanged(ulong entityId, int newStateNameHash, Transform playerTransform)
        {
            var isInAPerformance = _playerPerformances.TryGetValue(entityId, out var data) &&
                                   data.CurrentPerformance != null;
            if (!isInAPerformance)
            {
                return;
            }

            var hasLoopAudio = data.CurrentPerformance.audioMap != null &&
                               !data.CurrentPerformance.audioMap.loopingAudio.IsNull;
            if (!hasLoopAudio)
            {
                return;
            }

            var correctLoopAnim = data.CurrentPerformance.animationSet != null &&
                                  !string.IsNullOrEmpty(data.CurrentPerformance.animationSet.LoopAnimation) &&
                                  Animator.StringToHash(data.CurrentPerformance.animationSet.LoopAnimation) == newStateNameHash;
            if (!correctLoopAnim)
            {
                return;
            }

            var isPlayingCorrectLoopAudio = data.LoopingAudioInstance != null &&
                                            data.LoopingAudioInstance.IsSameAudio(data.CurrentPerformance.audioMap.loopingAudio);
            if (isPlayingCorrectLoopAudio)
            {
                return;
            }

            StopLoopingAudio(data);
            data.LoopingAudioInstance = Audio.CreateInstance(data.CurrentPerformance.audioMap.loopingAudio);
            data.LoopingAudioInstance.Follow(playerTransform);
            data.LoopingAudioInstance.SetVolume(GetVolumeFrac(entityId));
            data.LoopingAudioInstance.Play();
        }

        private void OnAnimationEvent(ulong entityId, Vector3 worldPos, AnimationEvent ev)
        {
            var audio = GetAudio(entityId, ev.stringParameter);
            Audio.PlayOneShot(audio, worldPos, GetVolumeFrac(entityId));
        }

        private float GetVolumeFrac(ulong entityIdSource)
        {
            return Audio.GetAudioVolumeForEntity(entityIdSource) * (UserPrefs.CraftingVolume / 100.0f);
        }

        private void PlayerActionStateOnUpdate(EventContext dbEvent, PlayerActionState oldValue, PlayerActionState newValue)
        {
            if (newValue.Layer != PlayerActionLayer.Base)
            {
                return;
            }

            if (newValue.ActionType == oldValue.ActionType && newValue.LastActionResult == PlayerActionResult.Success)
            {
                return;
            }

            if (!_playerPerformances.TryGetValue(newValue.EntityId, out var data))
            {
                data = new();
                _playerPerformances.Add(newValue.EntityId, data);
            }

            data.CurrentPerformance = GetPerformanceForActionState(newValue);
            StopLoopingAudio(data);
        }

        private RecipePerformance GetPerformanceForActionState(PlayerActionState playerActionState)
        {
            if (playerActionState == null ||
                !playerActionState.RecipeId.HasValue ||
                playerActionState.LastActionResult != PlayerActionResult.Success)
            {
                return null;
            }

            var recipeId = playerActionState.RecipeId.Value;
            var recipePerformanceId = playerActionState.ActionType switch
            {
                PlayerActionType.Craft =>
                    CraftingRecipeDesc.Get(recipeId)?.RecipePerformanceId ?? 0,

                PlayerActionType.Extract =>
                    ExtractionRecipeDesc.Get(recipeId)?.RecipePerformanceId ?? 0,

                PlayerActionType.Deconstruct =>
                    DeconstructionRecipeDesc.GetByBuildingId(recipeId)?.RecipePerformanceId ?? 0,

                PlayerActionType.Build =>
                    DetermineBuildingProjectRecipePerformanceId(playerActionState),

                PlayerActionType.Terraform =>
                    TerraformRecipeDesc.GetRecipeByDistance((short)recipeId)?.RecipePerformanceId ?? 0,

                PlayerActionType.ConvertItems =>
                    ItemConversionRecipeDesc.Get(recipeId)?.RecipePerformanceId ?? 0,

                PlayerActionType.PlacePlaceable =>
                    SpacetimeService.conn.Db.PlaceablePlacementDesc.Id.Find(recipeId)?.RecipePerformanceId ?? 0,

                PlayerActionType.InteractPlaceable =>
                    PlaceableInteractionDesc.Get(recipeId)?.RecipePerformanceId ?? 0,

                _ => -1
            };

            if (recipePerformanceId < 0)
            {
                return null;
            }

            return RecipePerformance.GetWithDefault(recipePerformanceId);
        }

        private AudioReference GetAudio(ulong entityId, string animEventKey)
        {
            if (!_playerPerformances.TryGetValue(entityId, out var data) || data.CurrentPerformance == null)
            {
                return default;
            }

            var performance = data.CurrentPerformance;
            if (performance.audioMap == null || !performance.audioMap.GetEntry(animEventKey, out var entry))
            {
                return default;
            }

            return entry.audio;
        }

        private int DetermineBuildingProjectRecipePerformanceId(PlayerActionState playerActionState)
        {
            if (!playerActionState.Target.HasValue)
            {
                return 0;
            }

            var projectSite = ProjectSiteState.Get(playerActionState.Target.Value);
            if (projectSite == null)
            {
                return 0;
            }

            if (ConstructionRecipeDesc.TryGet(projectSite.ConstructionRecipeId, out var constructionRecipeDesc))
            {
                return constructionRecipeDesc.RecipePerformanceId;
            }

            if (ResourcePlacementRecipeDesc.TryGet(projectSite.ResourcePlacementRecipeId,
                    out var resourcePlacementRecipeDesc))
            {
                return resourcePlacementRecipeDesc.RecipePerformanceId;
            }

            return 0;
        }

        private void StopLoopingAudio(PerformanceAudioData data)
        {
            if (data.LoopingAudioInstance != null)
            {
                data.LoopingAudioInstance.StopAndRelease();
                data.LoopingAudioInstance = null;
            }
        }
    }
}