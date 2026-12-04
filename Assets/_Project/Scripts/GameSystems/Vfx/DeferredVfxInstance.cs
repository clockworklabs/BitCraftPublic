using System;
using BitCraft.IconsTool;
using UnityEngine;

namespace BitCraft.VFX
{
    /// <summary>
    /// A VFX prefab that is instantiated under <see cref="parent"/> the first time it is needed, instead of being baked
    /// into the owning prefab. Once spawned it behaves exactly like a baked <see cref="VfxInstance"/> and is reused.
    /// Effects that only play on rare events (a tree being felled) otherwise cost every spawned copy of the owner
    /// their GameObjects, particle systems and clone time.
    /// </summary>
    [Serializable]
    public class DeferredVfxInstance
    {
        public GameObject prefab;
        public Transform parent;
        public string name;
        public Vector3 localPosition;
        public Quaternion localRotation = Quaternion.identity;
        public Vector3 localScale = Vector3.one;

        [NonSerialized]
        private VfxInstance _spawned;

        public VfxInstance Spawned => _spawned;

        public bool IsValid => prefab != null && parent != null;

        public VfxInstance GetOrSpawn()
        {
            if (_spawned != null || !IsValid)
            {
                return _spawned;
            }

            var instance = UnityEngine.Object.Instantiate(prefab, parent, false);
            instance.name = name;
            var transform = instance.transform;
            transform.localPosition = localPosition;
            transform.localRotation = localRotation;
            transform.localScale = localScale;

            _spawned = instance.GetOrAddComponent<VfxInstance>();
            return _spawned;
        }
    }
}
