#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
#endif
using UnityEngine;
using UnityEngine.Rendering;

namespace BitCraft.IconsTool
{
    [ExecuteInEditMode]
    public class Layer : MonoBehaviour
    {
        [SerializeField]
        private Layer _parent;
        public Layer Parent => _parent;

        [SerializeField]
        private string _folder;
        public string Folder => _folder;

#if UNITY_EDITOR
        [SerializeField]
        private Template _template;
        public Template Template => _template;
#endif


        [SerializeField]
        private Layer[] _layers; // Assigned by LayerEditor.cs
        protected Layer[] Layers => _layers;

        [SerializeField]
        private Icon[] _icons;
        private Icon[] Icons => _icons;

        public int LayersCount => Layers?.Length ?? 0;
        public Layer GetLayer(int index) => Layers[index];

        public int IconsCount => Icons?.Length ?? 0;
        public Icon GetIcon(int index) => Icons[index];

        public int ChildrenCount => LayersCount + IconsCount;

#if UNITY_EDITOR
        private void OnDestroy()
        {
            if (!Selection.Contains(gameObject))
            {
                return;
            }

            if (Parent == null)
            {
                return;
            }

            var parentSerializedObject = new SerializedObject(Parent);
            var index = -1;
            var layersProperty = parentSerializedObject.FindProperty("_layers");
            for (int i = 0, n = layersProperty.arraySize; i < n; i++)
            {
                if (layersProperty.GetArrayElementAtIndex(i).objectReferenceValue != this)
                {
                    continue;
                }

                index = i;
                break;
            }

            if (index < 0)
            {
                return;
            }

            parentSerializedObject.Update();
            layersProperty.DeleteArrayElementAtIndex(index);
            for (int i = index, n = layersProperty.arraySize - 1; i < n; i++)
            {
                layersProperty.GetArrayElementAtIndex(i).objectReferenceValue = layersProperty.GetArrayElementAtIndex(i + 1).objectReferenceValue;
            }
            layersProperty.arraySize--;
            parentSerializedObject.ApplyModifiedProperties();
        }

        /// <summary>
        /// GPU block compression (DXT/BC7) works on 4x4 blocks, so Unity can only compress textures whose
        /// width and height are multiples of 4; anything else is stored uncompressed (RGBA32, 4x the memory).
        /// The template keeps its layout size (the medium frame is 130x130), but the saved PNG is rounded
        /// down to the nearest multiple of 4. The capture is supersampled from the Game View, so this is a
        /// clean downscale rather than an importer resize.
        /// </summary>
        private static Vector2Int CompressibleSize(Vector2Int size) =>
            new Vector2Int(Mathf.Max(4, size.x / 4 * 4), Mathf.Max(4, size.y / 4 * 4));

        protected IEnumerator Render(string spritesPath, string path, Vector2Int size, Camera camera, RenderFilter filter)
        {
            if (!filter.Includes(this))
            {
                yield break;
            }

            using var visibility = new LayerVisibility();
#if UNITY_EDITOR
            if (Template != null)
            {
                size = Template.Size;

                var resolutionName = $"Icons Tool Resolution {Template.gameObject.name}";
                GameViewUtils.AddAndSelectCustomSizeIfNotExist(GameViewUtils.GameViewSizeType.AspectRatio, GameViewSizeGroupType.Standalone, size.x, size.y, resolutionName);
            }
#endif

            if (size == Vector2Int.zero)
            {
                Debug.Log($"Skipping layer {name} due to 0 size");
            }
            if (!string.IsNullOrWhiteSpace(Folder))
            {
                path = string.IsNullOrWhiteSpace(path) ? Folder : $"{path}/{Folder}";
            }

            for (int i = 0, n = LayersCount; i < n; i++)
            {
                var layer = Layers[i];
                if (layer == null)
                {
                    continue;
                }
                var layerGO = layer.gameObject;
                if (layerGO == null)
                {
                    continue;
                }
                visibility.SetActive(layerGO, false);
            }

            for (int i = 0, n = IconsCount; i < n; i++)
            {
                var icon = Icons[i];
                if (icon == null)
                {
                    continue;
                }
                var iconGO = icon.gameObject;
                if (iconGO == null)
                {
                    continue;
                }
                visibility.SetActive(iconGO, false);
            }

            // Prepare children while the branch is hidden, then enable only
            // this layer. Enabling a child before its Render starts would wake
            // all of its active descendants, including unrelated icons.
            visibility.SetActive(gameObject, true);

            if (filter.layer != null && filter.icon == null && filter.layer == this)
            {
                filter = default;
            }

            if (!string.IsNullOrWhiteSpace(path) && (filter.layer == null || filter.layer == this))
            {
                camera.aspect = size.x / (float)size.y;
                for (int i = 0, n = IconsCount; i < n; i++)
                {
                    var icon = Icons[i];
                    if (icon == null || filter.icon != null && filter.icon != icon)
                    {
                        continue;
                    }

                    var iconGO = icon.gameObject;
                    visibility.SetActive(iconGO, true);

                    var assetName = iconGO.name;
                    var folderPath = $"{Application.dataPath}/{spritesPath}/{path}";
                    var finalScreenshotPath = $"{folderPath}/{assetName}.png";
                    var saveDebugScreenshots = false;


#if UNITY_EDITOR
                    EditorUtility.DisplayProgressBar("Icons Tool", $"Rendering Icons {gameObject.name} / {iconGO.name} ...", i / (float) n);
                    Directory.CreateDirectory(folderPath);
                    yield return TransparentBackgroundScreenshotRecorder.CaptureFrameScreenshot(camera, finalScreenshotPath, saveDebugScreenshots, CompressibleSize(size));
#endif
                    visibility.SetActive(iconGO, false);
                }
            }

            for (int i = 0, n = LayersCount; i < n; i++)
            {
                var layer = Layers[i];
                if (layer == null || !filter.Includes(layer))
                {
                    continue;
                }
                var layerGO = layer.gameObject;
                if (layerGO == null)
                {
                    continue;
                }

                yield return layer.Render(spritesPath, path, size, camera, filter);
                visibility.SetActive(layerGO, false);
            }
        }

#endif
    }
}