using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace BitCraft.Audio.Params
{
    public class ExtractionMaterial : ParamProvider
    {
        public override string OutputDescription => $"Outputs the material of the resource a player is extracting from. Possible values come from AudioHub's 'Settings/Extraction AudioMats' menu.";

#if UNITY_EDITOR
        public static event Action<ExtractionRecipeDesc> OnExtractAudioForLocalPlayer;
#endif

        protected override float DefaultTickInterval => 1.0f;

        private static ExtractionMaterialMap materialMap;
        private static bool extractionMaterialsNeedsLoading = true;

        private ulong previousTarget;

        protected override ParamProvider CreateClone()
        {
            return new ExtractionMaterial();
        }

        protected override void Start()
        {
            if (extractionMaterialsNeedsLoading)
                LoadMaterials();

            SetParam("None");
        }

        protected override void Update(float dt)
        {
        }

        protected override void OnEnabled()
        {
            if (SpacetimeService.conn != null)
            {
                SpacetimeService.conn.Db.PlayerActionState.OnUpdate += ActionStateUpdate;
            }
        }

        protected override void OnDisabled()
        {
            if (SpacetimeService.conn != null)
            {
                SpacetimeService.conn.Db.PlayerActionState.OnUpdate -= ActionStateUpdate;
            }
        }

        private void ActionStateUpdate(EventContext dbEvent, PlayerActionState oldValue, PlayerActionState newValue)
        {
            if (oldValue.EntityId != EntityID)
                return;

            if (newValue.ActionType != PlayerActionType.Extract)
                return;

            if (!newValue.Target.HasValue)
                return;

            var currentTarget = newValue.Target.Value;
            if (previousTarget == currentTarget)
                return;
            previousTarget = currentTarget;

            ExtractionRecipeDesc recipe = null;
            var targetEntityId = newValue.Target.Value;

            if (ResourceState.TryGet(targetEntityId, out var deposit))
                recipe = ExtractionRecipeDesc.GetRecipeFromResource(deposit.Resource.Id);

            SetOuputForRecipe(recipe);
        }

        private void SetOuputForRecipe(ExtractionRecipeDesc recipe)
        {
#if UNITY_EDITOR
            if (Player.LocalEntityId == EntityID)
            {
                OnExtractAudioForLocalPlayer?.Invoke(recipe);
            }
#endif

            if (recipe == null || materialMap == null)
            {
                SetParam("None");
                return;
            }

            if (materialMap.TryGetMaterial(recipe.Id, out var mat))
            {
                SetParam(mat);
            }
            else
            {
                SetParam("None");
            }
        }

        private void LoadMaterials()
        {
            extractionMaterialsNeedsLoading = false;

            Addressables.LoadAssetAsync<ExtractionMaterialMap>("ScriptableObjects/Audio/ExtractionMaterials").Completed += (handle) =>
            {
                materialMap = handle.Result;
            };
        }
    }
}