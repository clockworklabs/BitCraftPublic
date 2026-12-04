using BitCraft.UI.Randy;

namespace BitCraft.Audio
{
    public class PlayerActionsAudio
    {
        private PlayerActionsAudioMap map;

        public PlayerActionsAudio(PlayerActionsAudioMap map)
        {
            this.map = map;
            UIEvents.OnUIEvent += OnUIEvent;
        }

        private void OnUIEvent(UIEventType eventType)
        {
            switch (eventType)
            {
                case UIEventType.DefaultContextAction:
                    Audio.PlayOneShot(map.DefaultAction);
                    break;

                default:
                    break;
            }
        }
    }
}