using System;
using System.Collections.Generic;
using BitCraft.IconsTool;
using Sirenix.OdinInspector;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.VFX
{
    [Serializable]
    public class VfxInstanceList
    {
        [ListDrawerSettings(ShowFoldout = false)]
        public List<VfxInstance> instances;

        // Instantiated on the first Play instead of being baked into the prefab. See DeferredVfxInstance.
        [ListDrawerSettings(ShowFoldout = false)]
        public List<DeferredVfxInstance> deferred = new();

        public bool Following { get; private set; }

        public void UnparentAndFollowParent(bool followPositionOnly = false)
        {
            foreach (var vfx in ActiveInstances())
            {
                vfx.UnparentAndFollowParent(followPositionOnly);
            }

            Following = true;
        }

        public void ReleaseWhenDone()
        {
            foreach (var vfx in ActiveInstances())
                vfx.ReleaseWhenDone();
        }

        public void Unparent()
        {
            foreach (var vfx in ActiveInstances())
                vfx.Unparent();
        }

        public void Play()
        {
            if (deferred != null)
            {
                foreach (var vfx in deferred)
                    vfx.GetOrSpawn();
            }

            foreach (var vfx in ActiveInstances())
                vfx.Play();
        }

        public void Stop()
        {
            foreach (var vfx in ActiveInstances())
            {
                vfx.Stop();
            }
        }

        // Baked instances plus the deferred ones that have been spawned. Only Play spawns deferred instances.
        private IEnumerable<VfxInstance> ActiveInstances()
        {
            if (instances != null)
            {
                foreach (var vfx in instances)
                    yield return vfx;
            }

            if (deferred != null)
            {
                foreach (var vfx in deferred)
                {
                    if (vfx.Spawned != null)
                        yield return vfx.Spawned;
                }
            }
        }

#if UNITY_EDITOR && ODIN_INSPECTOR
        [LabelText("Add New"), InlineButton(nameof(AddNew), SdfIconType.Plus, "Add"), ShowInInspector,
         PropertyOrder(-1)]
        private VfxReference _add;

        private void AddNew(InspectorProperty prop)
        {
            if (!_add.IsValid)
                return;

            var library = VfxLibrary.Asset;
            if (!library.TryGet(_add.key, out var entry))
                return;

            var rootComponent = prop.SerializationRoot.ValueEntry.WeakSmartValue as Component;
            if (rootComponent == null)
                return;

            var prefab = PrefabUtility.InstantiatePrefab(entry.prefab) as GameObject;
            if (!prefab)
                return;

            var transform = rootComponent.transform;
            prefab.transform.position = transform.position;
            prefab.transform.SetParent(transform);

            instances.Add(prefab.GetOrAddComponent<VfxInstance>());
            EditorGUIUtility.PingObject(prefab);

            _add.key = "";
        }
#endif
    }
}
