using BitCraft.Onboarding;
using UnityEngine;

namespace BitCraft.Audio
{
    public class WispEventsAudio
    {
        private WispEventsAudioMap map;

        public WispEventsAudio(WispEventsAudioMap map)
        {
            this.map = map;
            Companion.OnPoofIn += OnPoofIn;
            Companion.OnPoofOut += OnPoofOut;
        }

        private void OnPoofOut(Vector3 pos)
        {
            Audio.PlayOneShot(map.PoofOut, pos);
        }

        private void OnPoofIn(Vector3 pos)
        {
            Audio.PlayOneShot(map.PoofIn, pos);
        }
    }
}