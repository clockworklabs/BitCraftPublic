#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.IconsTool
{
    // Records only objects whose active state we change, so previews and renders
    // can restore the scene without activating every icon in the hierarchy.
    public sealed class LayerVisibility : IDisposable
    {
        private readonly Dictionary<GameObject, bool> _originalStates = new();

        public void SetActive(GameObject obj, bool active)
        {
            if (obj == null || obj.activeSelf == active)
            {
                return;
            }

            if (!_originalStates.ContainsKey(obj))
            {
                _originalStates.Add(obj, obj.activeSelf);
            }
            obj.SetActive(active);
        }

        public void ShowSelection(Layer root, Component selection)
        {
            var desired = new Dictionary<GameObject, bool>();
            var selectedLayer = selection is Icon icon ? icon.Layer : selection as Layer;
            var filter = new RenderFilter(selectedLayer);
            if (root != null && selectedLayer != null && filter.Includes(root))
            {
                BuildSelection(root, filter, selection as Icon, desired);
                for (var parent = selection.transform; parent != null; parent = parent.parent)
                {
                    desired[parent.gameObject] = true;
                }
            }

            // Hide branches before enabling their replacements to avoid briefly
            // activating every icon under the newly selected ancestor.
            foreach (var pair in desired)
            {
                if (!pair.Value)
                {
                    SetActive(pair.Key, false);
                }
            }

            var restored = new List<GameObject>();
            foreach (var pair in _originalStates)
            {
                if (pair.Key == null || !desired.ContainsKey(pair.Key))
                {
                    if (pair.Key != null && pair.Key.activeSelf != pair.Value)
                    {
                        pair.Key.SetActive(pair.Value);
                    }
                    restored.Add(pair.Key);
                }
            }
            foreach (var obj in restored)
            {
                _originalStates.Remove(obj);
            }

            foreach (var pair in desired)
            {
                if (pair.Value)
                {
                    SetActive(pair.Key, true);
                }
            }
        }

        private static void BuildSelection(Layer layer, RenderFilter filter, Icon selectedIcon,
            Dictionary<GameObject, bool> desired)
        {
            // Categories expose their settings without waking all their prefabs.
            // Only individual icons get a scene preview.

            for (var i = 0; i < layer.LayersCount; i++)
            {
                var child = layer.GetLayer(i);
                if (child == null) continue;
                var visible = filter.Includes(child);
                desired[child.gameObject] = visible;
                if (visible)
                {
                    BuildSelection(child, filter, selectedIcon, desired);
                }
            }
            for (var i = 0; i < layer.IconsCount; i++)
            {
                var icon = layer.GetIcon(i);
                if (icon == null) continue;
                desired[icon.gameObject] = selectedIcon == icon;
            }
        }

        public void Dispose()
        {
            // Hide originally inactive parents before restoring their children.
            // Otherwise cleanup would briefly wake every prefab in that branch.
            foreach (var pair in _originalStates)
            {
                if (!pair.Value && pair.Key != null && pair.Key.activeSelf)
                {
                    pair.Key.SetActive(false);
                }
            }
            foreach (var pair in _originalStates)
            {
                if (pair.Value && pair.Key != null && !pair.Key.activeSelf)
                {
                    pair.Key.SetActive(true);
                }
            }
            _originalStates.Clear();
        }
    }
}
#endif
