using BitCraft.UI.Randy;

namespace BitCraft.Audio
{
    public class MapAudio
    {
        private MapAudioMap map;

        public MapAudio(MapAudioMap map)
        {
            this.map = map;
            UIEvents.OnUIEvent += OnMapEvent;
        }

        private void OnMapEvent(UIEventType eventType)
        {
            switch (eventType)
            {
                case UIEventType.MapOpen: 
                    Audio.PlayOneShot(map.MapOpen);
                    break;

                case UIEventType.MapClose:
                    Audio.PlayOneShot(map.MapClose);
                    break;

                case UIEventType.SetWaypoint:
                    Audio.PlayOneShot(map.SetWaypoint);
                    break;

                case UIEventType.RemoveWaypoint:
                    Audio.PlayOneShot(map.RemoveWaypoint);
                    break;

                case UIEventType.PlayerMoveOnMap:
                    Audio.PlayOneShot(map.PlayerMove);
                    break;

                case UIEventType.TeleportRequest:
                    Audio.PlayOneShot(map.TeleportRequest);
                    break;

                case UIEventType.TeleportAccept:
                    Audio.PlayOneShot(map.TeleportConfirm);
                    break;

                default:
                    break;
            }
        }
    }
}