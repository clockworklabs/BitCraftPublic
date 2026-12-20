using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if GPU_INSTANCER
using GPUInstancer;
#endif
using Object = UnityEngine.Object;

namespace BitCraft.Tools
{
    /// <summary>
    /// Draws the instanced hex terrain (columns, side and top decorations). Prototypes are identified by
    /// their prefab GameObject; each has a matrix array owned by <see cref="HexTileTerrainBuilder"/>.
    /// Uses GPU Instancer when it is installed and a scene manager is available, otherwise falls back to
    /// Unity's built-in Graphics.RenderMeshInstanced.
    /// </summary>
    public abstract class TerrainInstanceRenderer
    {
        public static TerrainInstanceRenderer Create(Object gpuInstancerPrefabManager)
        {
#if GPU_INSTANCER
            if (gpuInstancerPrefabManager is GPUInstancerPrefabManager manager && manager != null)
            {
                return new GpuInstancerTerrainRenderer(manager);
            }
#endif
            return new BuiltinTerrainInstanceRenderer();
        }

        /// <summary>Floating origin offset that distance-density thinning measures from.</summary>
        public static void SetDistanceDensityOrigin(Vector3 offset)
        {
#if GPU_INSTANCER
            GPUInstancerAPI.DistanceDensityOriginOffset = offset;
#endif
        }

        /// <summary>Whether this prefab can be drawn by this renderer.</summary>
        public abstract bool IsValidPrototype(GameObject prefab);

        /// <summary>Registers a runtime copy of <paramref name="original"/> as a new prototype and returns the copy's object, which the caller may modify before first use.</summary>
        public abstract GameObject ClonePrototype(GameObject original);

        /// <summary>Called when the matrix array was (re)allocated.</summary>
        public abstract void Initialize(GameObject prefab, Matrix4x4[] matrices);

        /// <summary>Called when entries of an already initialized matrix array changed.</summary>
        public abstract void UpdateMatrices(GameObject prefab, Matrix4x4[] matrices);

        /// <summary>Called when only <paramref name="count"/> entries starting at <paramref name="start"/> changed.</summary>
        public virtual void UpdateMatrices(GameObject prefab, Matrix4x4[] matrices, int start, int count) => UpdateMatrices(prefab, matrices);

        /// <summary>Thins instances with distance from the camera (x, y: near range, z, w: far range), keeping <paramref name="farFraction"/> of them far away.</summary>
        public virtual void SetDistanceDensity(GameObject prefab, Vector4 parameters, float farFraction) { }

        /// <summary>Replaces the materials this prototype is drawn with, without touching the prefab's own renderers.</summary>
        public abstract void ReplaceMaterials(GameObject prefab, System.Func<Material, Material> replace);

        public abstract void Release(GameObject prefab);

        /// <summary>Unregisters a prototype created with <see cref="ClonePrototype"/>. The caller destroys the returned object.</summary>
        public virtual void RemovePrototype(GameObject prefab) => Release(prefab);

        public virtual void StartEditorSimulation() { }
        public virtual void StopEditorSimulation() { }
    }

#if GPU_INSTANCER
    public sealed class GpuInstancerTerrainRenderer : TerrainInstanceRenderer
    {
        private readonly GPUInstancerPrefabManager _manager;
        private readonly Dictionary<GameObject, GPUInstancerPrefabPrototype> _prototypeByPrefab = new();

        public GpuInstancerTerrainRenderer(GPUInstancerPrefabManager manager)
        {
            _manager = manager;
        }

        private GPUInstancerPrefabPrototype GetPrototype(GameObject prefab)
        {
            if (prefab == null)
            {
                return null;
            }

            if (!_prototypeByPrefab.TryGetValue(prefab, out var prototype))
            {
                var gpuiPrefab = prefab.GetComponent<GPUInstancerPrefab>();
                prototype = gpuiPrefab != null ? gpuiPrefab.prefabPrototype : null;
                _prototypeByPrefab.Add(prefab, prototype);
            }

            return prototype;
        }

        public override bool IsValidPrototype(GameObject prefab) => GetPrototype(prefab) != null;

        public override GameObject ClonePrototype(GameObject original)
        {
            var copy = GPUInstancerAPI.ClonePrototypeAtRuntime(_manager, GetPrototype(original));
            copy.prefabObject = Object.Instantiate(copy.prefabObject);
            _prototypeByPrefab[copy.prefabObject] = copy;
            return copy.prefabObject;
        }

        public override void Initialize(GameObject prefab, Matrix4x4[] matrices)
        {
            GPUInstancerAPI.InitializeWithMatrix4x4Array(_manager, GetPrototype(prefab), matrices);
        }

        public override void UpdateMatrices(GameObject prefab, Matrix4x4[] matrices)
        {
            GPUInstancerAPI.UpdateVisibilityBufferWithMatrix4x4Array(_manager, GetPrototype(prefab), matrices);
        }

        public override void UpdateMatrices(GameObject prefab, Matrix4x4[] matrices, int start, int count)
        {
            GPUInstancerAPI.UpdateVisibilityBufferWithMatrix4x4Array(_manager, GetPrototype(prefab), matrices, start, start, count);
        }

        public override void SetDistanceDensity(GameObject prefab, Vector4 parameters, float farFraction)
        {
            var prototype = GetPrototype(prefab);
            prototype.distanceDensityParameters = parameters;
            prototype.distanceDensityFarFraction = farFraction;
        }

        public override void ReplaceMaterials(GameObject prefab, System.Func<Material, Material> replace)
        {
            var prototype = GetPrototype(prefab);
            var data = prototype != null ? _manager.GetRuntimeData(prototype) : null;
            if (data == null)
            {
                return;
            }

            foreach (var lod in data.instanceLODs)
            foreach (var renderer in lod.renderers)
            for (var i = 0; i < renderer.materials.Count; i++)
            {
                renderer.materials[i] = replace(renderer.materials[i]);
            }
        }

        public override void Release(GameObject prefab)
        {
            GPUInstancerAPI.ReleaseInstanceBuffers(_manager, GetPrototype(prefab));
            _prototypeByPrefab.Remove(prefab);
        }

        public override void RemovePrototype(GameObject prefab)
        {
            var prototype = GetPrototype(prefab);
            _prototypeByPrefab.Remove(prefab);
            if (prototype == null)
            {
                return;
            }

            if (_manager != null)
            {
                GPUInstancerAPI.RemovePrototypeAtRuntime(_manager, prototype);
            }

            Object.Destroy(prototype);
        }

#if UNITY_EDITOR
        public override void StartEditorSimulation() => GPUInstancerAPI.StartEditorSimulation(_manager);
        public override void StopEditorSimulation() => GPUInstancerAPI.StopEditorSimulation(_manager);
#endif
    }
#endif

    /// <summary>
    /// Fallback used when GPU Instancer is not installed: draws every prototype's LOD0 meshes each frame
    /// with Graphics.RenderMeshInstanced. No GPU culling or LODs, so it costs more frame time than GPU
    /// Instancer, but the terrain renders correctly.
    /// </summary>
    public sealed class BuiltinTerrainInstanceRenderer : TerrainInstanceRenderer
    {
        private const int MaxInstancesPerCall = 1023;

        private sealed class DrawItem
        {
            public Mesh Mesh;
            public int SubMesh;
            public RenderParams Params;
            public Matrix4x4 Local;
            public bool IsIdentity;
            public Matrix4x4[] Combined;
        }

        private sealed class Prototype
        {
            public readonly List<DrawItem> Items = new();
            public Matrix4x4[] Matrices;
        }

        private static readonly Dictionary<Material, Material> InstancedMaterialBySource = new();
        private static readonly Bounds WorldBounds = new(Vector3.zero, Vector3.one * 1_000_000f);

        private readonly Dictionary<GameObject, Prototype> _prototypes = new();
        private Driver _driver;

        public override bool IsValidPrototype(GameObject prefab) =>
            prefab != null && prefab.GetComponentInChildren<MeshFilter>(true) != null;

        public override GameObject ClonePrototype(GameObject original) => Object.Instantiate(original);

        public override void Initialize(GameObject prefab, Matrix4x4[] matrices)
        {
            if (prefab == null)
            {
                return;
            }

            if (!_prototypes.TryGetValue(prefab, out var prototype))
            {
                prototype = BuildPrototype(prefab);
                _prototypes.Add(prefab, prototype);
            }

            prototype.Matrices = matrices;
            Recombine(prototype);
            EnsureDriver();
        }

        public override void UpdateMatrices(GameObject prefab, Matrix4x4[] matrices)
        {
            if (prefab != null && _prototypes.TryGetValue(prefab, out var prototype))
            {
                prototype.Matrices = matrices;
                Recombine(prototype);
            }
            else
            {
                Initialize(prefab, matrices);
            }
        }

        public override void ReplaceMaterials(GameObject prefab, System.Func<Material, Material> replace)
        {
            if (prefab == null || !_prototypes.TryGetValue(prefab, out var prototype))
            {
                return;
            }

            foreach (var item in prototype.Items)
            {
                item.Params.material = replace(item.Params.material);
            }
        }

        public override void Release(GameObject prefab)
        {
            if (prefab != null)
            {
                _prototypes.Remove(prefab);
            }
        }

        private static Prototype BuildPrototype(GameObject prefab)
        {
            var prototype = new Prototype();
            var root = prefab.transform;

            IEnumerable<Renderer> renderers;
            var lodGroup = prefab.GetComponentInChildren<LODGroup>(true);
            if (lodGroup != null && lodGroup.lodCount > 0)
            {
                renderers = lodGroup.GetLODs()[0].renderers;
            }
            else
            {
                renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
            }

            foreach (var renderer in renderers)
            {
                if (renderer == null || !renderer.enabled || !IsActiveBelowRoot(renderer.transform, root))
                {
                    continue;
                }

                var filter = renderer.GetComponent<MeshFilter>();
                var mesh = filter != null ? filter.sharedMesh : null;
                if (mesh == null)
                {
                    continue;
                }

                var local = root.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                var materials = renderer.sharedMaterials;
                for (var subMesh = 0; subMesh < mesh.subMeshCount && subMesh < materials.Length; subMesh++)
                {
                    var material = GetInstancedMaterial(materials[subMesh]);
                    if (material == null)
                    {
                        continue;
                    }

                    prototype.Items.Add(new DrawItem
                    {
                        Mesh = mesh,
                        SubMesh = subMesh,
                        Local = local,
                        IsIdentity = local.isIdentity,
                        Params = new RenderParams(material)
                        {
                            worldBounds = WorldBounds,
                            shadowCastingMode = renderer.shadowCastingMode,
                            receiveShadows = renderer.receiveShadows,
                            layer = renderer.gameObject.layer,
                        },
                    });
                }
            }

            return prototype;
        }

        private static bool IsActiveBelowRoot(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
            {
                if (!t.gameObject.activeSelf)
                {
                    return false;
                }
            }

            return true;
        }

        private static Material GetInstancedMaterial(Material source)
        {
            if (source == null)
            {
                return null;
            }

            if (source.enableInstancing)
            {
                return source;
            }

            if (!InstancedMaterialBySource.TryGetValue(source, out var instanced))
            {
                instanced = new Material(source) { name = source.name + " (Instanced)", enableInstancing = true };
                InstancedMaterialBySource.Add(source, instanced);
            }

            return instanced;
        }

        private static void Recombine(Prototype prototype)
        {
            var source = prototype.Matrices;
            if (source == null)
            {
                return;
            }

            foreach (var item in prototype.Items)
            {
                if (item.IsIdentity)
                {
                    item.Combined = source;
                    continue;
                }

                if (item.Combined == null || item.Combined.Length != source.Length || item.Combined == source)
                {
                    item.Combined = new Matrix4x4[source.Length];
                }

                for (var i = 0; i < source.Length; i++)
                {
                    item.Combined[i] = source[i] * item.Local;
                }
            }
        }

        private void Draw()
        {
            foreach (var prototype in _prototypes.Values)
            {
                if (prototype.Matrices == null)
                {
                    continue;
                }

                foreach (var item in prototype.Items)
                {
                    var matrices = item.Combined;
                    for (var start = 0; start < matrices.Length; start += MaxInstancesPerCall)
                    {
                        var count = Mathf.Min(MaxInstancesPerCall, matrices.Length - start);
                        Graphics.RenderMeshInstanced(item.Params, item.Mesh, item.SubMesh, matrices, count, start);
                    }
                }
            }
        }

        private void EnsureDriver()
        {
            if (_driver != null || !Application.isPlaying)
            {
                return;
            }

            var go = new GameObject(nameof(BuiltinTerrainInstanceRenderer)) { hideFlags = HideFlags.DontSave };
            _driver = go.AddComponent<Driver>();
            _driver.Owner = this;
        }

        private sealed class Driver : MonoBehaviour
        {
            public BuiltinTerrainInstanceRenderer Owner;

            private void LateUpdate() => Owner?.Draw();
        }
    }
}