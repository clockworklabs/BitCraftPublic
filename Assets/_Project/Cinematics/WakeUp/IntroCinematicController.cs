using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Onboarding.New;
using BitCraft.UI.Randy;
#if GPU_INSTANCER
using GPUInstancer;
#endif
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace BitCraft
{
    public class IntroCinematicController : MonoBehaviour
    {
        public static IntroCinematicController Instance;
        public PlayableDirector Director;
        public TimelineAsset TimelineAsset;
        public GameObject SceneObject;
        public ActionSequence WelcomeState;

        private bool _initialized;

        public void Awake()
        {
            Instance = this;

            FloatingOriginManager.OriginShifted += FloatingOriginManager_OnOriginShifted;
        }

        private void OnDestroy()
        {
            FloatingOriginManager.OriginShifted -= FloatingOriginManager_OnOriginShifted;
        }

        private void FloatingOriginManager_OnOriginShifted(Vector3 offsetDelta)
        {
            transform.position += offsetDelta;
        }

        public bool ShowStoryIntroIfPending()
        {
#if UNITY_EDITOR
            if (UnityEditor.EditorPrefs.GetBool(EditorPrefsKeys.QUICKSTART_SKIP_ONBOARDING, false)) return false;
#endif
            var onboarding = SpacetimeService.conn.Db.QuestChainState.PlayerEntityId.Filter(Player.LocalEntityId)
                .FirstOrDefault(qcs => qcs.QuestChainDescId == 1);
            var pending = onboarding == null || onboarding.StageId == Spacetime.QuestChainDesc.Get(1).Stages[0] && !onboarding.Completed;
#if UNITY_EDITOR
            pending |= UnityEditor.EditorPrefs.GetBool(EditorPrefsKeys.FORCE_INTRO_CINEMATIC, false);
#endif
            if (pending)
            {
                StoryIntro.Show();
            }

            return pending;
        }

        public IEnumerator Initialize()
        {
            //update atmosphere immediately
            AtmosphericManager.Shared.UpdateVisibility();
            AtmosphericManager.Shared.PollEnvironment(true);

            //for update
            yield return null;

            var firstEverLogin = !SpacetimeService.conn.Db.QuestChainState.PlayerEntityId.Filter(Player.LocalEntityId).Any();
            bool skipOnboardingEditorPrefs = false;
#if UNITY_EDITOR
            skipOnboardingEditorPrefs =
                UnityEditor.EditorPrefs.GetBool(EditorPrefsKeys.QUICKSTART_SKIP_ONBOARDING, false);
            firstEverLogin |= UnityEditor.EditorPrefs.GetBool(EditorPrefsKeys.FORCE_INTRO_CINEMATIC, false);
#endif
            if (!firstEverLogin || skipOnboardingEditorPrefs)
            {
                EnableControls();
                DestroyThis();
                yield break;
            }

            StartScene();

            //for camera switch
            yield return null;
        }

        private void StartScene()
        {
            //activate scene
            SceneObject.gameObject.SetActive(true);
            ToggleTopDecorationsOnTile(Player.Local.LargeHexTileCoordinates, false);
            ToggleResourcesOnTile(Player.Local.LargeHexTileCoordinates, false);

            ToggleCameras(false);
            ToggleUpdateOffscreen(true);

            //set to player
            var player = Player.Local;
            transform.position = player.transform.position;

            //start timeline
            var animTrack = TimelineAsset.GetOutputTrack(0);
            Director.SetGenericBinding(animTrack, player.Animator.Animator);

            var maskTrack = TimelineAsset.GetOutputTrack(1);
            var mask = GetPlayerMask();
            var maskAnim = mask.AddComponent<Animator>();

            Director.SetGenericBinding(maskTrack, maskAnim);

            StoryIntro.Show();
            StartCoroutine(PlayCinematicCo());
        }

        private IEnumerator PlayCinematicCo()
        {
            yield return new WaitUntil(() => !StoryIntro.Showing);

            UIState.HideGameView();
            Director.Play();

            yield return new WaitUntil(() => !StoryIntro.Fading);

            ToggleUI(false);
        }

        private GameObject GetPlayerMask()
        {
            foreach (var smr in Player.Local.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr.name.Contains("Mask", StringComparison.InvariantCultureIgnoreCase))
                {
                    return smr.gameObject;
                }
            }

            return null;
        }

        private void ToggleUpdateOffscreen(bool isOn)
        {
            foreach (var smr in Player.Local.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.updateWhenOffscreen = isOn;
            }
        }

        private void DestroyThis()
        {
            Destroy(gameObject);
        }

        /// <summary>
        /// Hook from signal.
        /// </summary>
        public void TransitionToGame()
        {
            StartCoroutine(TransitionToGameCo());
        }

        private IEnumerator TransitionToGameCo()
        {
            yield return null;

            var mask = GetPlayerMask();
            Destroy(mask.GetComponent<Animator>());

            ToggleUpdateOffscreen(false);
            ToggleUI(true);
            ToggleTopDecorationsOnTile(Player.Local.LargeHexTileCoordinates, true);
            ToggleResourcesOnTile(Player.Local.LargeHexTileCoordinates, true);

            yield return null;
            ToggleCameras(true);
            EnableControls();
            DestroyThis();
        }

        private Dictionary<int, List<bool>> _cachedEnabledRenderers = new();

        private void ToggleTopDecorationsOnTile(LargeHexTile largeHexTile, bool isOn)
        {
            if (isOn)
            {
                CreateTopDecorations(largeHexTile);
            }
            else
            {
                DestroyTopDecorations(largeHexTile);
            }
        }

        private void CreateTopDecorations(LargeHexTile largeHexTile)
        {
            MainSceneController.Shared.HexTerrain.PlayModeHexTileTerrainBuilder.SpawnTopDecorations(largeHexTile);
        }

        private void DestroyTopDecorations(LargeHexTile largeHexTile)
        {
            MainSceneController.Shared.HexTerrain.PlayModeHexTileTerrainBuilder.DestroyTopDecorations(largeHexTile);
        }

        private void ToggleResourcesOnTile(LargeHexTile largeHexTile, bool isOn)
        {
            MainSceneController.Shared.HexTerrain.PlayModeHexTileTerrainBuilder.ScheduleGPUInstancerUpdate();
            if (!isOn)
            {
                _cachedEnabledRenderers.Clear();
            }

            SetRenderersVisible(largeHexTile, isOn);
            foreach (var dir in HexDirectionExtensions.Flat)
            {
                SetRenderersVisible(largeHexTile.Neighbor(dir), isOn);
            }
        }

        private void SetRenderersVisible(LargeHexTile largeHexTile, bool isOn)
        {
            var centerPos = largeHexTile.ToCenterPosition();
            Debug.DrawLine(centerPos, centerPos + Vector3.up * 100, isOn ? Color.green : Color.red, 5);

            var vem = MainSceneController.Shared.VisibleEntityManager;
            var centerTile = largeHexTile.CenterTile;

            if (vem.Resources.TryGetValue(centerTile, out var centerResource))
            {
                SetRenderersVisible(centerResource.FeatureEntity.gameObject, isOn);
            }

            foreach (var dir in HexDirectionExtensions.All)
            {
                if (vem.Resources.TryGetValue(centerTile.Neighbor(dir), out var resource))
                {
                    SetRenderersVisible(resource.FeatureEntity.gameObject, isOn);
                }
            }
        }

        private void SetRenderersVisible(GameObject go, bool visible)
        {
            var instanceId = go.GetInstanceID();

            //make sure cache is available for setting visible TRUE
            if (!_cachedEnabledRenderers.TryGetValue(instanceId, out var cachedRendsVisible) && visible) return;

            var renderers = go.GetComponentsInChildren<Renderer>();
            var cachedRendsVisibleLength = visible ? cachedRendsVisible.Count : 0;

            for (int i = 0; i < renderers.Length; i++)
            {
                var rend = renderers[i];

                if (visible)
                {
                    //use cache instead
                    if (i < cachedRendsVisibleLength)
                    {
                        rend.enabled = cachedRendsVisible[i];
                    }
                }
                else
                {
                    //cache first
                    if (!_cachedEnabledRenderers.TryGetValue(instanceId, out cachedRendsVisible))
                    {
                        cachedRendsVisible = new List<bool>();
                        _cachedEnabledRenderers.Add(instanceId, cachedRendsVisible);
                    }
                    cachedRendsVisible.Add(rend.enabled);

                    rend.enabled = visible;
                }
            }
        }

        private void ToggleCameras(bool isOn)
        {
            CameraController.Instance.SetActive(isOn);
#if GPU_INSTANCER
            CameraController.Instance.Camera.GetComponent<GPUInstancerHiZOcclusionGenerator>().enabled = isOn;
#endif

            if (isOn)
            {
                CameraController.Instance.CutToWorld();
            }
        }

        private void ToggleUI(bool isOn)
        {
            if (isOn)
            {
                UIState.ActivateUI();
            }
            else
            {
                UIState.DeactivateUI();
            }
        }

        private void ToggleControls(bool isOn)
        {
            CameraController.Instance.Gestures.ZoomEnabled = isOn;
            CameraController.Instance.Gestures.PanEnabled = isOn;
            PlayerActionController.Shared.ActionsAllowed = isOn;
            PlayerActionController.Shared.HandlingInput = isOn;
        }

        private void EnableControls()
        {
            HotkeysActions.Hotkeys.Enable();
            HotkeysActions.BasicControls.Enable();
        }
    }
}