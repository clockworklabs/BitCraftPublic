using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.Audio
{
    public class CombatActionAudio
    {
        private CombatActionAudioMap _map;

        public CombatActionAudio(CombatActionAudioMap map)
        {
            _map = map;

            AttackImpactHandler.OnDamageVfxPlayed += OnCombatActionVfx;
        }

        public void OnCombatActionVfx(Vector3 worldPos, int combatActionId)
        {
            if (_map.GetEntry(combatActionId.ToString(), out var entry))
            {
                Audio.PlayOneShot(entry.impactAudio, worldPos);
            }
        }
    }
}