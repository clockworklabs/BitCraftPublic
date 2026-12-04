using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Audio
{
    public class AnimAudioLoopPlayer
    {
        private GameObject entity;
        private Dictionary<AnimationClip, AudioInstance> instances;
        private AnimationSFX sfx;
        private AudioInstance currentlyPlayingInst;
        private AnimationClip currentlyPlayingClip;

        public AnimAudioLoopPlayer(GameObject entity, AnimationSFX sfx)
        {
            this.entity = entity;
            this.sfx = sfx;
            instances = new Dictionary<AnimationClip, AudioInstance>();
        }

        public void PlayLoopingAudioFor(AnimationClip clip)
        {
            if (clip == currentlyPlayingClip)
                return;
            currentlyPlayingClip = clip;

            var inst = GetAudioInstance(clip);

            if (currentlyPlayingInst != inst)
                currentlyPlayingInst?.Stop(fade: true);
            currentlyPlayingInst = inst;

            if (inst == null)
                return;

            if (!inst.IsPlaying())
                inst.Play();
        }

        public void Cleanup()
        {
            foreach (var inst in instances.Values)
            {
                inst?.StopAndRelease();
            }
        }

        private AudioInstance GetAudioInstance(AnimationClip clip)
        {
            if (!clip)
                return null;

            if (instances.TryGetValue(clip, out var inst))
                return inst;

            var audioRef = sfx.loopAudio.GetLoopingAudioForClip(clip);
            if (audioRef.HasValue)
            {
                var newInst = Audio.CreateInstance(audioRef.Value, entity.transform);
                newInst.Follow(entity);
                instances.Add(clip, newInst);
                return newInst;
            }
            else
            {
                instances.Add(clip, null);
                return null;
            }
        }
    }
}