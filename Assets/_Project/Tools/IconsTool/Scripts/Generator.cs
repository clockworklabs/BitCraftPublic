#if UNITY_EDITOR
using UnityEditor;
using Unity.EditorCoroutines.Editor;
#endif
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Assertions;
using HexGridUtil;
using Sirenix.OdinInspector;
using System.Collections;

namespace BitCraft.IconsTool
{
    public class Generator : Layer
    {
        [SerializeField]
        private Camera _camera;

        [Header("Report Configs")]
        [SerializeField]
        private bool waitForAllSpriteValidationsBeforeReport = true;

        [Header("UseIgnoreList")]

        [SerializeField]
        private bool useIgnoreListForValidationIfSceneObjectsAreUsed;

        [SerializeField, LabelText("Use Ignore List For Static Data Paths")]
        private bool useIgnoreListForCsvPaths;

        [SerializeField]
        private List<GameObject> ignoredSceneObjects;

        [SerializeField, LabelText("Ignored Sprite Paths From Static Data")]
        private List<string> ignoredSpritePathsFromCsv;

        private Camera Camera => _camera;

#if UNITY_EDITOR
        private bool _isRendering;

        [Button]
        public void Render(RenderFilter filter = default)
        {
            if (Camera == null || _isRendering)
            {
                return;
            }

            EditorCoroutineUtility.StartCoroutineOwnerless(RenderCoroutine(filter));
        }

        public IEnumerator RenderCoroutine(RenderFilter filter = default)
        {
            if (Camera == null || _isRendering)
            {
                yield break;
            }

            _isRendering = true;
            using var visibility = new LayerVisibility();
            var previousAspect = Camera.aspect;
            var routines = new Stack<IEnumerator>();
            try
            {
                SetUIOverlayActive(false, visibility);
                routines.Push(Render("_Project/StaticAssets/_AddressedAssets/Sprites", null, Vector2Int.zero, Camera, filter));
                // Editor coroutines don't dispose nested iterators on failure.
                // Drive them here so render visibility is always restored.
                while (routines.Count > 0)
                {
                    var routine = routines.Peek();
                    if (!routine.MoveNext())
                    {
                        routines.Pop();
                        (routine as System.IDisposable)?.Dispose();
                    }
                    else if (routine.Current is IEnumerator nested)
                    {
                        routines.Push(nested);
                    }
                    else
                    {
                        yield return routine.Current;
                    }
                }
            }
            finally
            {
                while (routines.Count > 0)
                {
                    (routines.Pop() as System.IDisposable)?.Dispose();
                }
                if (Camera != null) Camera.aspect = previousAspect;
                EditorUtility.ClearProgressBar();
                _isRendering = false;
            }
        }


        private void SetUIOverlayActive(bool active, LayerVisibility visibility)
        {
            var cameraData = Camera.GetUniversalAdditionalCameraData();
            for (int i = 0, n = cameraData.cameraStack.Count; i < n; i++)
            {
                var overlayCamera = cameraData.cameraStack[i];
                if (overlayCamera == null || overlayCamera.name != "UI")
                {
                    continue;
                }
                visibility.SetActive(overlayCamera.gameObject, active);
            }
        }

        [Button]
        public void ValidateSceneObjectsAreUsedInStaticData()
        {
            Icon[] icons = this.GetComponentsInChildren<Icon>(true);
            List<GameObject> ignoredSceneObjects2 = this.useIgnoreListForValidationIfSceneObjectsAreUsed ? this.ignoredSceneObjects : new List<GameObject>();

            IconsToolGeneratorDataContainer container = new IconsToolGeneratorDataContainer(ignoredSceneObjects2, null);
            container.Initialize(false, true, this.waitForAllSpriteValidationsBeforeReport);
            container.ValidateSceneObjectsAreUsedInStaticData(icons);

            Debug.Log($"ValidateSceneObjectsAreUsedInStaticData() - Completed!");
        }

        [Button]
        public void AddUnusedSceneObjectsToIgnoreList()
        {
            Icon[] icons = this.GetComponentsInChildren<Icon>(true);
            List<GameObject> ignoredSceneObjects2 = this.useIgnoreListForValidationIfSceneObjectsAreUsed ? this.ignoredSceneObjects : new List<GameObject>();

            IconsToolGeneratorDataContainer container = new IconsToolGeneratorDataContainer(ignoredSceneObjects2, null);
            container.Initialize(false, true, this.waitForAllSpriteValidationsBeforeReport);
            List<Icon> unusedIcons = container.ValidateSceneObjectsAreUsedInStaticData(icons);

            foreach (Icon icon in unusedIcons)
            {
                GameObject go = icon.gameObject;

                if (!this.ignoredSceneObjects.Contains(go))
                {
                    this.ignoredSceneObjects.Add(go);
                }
            }

            EditorUtility.SetDirty(this);

            Debug.Log($"AddUnusedSceneObjectsToIgnoreList() - Completed!");
        }

        public static string ToAssetPath(Icon icon)
        {
            // string assetPath = $"{icon.name}.png";
            string assetPath = $"{icon.name}";

            Layer parentLayer = icon.Layer;

            while (parentLayer != null)
            {
                if (!string.IsNullOrWhiteSpace(parentLayer.Folder))
                {
                    assetPath = Path.Combine(parentLayer.Folder, assetPath);
                }

                parentLayer = parentLayer.Parent;
            }

            // Assets/_Project/StaticAssets/_AddressedAssets/Sprites/Collectible/MaskPattern/FlowerCrown.png
            // assetPath = Path.Combine("Assets", "_Project", "StaticAssets", "_AddressedAssets", "Sprites", $"{assetPath}");
            assetPath = Path.Combine("Assets", "_Project", "StaticAssets", "_AddressedAssets", "Sprites", $"{assetPath}.png");

            // Debug.Log($"ToAssetPath(): Returning {icon.name} -> {assetPath}");

            return assetPath;
        }

        // Find static data assets with invalid sprite paths.
        [Button]
        public void ValidateSpritePathsInStaticData(System.Action updateEditor)
        {
            List<string> ignoredSpritePathsFromCsv = this.useIgnoreListForCsvPaths ? this.ignoredSpritePathsFromCsv : null;

            IconsToolGeneratorDataContainer container = new IconsToolGeneratorDataContainer(null, ignoredSpritePathsFromCsv);
            container.updateEditor = updateEditor;

            container.Initialize(true, false, this.waitForAllSpriteValidationsBeforeReport);
        }

        [Button]
        public void AddInvalidSpritePathsToIgnoreList()
        {
            List<string> ignoredSpritePathsFromCsv = this.useIgnoreListForCsvPaths ? this.ignoredSpritePathsFromCsv : null;

            IconsToolGeneratorDataContainer container = new IconsToolGeneratorDataContainer(null, ignoredSpritePathsFromCsv);

            container.AfterLoadedAllSprites += AddFailedSpriteEntriesToIgnoreList;

            container.Initialize(true, false, this.waitForAllSpriteValidationsBeforeReport);
        }

        private void AddFailedSpriteEntriesToIgnoreList(Dictionary<string, Dictionary<StaticDataSpriteEntry, bool?>> result)
        {
            foreach (KeyValuePair<string, Dictionary<StaticDataSpriteEntry, bool?>> pair in result)
            {
                Dictionary<StaticDataSpriteEntry, bool?> tableResults = pair.Value;

                foreach (KeyValuePair<StaticDataSpriteEntry, bool?> resultPerItem in tableResults)
                {
                    Assert.IsTrue(resultPerItem.Value.HasValue);

                    StaticDataSpriteEntry entry = resultPerItem.Key;
                    bool isValid = resultPerItem.Value.Value;

                    if (!isValid)
                    {
                        if (!this.ignoredSpritePathsFromCsv.Contains(entry.SpritePath))
                        {
                            this.ignoredSpritePathsFromCsv.Add(entry.SpritePath);
                        }
                    }
                }
            }
            EditorUtility.SetDirty(this);
        }
#endif
    }
}
