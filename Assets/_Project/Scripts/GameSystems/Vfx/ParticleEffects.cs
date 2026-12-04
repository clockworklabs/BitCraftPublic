using System;
using System.Collections.Generic;
using BitCraft.IconsTool;
using UnityEngine;
using UnityEngine.VFX;

namespace BitCraft.VFX
{
    /// <summary>
    /// Ambient particle groups that players can turn off for performance. Effects outside these groups
    /// (players, combat, abilities, click feedback, ...) are never touched.
    /// </summary>
    public enum ParticleCategory
    {
        None,
        Buildings,
        Resources,
        Biomes,
    }

    /// <summary>
    /// Applies the "Particles" graphics preferences. Each category can be turned off on its own; "Disable all
    /// particles" is kept in sync with the categories (see <see cref="LinkSettingsToggles"/>).
    /// Building and resource models are tagged with a <see cref="ParticleCategoryGroup"/> when they spawn,
    /// and biome ambience is not spawned at all while it is disabled (see AtmosphericManager).
    /// </summary>
    public static class ParticleEffects
    {
        /// <summary>Raised with the category whose effective state changed and whether it is now disabled.</summary>
        public static event Action<ParticleCategory, bool> CategoryToggled;

        private static readonly ParticleCategory[] Categories =
        {
            ParticleCategory.Buildings,
            ParticleCategory.Resources,
            ParticleCategory.Biomes,
        };

        private static readonly bool[] DisabledByCategory = new bool[Enum.GetValues(typeof(ParticleCategory)).Length];
        private static bool _initialized;

        public static void Init()
        {
            if (_initialized)
                return;

            _initialized = true;
            NormalizeSavedToggles();
            UserPrefs.DisableParticles.ValueChanged += OnPrefChanged;
            UserPrefs.DisableBuildingParticles.ValueChanged += OnPrefChanged;
            UserPrefs.DisableResourceParticles.ValueChanged += OnPrefChanged;
            UserPrefs.DisableBiomeParticles.ValueChanged += OnPrefChanged;
            Refresh();
        }

        public static bool IsDisabled(ParticleCategory category) => DisabledByCategory[(int)category];

        private static bool _syncingToggles;

        /// <summary>
        /// Keeps the settings toggles consistent while they are edited: "Disable all particles" checks or unchecks
        /// every category, and it is checked exactly when every category is. Works on the staged (unapplied) values
        /// so the menu updates as the player clicks. Called from the UserPrefs static constructor, so it is active
        /// on every settings screen, including before the game world loads.
        /// </summary>
        internal static void LinkSettingsToggles()
        {
            UserPrefs.DisableParticles.OnDirty += OnAllToggleEdited;
            UserPrefs.DisableBuildingParticles.OnDirty += OnCategoryToggleEdited;
            UserPrefs.DisableResourceParticles.OnDirty += OnCategoryToggleEdited;
            UserPrefs.DisableBiomeParticles.OnDirty += OnCategoryToggleEdited;
        }

        private static void OnAllToggleEdited()
        {
            if (_syncingToggles)
                return;

            _syncingToggles = true;
            bool all = UserPrefs.DisableParticles.TargetValue;
            UserPrefs.DisableBuildingParticles.TargetValue = all;
            UserPrefs.DisableResourceParticles.TargetValue = all;
            UserPrefs.DisableBiomeParticles.TargetValue = all;
            _syncingToggles = false;
        }

        private static void OnCategoryToggleEdited()
        {
            if (_syncingToggles)
                return;

            _syncingToggles = true;
            UserPrefs.DisableParticles.TargetValue = UserPrefs.DisableBuildingParticles.TargetValue
                                                     && UserPrefs.DisableResourceParticles.TargetValue
                                                     && UserPrefs.DisableBiomeParticles.TargetValue;
            _syncingToggles = false;
        }

        /// <summary>Fixes saved values that predate the linked toggles (e.g. "all" on with every category off).</summary>
        private static void NormalizeSavedToggles()
        {
            bool allCategories = UserPrefs.DisableBuildingParticles.Value
                                 && UserPrefs.DisableResourceParticles.Value
                                 && UserPrefs.DisableBiomeParticles.Value;
            if (UserPrefs.DisableParticles.Value == allCategories)
                return;

            if (UserPrefs.DisableParticles.Value)
                OnAllToggleEdited();
            else
                OnCategoryToggleEdited();

            foreach (var pref in new UserPref[]
                     {
                         UserPrefs.DisableParticles, UserPrefs.DisableBuildingParticles,
                         UserPrefs.DisableResourceParticles, UserPrefs.DisableBiomeParticles,
                     })
            {
                pref.Apply();
                pref.Save();
            }
        }

        private static void OnPrefChanged(bool _) => Refresh();

        private static void Refresh()
        {
            bool all = UserPrefs.DisableParticles.Value;
            foreach (var category in Categories)
            {
                bool disabled = all || IsCategoryPrefSet(category);
                if (DisabledByCategory[(int)category] == disabled)
                    continue;

                DisabledByCategory[(int)category] = disabled;
                ParticleCategoryGroup.OnCategoryToggled(category, disabled);
                VfxInstance.OnParticleCategoryToggled(category, disabled);
                CategoryToggled?.Invoke(category, disabled);
            }
        }

        private static bool IsCategoryPrefSet(ParticleCategory category) => category switch
        {
            ParticleCategory.Buildings => UserPrefs.DisableBuildingParticles.Value,
            ParticleCategory.Resources => UserPrefs.DisableResourceParticles.Value,
            ParticleCategory.Biomes => UserPrefs.DisableBiomeParticles.Value,
            _ => false,
        };
    }

    /// <summary>
    /// Marks a spawned model (building, resource, ...) as belonging to a <see cref="ParticleCategory"/> and
    /// hides the particle systems and visual effect graphs under it while that category is disabled.
    /// Effects owned by an awake <see cref="VfxInstance"/> are handed to it, so they come back through Emit.
    /// </summary>
    public class ParticleCategoryGroup : MonoBehaviour
    {
        private static readonly List<ParticleCategoryGroup> ActiveGroups = new(1024);
        private static readonly Dictionary<int, bool> PrefabHasEffectsCache = new(512);

        // Shared buffers: groups are suppressed one at a time on the main thread.
        private static readonly List<ParticleSystem> SystemBuffer = new(64);
        private static readonly List<VisualEffect> GraphBuffer = new(16);
        private static readonly HashSet<VfxInstance> OwnerBuffer = new();

        public ParticleCategory Category { get; private set; }

        private bool _suppressed;
        private int _activeIndex = -1;
        private readonly List<ParticleSystem> _stoppedLoopingSystems = new();
        private readonly List<ParticleSystem> _mutedEmitters = new();
        private readonly List<ParticleSystemRenderer> _hiddenRenderers = new();
        private readonly List<VisualEffect> _disabledGraphs = new();

        /// <summary>
        /// Whether models of this prefab can show particles: baked systems or graphs, or VFX sources that spawn
        /// effects with the model as emitter. Cached per prefab so particle-free models are never tagged.
        /// </summary>
        public static bool PrefabHasEffects(GameObject prefab)
        {
            if (prefab == null)
                return false;

            int id = prefab.GetInstanceID();
            if (!PrefabHasEffectsCache.TryGetValue(id, out bool hasEffects))
            {
                hasEffects = prefab.GetComponentInChildren<ParticleSystem>(true) != null
                             || prefab.GetComponentInChildren<VisualEffect>(true) != null
                             || prefab.GetComponentInChildren<VFXSource>(true) != null;
                PrefabHasEffectsCache[id] = hasEffects;
            }

            return hasEffects;
        }

        public static void Tag(GameObject model, ParticleCategory category)
        {
            if (category == ParticleCategory.None)
            {
                // A pooled model can be reused by a feature without a category.
                if (model.TryGetComponent<ParticleCategoryGroup>(out var existing))
                    existing.SetCategory(ParticleCategory.None);
                return;
            }

            model.GetOrAddComponent<ParticleCategoryGroup>().SetCategory(category);
        }

        internal static void OnCategoryToggled(ParticleCategory category, bool disabled)
        {
            for (int i = ActiveGroups.Count - 1; i >= 0; i--)
            {
                if (ActiveGroups[i].Category == category)
                    ActiveGroups[i].SetSuppressed(disabled);
            }
        }

        private void SetCategory(ParticleCategory category)
        {
            if (Category == category)
                return;

            Category = category;
            if (isActiveAndEnabled)
                SetSuppressed(ParticleEffects.IsDisabled(category));
        }

        private void OnEnable()
        {
            _activeIndex = ActiveGroups.Count;
            ActiveGroups.Add(this);
            SetSuppressed(ParticleEffects.IsDisabled(Category));
        }

        private void OnDisable()
        {
            // Swap-remove by stored index: thousands of resources can despawn at once (e.g. on teleport).
            if (_activeIndex >= 0 && _activeIndex < ActiveGroups.Count && ReferenceEquals(ActiveGroups[_activeIndex], this))
            {
                var last = ActiveGroups[ActiveGroups.Count - 1];
                ActiveGroups[_activeIndex] = last;
                last._activeIndex = _activeIndex;
                ActiveGroups.RemoveAt(ActiveGroups.Count - 1);
            }
            _activeIndex = -1;

            // Pooled models must not carry muted emitters or hidden renderers into their next use.
            SetSuppressed(false);
        }

        private void SetSuppressed(bool suppressed)
        {
            if (suppressed)
                Suppress();
            else if (_suppressed)
                Restore();
        }

        private void Suppress()
        {
            _suppressed = true;

            // Re-collected every time, including inactive children: models gain effects after spawning and switch
            // children on later (day/night lamps, passive craft displays, construction stages).
            SystemBuffer.Clear();
            GetComponentsInChildren(true, SystemBuffer);
            foreach (var ps in SystemBuffer)
            {
                if (VfxInstance.TryGetOwner(ps, out var owner))
                {
                    OwnerBuffer.Add(owner);
                    continue;
                }

                if (ps.isPlaying && ps.main.loop && !_stoppedLoopingSystems.Contains(ps))
                    _stoppedLoopingSystems.Add(ps);

                ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);

                // Muting emission keeps anything that plays or activates it later (animation events, scripts,
                // play on awake) from spawning particles at all, so it costs nothing while hidden.
                var emission = ps.emission;
                if (emission.enabled)
                {
                    emission.enabled = false;
                    _mutedEmitters.Add(ps);
                }

                if (ps.TryGetComponent<ParticleSystemRenderer>(out var psRenderer) && psRenderer.enabled)
                {
                    psRenderer.enabled = false;
                    _hiddenRenderers.Add(psRenderer);
                }
            }
            SystemBuffer.Clear();

            GraphBuffer.Clear();
            GetComponentsInChildren(true, GraphBuffer);
            foreach (var graph in GraphBuffer)
            {
                if (VfxInstance.TryGetOwner(graph, out var owner))
                {
                    OwnerBuffer.Add(owner);
                    continue;
                }

                if (!graph.enabled)
                    continue;

                graph.enabled = false;
                _disabledGraphs.Add(graph);
            }
            GraphBuffer.Clear();

            // Once per owner, not once per child system.
            foreach (var owner in OwnerBuffer)
                owner.SuppressParticles(Category);
            OwnerBuffer.Clear();
        }

        private void Restore()
        {
            _suppressed = false;

            foreach (var ps in _mutedEmitters)
            {
                if (ps != null)
                {
                    var emission = ps.emission;
                    emission.enabled = true;
                }
            }

            foreach (var psRenderer in _hiddenRenderers)
            {
                if (psRenderer != null)
                    psRenderer.enabled = true;
            }

            foreach (var ps in _stoppedLoopingSystems)
            {
                if (ps != null && ps.gameObject.activeInHierarchy && !ps.isPlaying)
                    ps.Play(false);
            }

            foreach (var graph in _disabledGraphs)
            {
                if (graph != null)
                    graph.enabled = true;
            }

            _mutedEmitters.Clear();
            _hiddenRenderers.Clear();
            _stoppedLoopingSystems.Clear();
            _disabledGraphs.Clear();
        }
    }
}
