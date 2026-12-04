using BitCraft.Spacetime;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft.Audio
{
    public class ItemGainAudio
    {
        public delegate void ItemPickupAudioAttempt(ItemStack stack, AudioReference tagAudio, AudioReference rarityAudio);
        public static event ItemPickupAudioAttempt OnAttemptedToPlayEventForItem;

        private ItemGainMap map;
        private Dictionary<string, AudioReference> tagDictionary;
        private Dictionary<Rarity, AudioReference> rarityDictionary;
        private List<ItemStack> addedItems = new List<ItemStack>();
        
        private int _lastPlayedFrame;

        public ItemGainAudio(ItemGainMap map)
        {
            this.map = map;

            tagDictionary = map.TagEntries.ToDictionary(entry => entry.Tag, entry => entry.Audio);
            rarityDictionary = map.RarityEntries.ToDictionary(entry => entry.Rarity, entry => entry.Audio);

            SpacetimeService.conn.Db.InventoryState.OnUpdate +=  OnInventoryUpdate;
        }

        public void RebuildDictionaries()
        {
            tagDictionary = map.TagEntries.ToDictionary(entry => entry.Tag, entry => entry.Audio);
            rarityDictionary = map.RarityEntries.ToDictionary(entry => entry.Rarity, entry => entry.Audio);
        }

        private void OnInventoryUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            // Don't play more than 1 per frame
            if (_lastPlayedFrame == Time.frameCount)
                return;
            
            if (newValue.OwnerEntityId != Player.LocalEntityId)
                return;

            if (dbEvent == null)
                return;

            if (dbEvent.Event is SpacetimeDB.Event<Reducer>.Reducer reducer)
            {
                if (reducer.ReducerEvent.Reducer is Reducer.PocketSwapContents or Reducer.EquipmentRemove or Reducer.EquipmentAdd)
                {
                    return;
                }
            }

            InventoryState.Added(oldValue, newValue, ref addedItems);

            ItemStack rarestItem = null;
            for (int i = 0; i < addedItems.Count; i++)
            {
                // Cargo has the Item as null.
                if (addedItems[i].Item == null)
                    continue;

                if (rarestItem == null)
                    rarestItem = addedItems[i];

                if (addedItems[i].Item.Rarity > rarestItem.Item.Rarity)
                    rarestItem = addedItems[i];
            }

            if (rarestItem != null)
                PlayAudioForItem(rarestItem);
        }

        private void PlayAudioForItem(ItemStack stack)
        {
            var item = stack.Item;
            if (item == null)
                return; // TODO: Cargo appears to have Item as being null, but the itemid matches the id of cargo.

            var tagAudio = tagDictionary.GetValueOrDefault(item.Tag);
            var rarityAudio = rarityDictionary.GetValueOrDefault(item.Rarity);

            if (!tagAudio.IsNull)
                Audio.PlayOneShot(tagAudio);
            if(!rarityAudio.IsNull)
                Audio.PlayOneShot(rarityAudio);

            OnAttemptedToPlayEventForItem?.Invoke(stack, tagAudio, rarityAudio);
            _lastPlayedFrame = Time.frameCount;
        }
    }
}

