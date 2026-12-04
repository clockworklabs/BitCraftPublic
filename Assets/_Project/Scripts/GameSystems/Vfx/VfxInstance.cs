using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Unity.Collections;
using UnityEngine;
using UnityEngine.VFX;

namespace BitCraft.VFX
{
    public class VfxInstance : MonoBehaviour
    {
        public GameObject EmittingGameObject { get; set; }
        public VfxLibrary.Entry VfxEntry { get; private set; }
        public bool BelongsInPool => VfxEntry != null;
        public bool InPool { get; set; }

        private ParticleSystem[] _particles;
        private VisualEffect[] _vfxGraphs;
        private TrailRenderer[] _trails;
        private IVfxAliveIndicator[] _otherVfx;
        private bool _vfxGraphHasEmitted;
        private bool _releaseWhenDone;
        private bool _hasLifetime;
        private float _timeRemaining;

        private bool _isFollowing;
        private Transform _follow;
        private Vector3 _followPosOffset;
        private Quaternion _followRotOffset;
        private bool _onlyFollowPos;

        // True between Emit and Stop.
        private bool _emitting;
        // True while particles and graphs are held back by a disabled particle category.
        private bool _emitSuppressed;
        private ParticleCategory _category;
        private int _activeIndex = -1;

        private static List<VfxInstance> TrailInstances = new List<VfxInstance>(512);
        private static readonly List<VfxInstance> ActiveInstances = new(1024);
        private static readonly Dictionary<int, VfxInstance> EffectOwners = new(4096);

        static VfxInstance()
        {
            FloatingOriginManager.OriginShifted += FloatingOriginManager_OriginShifted;
        }

        public void Play(Vector3 worldPosition, Quaternion sourceRotation, Vector3 sourceScale)
        {
            transform.position = worldPosition;
            transform.rotation = sourceRotation * (VfxEntry != null ? VfxEntry.prefab.transform.rotation : transform.rotation);
            transform.localScale = Vector3.Scale(sourceScale, VfxEntry != null ? VfxEntry.prefab.transform.localScale : transform.localScale);

            Stop();
            Emit();

            _releaseWhenDone = false;
            _hasLifetime = false;
            _vfxGraphHasEmitted = false;
        }

        public void Play(Vector3 worldPosition)
        {
            Play(worldPosition, Quaternion.identity, Vector3.one);
        }

        public void Play()
        {
            Play(transform.position);
        }

        public void Emit()
        {
            _emitting = true;
            _category = ResolveCategory();
            _emitSuppressed = ParticleEffects.IsDisabled(_category);
            if (!_emitSuppressed)
            {
                PlayParticlesAndGraphs();
            }

            if (_trails != null)
            {
                foreach (var t in _trails)
                {
                    t.emitting = true;
                }
            }
        }

        private void PlayParticlesAndGraphs()
        {
            if (_particles != null)
            {
                foreach (var p in _particles)
                {
                    p.Play(false);
                }
            }

            if (_vfxGraphs != null)
            {
                foreach (var v in _vfxGraphs)
                {
                    v.Play();
                }
            }
        }

        private void ClearParticlesAndGraphs()
        {
            if (_particles != null)
            {
                foreach (var p in _particles)
                {
                    p.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            if (_vfxGraphs != null)
            {
                foreach (var v in _vfxGraphs)
                {
                    v.Reinit();
                    v.Stop();
                }
            }
        }

        private ParticleCategory ResolveCategory()
        {
            // Baked effects sit under their tagged model; pooled ones are parented to the VFX root, so use the emitter.
            var group = GetComponentInParent<ParticleCategoryGroup>(true);
            if (group == null && EmittingGameObject != null)
                group = EmittingGameObject.GetComponentInParent<ParticleCategoryGroup>(true);
            if (group != null)
                return group.Category;

            // Baked effects can be unparented to follow their model (tree felling); they keep their model's category.
            return BelongsInPool ? ParticleCategory.None : _category;
        }

        internal void SuppressParticles(ParticleCategory category)
        {
            _category = category;

            // Effects can start without Emit (play on awake), so anything still emitting counts as emitting.
            if (!_emitting && _particles != null)
            {
                foreach (var p in _particles)
                {
                    if (p.isPlaying)
                    {
                        _emitting = true;
                        break;
                    }
                }
            }

            ClearParticlesAndGraphs();
            _emitSuppressed = true;
        }

        internal static bool TryGetOwner(Component effect, out VfxInstance owner)
        {
            return EffectOwners.TryGetValue(effect.GetInstanceID(), out owner) && owner != null;
        }

        internal static void OnParticleCategoryToggled(ParticleCategory category, bool disabled)
        {
            for (int i = ActiveInstances.Count - 1; i >= 0; i--)
            {
                var instance = ActiveInstances[i];
                if (instance._category != category)
                    continue;

                if (disabled)
                {
                    instance.SuppressParticles(category);
                }
                else if (instance._emitSuppressed && instance._emitting)
                {
                    // Instances that stopped while suppressed stay suppressed, so AllParticlesDone can release them.
                    instance._emitSuppressed = false;
                    instance.PlayParticlesAndGraphs();
                }
            }
        }

        public void Stop()
        {
            _emitting = false;
            if (_particles != null)
            {
                foreach (var p in _particles)
                {
                    p.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                }
            }

            if (_vfxGraphs != null)
            {
                foreach (var v in _vfxGraphs)
                {
                    v.Stop();
                }
            }

            if (_trails != null)
            {
                foreach (var t in _trails)
                {
                    t.emitting = false;
                }
            }
        }

        public void StopAndClear()
        {
            _emitting = false;
            if (_particles != null)
            {
                foreach (var p in _particles)
                {
                    p.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            if (_vfxGraphs != null)
            {
                foreach (var v in _vfxGraphs)
                {
                    v.Reinit();
                    v.Stop();
                }
            }

            if (_trails != null)
            {
                foreach (var t in _trails)
                {
                    t.emitting = false;
                    t.Clear();
                }
            }
        }

        public void StopAndRelease()
        {
            Stop();
            ReleaseWhenDone();
        }

        public void StopAfterDuration(float duration)
        {
            _hasLifetime = true;
            _timeRemaining = duration;
        }

        public void ReleaseWhenDone()
        {
            _releaseWhenDone = true;
        }

        public void ReleaseImmediate()
        {
            StopAndClear();
            Vfx.Release(this);
        }

        public void SetSourceEntry(VfxLibrary.Entry vfxEntry)
        {
            VfxEntry = vfxEntry;
        }

        public void Unparent()
        {
            transform.SetParent(Vfx.VfxObject.transform);
        }

        public void UnparentAndFollowParent(bool positionOnlyFollow)
        {
            var parent = transform.parent;

            Unparent();

            Follow(parent, positionOnlyFollow);
        }

        public void Follow(Transform t, bool positionOnlyFollow)
        {
            _follow = t;
            _followPosOffset = t.InverseTransformPoint(transform.position);
            _followRotOffset = Quaternion.Inverse(t.rotation) * transform.rotation;
            _onlyFollowPos = positionOnlyFollow;
            _isFollowing = true;
        }

        public void Unfollow()
        {
            _follow = null;
            _isFollowing = false;
        }

        private void Awake()
        {
            _particles = GetComponentsInChildren<ParticleSystem>();
            _vfxGraphs = GetComponentsInChildren<VisualEffect>();
            _trails = GetComponentsInChildren<TrailRenderer>();
            _otherVfx = GetComponentsInChildren<IVfxAliveIndicator>();

            foreach (var p in _particles)
                EffectOwners[p.GetInstanceID()] = this;
            foreach (var v in _vfxGraphs)
                EffectOwners[v.GetInstanceID()] = this;

            SetParticleSystemsCustomSimulationSpace();
        }

        private void OnDestroy()
        {
            if (_particles != null)
            {
                foreach (var p in _particles)
                    UnregisterOwnedEffect(p);
            }

            if (_vfxGraphs != null)
            {
                foreach (var v in _vfxGraphs)
                    UnregisterOwnedEffect(v);
            }
        }

        private void UnregisterOwnedEffect(Component effect)
        {
            // Children may already be destroyed; their instance id is still valid, so compare by reference.
            if (ReferenceEquals(effect, null))
                return;

            int id = effect.GetInstanceID();
            if (EffectOwners.TryGetValue(id, out var owner) && ReferenceEquals(owner, this))
                EffectOwners.Remove(id);
        }

        private void OnEnable()
        {
            _activeIndex = ActiveInstances.Count;
            ActiveInstances.Add(this);
            if (_trails != null && _trails.Length > 0)
            {
                TrailInstances.Add(this);
            }
        }

        private void OnDisable()
        {
            // Swap-remove by stored index: every tree bakes instances, and thousands can despawn at once.
            if (_activeIndex >= 0 && _activeIndex < ActiveInstances.Count && ReferenceEquals(ActiveInstances[_activeIndex], this))
            {
                var last = ActiveInstances[ActiveInstances.Count - 1];
                ActiveInstances[_activeIndex] = last;
                last._activeIndex = _activeIndex;
                ActiveInstances.RemoveAt(ActiveInstances.Count - 1);
            }
            _activeIndex = -1;
            if (_trails != null && _trails.Length > 0)
            {
                TrailInstances.RemoveSwapBack(this);
            }
            _releaseWhenDone = false;
        }

        private void SetParticleSystemsCustomSimulationSpace()
        {
            foreach (var ps in _particles)
            {
                var main = ps.main;
                if (main.simulationSpace != ParticleSystemSimulationSpace.World)
                {
                    continue;
                }

                main.simulationSpace = ParticleSystemSimulationSpace.Custom;
                main.customSimulationSpace = Vfx.VfxObject.transform;
            }
        }

        public void UpdateManual()
        {
            if (_hasLifetime)
            {
                _timeRemaining -= Time.deltaTime;
                if (_timeRemaining <= 0)
                    StopAndRelease();
            }

            if (_releaseWhenDone)
            {
                if (AllParticlesDone())
                    ReleaseImmediate();
            }

            if (_isFollowing)
            {
                if (!_follow)
                {
                    _isFollowing = false;
                    StopAndRelease();
                    return;
                }

                transform.position = _follow.TransformPoint(_followPosOffset);
                if (!_onlyFollowPos)
                    transform.rotation = _follow.rotation * _followRotOffset;
            }
        }

        private bool AllParticlesDone()
        {
            // Suppressed particles and graphs never emitted, and a graph that never emitted never reports done.
            if (_particles != null && !_emitSuppressed)
            {
                for (int i = 0; i < _particles.Length; i++)
                    if (_particles[i].IsAlive())
                        return false;
            }

            if (_vfxGraphs != null && !_emitSuppressed)
            {
                for (int i = 0; i < _vfxGraphs.Length; i++)
                {
                    if (_vfxGraphs[i].aliveParticleCount > 0)
                    {
                        // In the first few frames of a VisualEffect, HasAnySystemAwake returns false if nothing's been emitted yet.
                        _vfxGraphHasEmitted = true;
                    }
                    if (!_vfxGraphHasEmitted || _vfxGraphs[i].HasAnySystemAwake())
                    {
                        return false;
                    }
                }
            }

            if (_trails != null)
            {
                foreach (var trail in _trails)
                {
                    if (trail.positionCount > 0)
                    {
                        return false;
                    }
                }
            }

            if (_otherVfx != null)
            {
                for (int i = 0; i < _otherVfx.Length; i++)
                    if (_otherVfx[i].IsAlive)
                        return false;
            }

            return true;
        }

        private static void FloatingOriginManager_OriginShifted(Vector3 offsetDelta)
        {
            foreach (var i in TrailInstances)
            {
                i.OnOriginShifted(offsetDelta);
            }
        }

        private void OnOriginShifted(Vector3 offsetDelta)
        {
            //TODO: Fix trail renderers when shifting origin, moving the vertices doesn't work
            foreach (var trailRenderer in _trails)
            {
                trailRenderer.Clear();
            }
        }
    }
}