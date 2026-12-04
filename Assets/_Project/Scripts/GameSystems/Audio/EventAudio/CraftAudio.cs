using BitCraft.UI.Randy;

namespace BitCraft.Audio
{
    public class CraftAudio
    {
        private CraftAudioMap map;

        public CraftAudio(CraftAudioMap map)
        {
            this.map = map;
            UIEvents.OnUIEvent += OnUIEvent;
        }

        private void OnUIEvent(UIEventType eventType)
        {
            switch (eventType)
            {
                case UIEventType.BlueprintPlacementAccept: 
                    Audio.PlayOneShot(map.PlaceBlueprintAccept);
                    break;

                case UIEventType.BlueprintPlacementReject:
                    Audio.PlayOneShot(map.PlaceBlueprintReject);
                    break;

                case UIEventType.CraftComplete:
                    Audio.PlayOneShot(map.CraftComplete);
                    break;

                case UIEventType.BuildComplete:
                    Audio.PlayOneShot(map.BuildComplete);
                    break;

                default:
                    break;
            }
        }
    }
}