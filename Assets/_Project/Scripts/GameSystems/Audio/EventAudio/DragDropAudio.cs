using BitCraft.Spacetime;
using System;
using BitCraft.UI.Randy;
using Pocket = BitCraft.UI.Randy.Pocket;

namespace BitCraft.Audio
{
    public class DragDropAudio
    {
        public static event Action<ItemDesc> OnDragAudio;
        public static event Action<ItemDesc, AudioReference> OnDropAcceptedAudio;

        private DragDropAudioMap map;

        public DragDropAudio(DragDropAudioMap map)
        {
            this.map = map;

            Pocket.OnItemDrag += OnItemDrag;
            Pocket.OnItemDropped += OnItemDrop;
        }

        public void RebuildDictionary()
        {
            map.RebuildDictionary();
        }

        private void OnItemDrag(UIPocketKey key)
        {
            var tag = GetTag(key, out var item);
            if (tag == null)
                return;

            Audio.PlayOneShot(map.GenericDragSound);

            OnDragAudio?.Invoke(item);
        }

        private void OnItemDrop(UIPocketKey sourcePocket, UIPocketKey destPocket)
        {
            var tag = GetTag(sourcePocket, out var item);
            if (tag == null)
                return;

            Audio.PlayOneShot(map.GenericDropAcceptedSound);
            if (map.GetEntry(tag, out var entry) && !entry.DropAccepted.IsNull)
                Audio.PlayOneShot(entry.DropAccepted);

            OnDropAcceptedAudio?.Invoke(item, entry.DropAccepted);
        }

        private string GetTag(UIPocketKey key, out ItemDesc item)
        {
            int id = key.GetContentsItemId();
            item = null;
            if (id < 0)
                return null;

            item = ItemDesc.Get(id);
            if (item == null)
                return null;

            return item.Tag;
        }
    }
}