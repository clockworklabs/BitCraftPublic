using System;
using System.Collections;
using BitCraft.Audio;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.VFX
{
    public class VfxBench_RecipePerformancePreview : MonoBehaviour
    {
        public Animator animator;
        public RecipePerformance performance;
        public float loopTime = 5.0f;

        private int actionId;
        private IEntity _entity;
        private AudioInstance _loopingAudio;

        private void OnEnable()
        {
            AnimationAudio.OnAnimationEvent += OnAnimationEvent;
            actionId = (int)AbstractPlayerActionAnimator.GetActionForAnimationStateName(performance.animationSet.StartAnimation);
            animator.SetFloat("ExtractSpeed", 1.0f);
            StartCoroutine(AnimLoop());

            var loopRef = performance.audioMap.loopingAudio;

            if (loopRef.IsNull)
            {
                return;
            }
            _loopingAudio = Audio.Audio.CreateInstance(loopRef, transform);
            _loopingAudio.Follow(transform);
            _loopingAudio.Play();
        }

        private void OnDisable()
        {
            AnimationAudio.OnAnimationEvent -= OnAnimationEvent;
            StopAllCoroutines();

            if (_loopingAudio == null)
            {
                return;
            }
            _loopingAudio.StopAndRelease();
            _loopingAudio = null;
        }

        private void Awake()
        {
            _entity = GetComponentInParent<IEntity>();
        }

        private IEnumerator AnimLoop()
        {
            while (true)
            {
                _loopingAudio?.Play();
                animator.SetInteger("BaseActionID", actionId);
                animator.SetTrigger("BaseActionStartTrigger");

                yield return new WaitForSeconds(loopTime);

                _loopingAudio?.Stop();
                animator.SetTrigger("BaseActionEndTrigger");

                yield return new WaitForSeconds(2.0f);
            }
        }

        private void OnAnimationEvent(ulong entityid, Vector3 worldpos, AnimationEvent ev)
        {
            if (entityid != _entity.EntityId)
            {
                return;
            }

            if (performance.audioMap.GetEntry(ev.stringParameter, out var entry))
            {
                Audio.Audio.PlayOneShot(entry.audio, transform.position);
            }
        }
    }
}