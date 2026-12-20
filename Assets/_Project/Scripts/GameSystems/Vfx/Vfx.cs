using System;
using System.Collections.Generic;
using BitCraft.Audio;
using BitCraft.IconsTool;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Object = UnityEngine.Object;

namespace BitCraft.VFX
{
    public static class Vfx
    {
        public const string VfxSOPath = "Assets/_Project/StaticAssets/ScriptableObjects/Vfx";
        public static GameObject VfxObject;

        private static VfxLibrary _vfxLibrary;
        private static readonly KeyedResourcePool<VfxInstance> VfxPool = new();

        public static void Init(VfxLibrary vfxLibrary)
        {
            _vfxLibrary = vfxLibrary;
            VfxObject = new GameObject("VFX");
            ParticleEffects.Init();

            FloatingOriginManager.OriginShifted += FloatingOriginManager_OnOriginShifted;
        }

        public static VfxInstance PlayOneShot(VfxReference vfxRef, Vector3 worldPosition, Quaternion sourceRotation, Vector3 sourceScale, GameObject emitter = null)
        {
            var instance = CreateInstance(vfxRef, emitter);
            if (!instance)
                return null;

            instance.Play(worldPosition, sourceRotation, sourceScale);

            instance.ReleaseWhenDone();

            return instance;
        }

        /// <summary>True when the library has an entry for <paramref name="key"/>; never logs.</summary>
        public static bool HasKey(string key) => _vfxLibrary != null && !string.IsNullOrEmpty(key) && _vfxLibrary.TryGet(key, out _);

        public static VfxInstance PlayOneShot(VfxReference vfxRef, Transform source)
        {
            return PlayOneShot(vfxRef, source.position, source.rotation, source.lossyScale, source.gameObject);
        }

        public static VfxInstance PlayOneShot(VfxReference vfxRef, Vector3 worldPosition, GameObject emitter = null)
        {
            return PlayOneShot(vfxRef, worldPosition, Quaternion.identity, Vector3.one, emitter);
        }

        public static VfxInstance PlayOneShot(string key, Vector3 worldPosition, GameObject emitter = null)
        {
            return PlayOneShot(new VfxReference { key = key }, worldPosition, emitter);
        }

        public static VfxInstance CreateInstance(string key, GameObject emitter)
        {
            return CreateInstance(new VfxReference() { key = key }, emitter);
        }

        public static VfxInstance CreateInstance(string key, float scale, GameObject emitter)
        {
            var instance = CreateInstance(key, emitter);
            instance.transform.localScale = Vector3.one * scale;
            return instance;
        }

        public static VfxInstance CreateInstance(VfxReference vfxRef, GameObject emitter)
        {
            VfxInstance instance;

            var key = vfxRef.key;
            if (string.IsNullOrEmpty(key))
                return null;

            instance = GetPooledInstance(key);
            if (!instance)
            {
                Debug.LogError($"Unable to find VFX with key '{key}'.");
                return null;
            }

            instance.EmittingGameObject = emitter;
            instance.gameObject.SetActive(true);
            VfxUpdateManager.Instance.RegisterUpdateListener(instance);
            instance.Emit();

            return instance;
        }

        public static void Release(VfxInstance instance)
        {
            if (instance.InPool)
            {
                return;
            }

            if (instance.BelongsInPool)
            {
                VfxPool.Add(instance.VfxEntry.KeyHash, instance);
                instance.InPool = true;
                instance.gameObject.SetActive(false);
                instance.transform.localScale = Vector3.one;
                VfxUpdateManager.Instance.UnregisterUpdateListener(instance);
            }
            else
            {
                Object.Destroy(instance.gameObject);
            }
        }

        private static VfxInstance GetPooledInstance(string key)
        {
            if (!_vfxLibrary.TryGet(key, out var entry))
            {
                Debug.LogError($"No VFX entry in the library with key '{key}' was found.");
                return null;
            }

            var instance = VfxPool.Get(entry.KeyHash, () => CreateNewPooledInstance(entry));
            instance.InPool = false;

            return instance;
        }

        private static VfxInstance CreateNewPooledInstance(VfxLibrary.Entry entry)
        {
            if (entry.prefab == null)
            {
                Debug.LogError($"The VFX entry with key {entry.key} has a null prefab. " +
                               $"This is likely due to a meta file change unlinking the vfx prefab. Skipping this vfx.");
                return null;
            }
            var obj = Object.Instantiate(entry.prefab, VfxObject.transform.position, entry.prefab.transform.rotation,
                VfxObject.transform);
            var inst = obj.GetOrAddComponent<VfxInstance>();
            inst.SetSourceEntry(entry);

            return inst;
        }

        private static void FloatingOriginManager_OnOriginShifted(Vector3 offsetDelta)
        {
            VfxObject.transform.position = FloatingOriginManager.Offset.Data;
        }
    }
}