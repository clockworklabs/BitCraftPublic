using BitCraft.VFX.Emitters;
using UnityEngine;

namespace BitCraft.Audio
{
    public class TreeFellingAudio
    {
        private TreeFellingAudioMap map;

        public TreeFellingAudio(TreeFellingAudioMap map)
        {
            this.map = map;
            OnTreeDepleted.OnTreeCut += OnTreeCut;
            OnTreeDepleted.OnTreeImpactGround += OnTreeImpact;
        }

        private void OnTreeImpact(Vector3 pos)
        {
            Audio.PlayOneShot(map.HitGround, pos);
        }

        private void OnTreeCut(Vector3 pos)
        {
            Audio.PlayOneShot(map.StartFalling, pos);
        }
    }
}