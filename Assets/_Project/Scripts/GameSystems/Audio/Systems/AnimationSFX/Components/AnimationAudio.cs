using System;
using Sirenix.OdinInspector;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.Audio
{
    public class AnimationAudio : MonoBehaviour
    {
        [SerializeField]
        private AnimationSFX sfx;

        [ShowInInspector, HideInEditorMode]
        public AnimationClip DominantClip { get; private set; }

        [ShowIf("@this.sfx != null && this.sfx.footsteps.FootstepsEnabled")]
        [SerializeField]
        [InlineProperty]
        [HideLabel]
        [FoldoutGroup("Footsteps")]
        private FootstepAudio footstepAudio;

        private Animator _animator;
        private IEntity _entity;
        private AudioInstance _aliveLoopInstance;

        private AnimAudioLoopPlayer _looper;
        private int _prevStateHash;
        private List<AnimatorClipInfo> _playingClips = new();

        public AnimationSFX SFX => sfx;
        public FootstepAudio FootstepAudio => footstepAudio;

        public delegate void AudioAnimationEventHandler(ulong entityId, Vector3 worldPos, AnimationEvent ev);
        public static event AudioAnimationEventHandler OnAnimationEvent;

        public delegate void AnimationStateChangeHandler(ulong entityId, int newStateNameHash, Transform playerTransform);
        public static event AnimationStateChangeHandler OnAnimationStateChanged;

        // Automatically called by AnimationEvents on the animation timeline
        public void TriggerAudio(AnimationEvent ev)
        {
            if (SFX.eventClips.TryGetAudioForEvent(ev, out var audio))
            {
                var volume = Audio.GetAudioVolumeForEntity(_entity?.EntityId ?? 0);
                Audio.PlayOneShot(audio, transform, 0, transform.position, volume);
            }

            OnAnimationEvent?.Invoke(_entity.EntityId, transform.position, ev);
        }

#if UNITY_EDITOR
        public void Construct(AnimationSFX sfx)
        {
            this.sfx = sfx;
            footstepAudio = new FootstepAudio { animAudio = this };
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif

        private void Awake()
        {
            _entity = GetComponentInParent<IEntity>();
            _animator = GetComponent<Animator>();
            if (!_animator)
            {
                Debug.LogError("AnimationAudio does not have an Animator component on the same gameobject! This will result in broken audio for this entity.", this);
                enabled = false;
            }
        }

        private void Start()
        {
            _looper = new AnimAudioLoopPlayer(gameObject, sfx);
            footstepAudio?.Start(_entity);

            if (sfx.loopAudio.LoopWhileAlive.IsNull)
            {
                return;
            }
            _aliveLoopInstance = Audio.CreateInstance(sfx.loopAudio.LoopWhileAlive, transform);
            _aliveLoopInstance.Follow(transform);
            _aliveLoopInstance.Play();

            if (SpacetimeService.conn != null)
            {
                SpacetimeService.conn.Db.HealthState.OnUpdate += OnHealthUpdate;
            }
        }

        private void OnHealthUpdate(EventContext context, HealthState oldrow, HealthState newrow)
        {
            if (newrow.EntityId != _entity.EntityId)
            {
                return;
            }

            var died = oldrow.Health > 0 && newrow.Health <= 0;
            if (!died)
            {
                return;
            }

            if (_aliveLoopInstance == null)
            {
                return;
            }

            _aliveLoopInstance.StopAndRelease();
        }

        private void Update()
        {
            _animator.GetCurrentAnimatorClipInfo(0, _playingClips);
            DominantClip = GetDominantClip();
            _looper.PlayLoopingAudioFor(DominantClip);

            if (sfx.footsteps.FootstepsEnabled)
            {
                footstepAudio?.UpdateFootsteps();
            }

            var stateHash = _animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
            if (stateHash != _prevStateHash)
            {
                OnAnimationStateChanged?.Invoke(_entity.EntityId, stateHash, transform);
                _prevStateHash = stateHash;
            }
        }

        private void OnDrawGizmos()
        {
            footstepAudio?.OnDrawGizmos();
        }

        private void OnDestroy()
        {
            _looper?.Cleanup();
            footstepAudio?.Cleanup();

            if (_aliveLoopInstance == null)
            {
                return;
            }

            _aliveLoopInstance.StopAndRelease();
            _aliveLoopInstance = null;

            if (SpacetimeService.conn != null)
            {
                SpacetimeService.conn.Db.HealthState.OnUpdate -= OnHealthUpdate;
            }
        }

        private AnimationClip GetDominantClip()
        {
            for (int i = 0; i < _playingClips.Count; i++)
            {
                if (_playingClips[i].weight > 0.5f)
                    return _playingClips[i].clip;
            }
            return null;
        }
    }
}