using System.Collections;
using System.Collections.Generic;
using BitCraft.Onboarding;
using BitCraft.Spacetime;
using BitCraft.VFX.Emitters;
using UnityEngine;

namespace BitCraft.Audio
{
    public class LevelupAudio
    {
        private LevelupAudioMap map;

        public LevelupAudio(LevelupAudioMap map)
        {
            this.map = map;
            LevelUpEffectManager.OnLevelUpNearby += OnLevelupNearby;
        }

        private void OnLevelupNearby(SkillDesc skill, int level, Player player)
        {
            if (player.IsLocalPlayer)
            {
                if (map.GetEntry(skill.Name, out var uiAudio))
                {
                    Audio.PlayOneShot(uiAudio.Audio);
                }
            }

            Audio.PlayOneShot(map.levelUpWorldspaceSfx, player.transform.position);
        }
    }
}