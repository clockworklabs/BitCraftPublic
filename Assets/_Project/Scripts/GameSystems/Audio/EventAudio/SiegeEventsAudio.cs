using BitCraft.Onboarding;
using UnityEngine;

namespace BitCraft.Audio
{
    public class SiegeEventsAudio
    {
        private SiegeEventsAudioMap map;

        public SiegeEventsAudio(SiegeEventsAudioMap map)
        {
            this.map = map;
            SiegeCannonVfx.OnShootStartAudio += OnShoot;
            SiegeCannonVfx.OnProjectileCollidedWithTowerAudio += OnTowerAudioHit;
            SiegeCannonVfx.OnProjectileCollidedWithShieldAudio += OnShieldAudioHit;
        }

        private void OnShoot(Vector3 pos)
        {
            Audio.PlayOneShot(map.SiegeEngineFire, pos);
        }

        private void OnTowerAudioHit(Vector3 pos)
        {
            Audio.PlayOneShot(map.ProjectileTowerCollision, pos);
        }

        private void OnShieldAudioHit(Vector3 pos)
        {
            Audio.PlayOneShot(map.ProjectileShieldCollision, pos);
        }
    }
}