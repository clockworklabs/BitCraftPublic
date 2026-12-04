namespace BitCraft.Audio
{
    public class EquipActionAudio
    {
        private EquipActionAudioMap map;

        public EquipActionAudio(EquipActionAudioMap map)
        {
            this.map = map;
        }

        public void OnSendFromToolbelt()
        {
            Audio.PlayOneShot(map.RemoveFromToolbeltSound);
        }

        public void OnSendToToolbelt()
        {
            Audio.PlayOneShot(map.AddToToolbeltSound);
        }

        public void OnEquip()
        {
            Audio.PlayOneShot(map.EquipSound);
        }

        public void OnUnequip()
        {
            Audio.PlayOneShot(map.UnequipSound);
        }
    }
}