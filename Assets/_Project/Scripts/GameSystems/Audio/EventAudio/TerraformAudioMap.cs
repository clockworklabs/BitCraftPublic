using UnityEngine;
using EventContext = BitCraft.Spacetime.EventContext;
using TerraformProgressState = BitCraft.Spacetime.TerraformProgressState;

namespace BitCraft.Audio
{
    public class TerraformAudioMap : ScriptableObject
    {
        public AudioReference TerraformUpAudio;
        public AudioReference TerraformDownAudio;
    }

    public class TerraformAudio
    {
        private TerraformAudioMap map;

        public TerraformAudio(TerraformAudioMap map)
        {
            this.map = map;

            SpacetimeService.conn.Db.TerraformProgressState.OnUpdate += TerraformProgressState_OnUpdate;
        }

        private void TerraformProgressState_OnUpdate(EventContext _, TerraformProgressState oldValue, TerraformProgressState newValue)
        {
            if (oldValue.NextHeightTarget == newValue.NextHeightTarget
                || oldValue.FinalHeightTarget != newValue.FinalHeightTarget
                || newValue.Progress != 0)
            {
                return;
            }

            if (!MainSceneController.Shared.VisibleEntityManager.Buildings.TryGetValue(newValue.EntityId, out var terraformSite))
            {
                return;
            }

            var audio = newValue.NextHeightTarget - oldValue.NextHeightTarget > 0
                ? map.TerraformUpAudio
                : map.TerraformDownAudio;
            Audio.PlayOneShot(audio, terraformSite.GetRootPosition());
        }
    }
}