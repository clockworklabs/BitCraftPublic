using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using UnityEngine;

namespace BitCraft.Audio
{
    [Serializable]
    public class DragDropAudioMapEntry : MappingEntry
    {
        public string Tag => Key;

        public AudioReference DropAccepted;

        [HideInInspector]
        public List<string> ExampleItems;

        [PureLabel, PropertyOrder(-1)]
        private string ExamplesMessage { get { return $"Examples include {string.Join(", ", ExampleItems)}"; } set { } }

        public override bool IsMatch(string searchString)
        {
            bool tagMatch = Tag.Contains(searchString, StringComparison.InvariantCultureIgnoreCase);
            bool eventPathMatch = false;

#if UNITY_EDITOR
            eventPathMatch = !DropAccepted.Event.IsNull && DropAccepted.Event.Path.Contains(searchString, StringComparison.InvariantCultureIgnoreCase);
#endif
            return tagMatch || eventPathMatch;
        }

        public override bool HasNoValue()
        {
            return DropAccepted.IsNull;
        }

        public override bool HasCompleteValue()
        {
            return !DropAccepted.IsNull;
        }
    }

    [TypeInfoBox("Here you can set up audio for dragging and dropping items. Every entry in the list below refers to the tag of an item for audio, so for example all Grains will play the same audio. When dragging, a generic sound plays. When dropping, a generic sound plus a tag-specific sound from the list will play. When a drop is rejected, a generic sound plays. Hitting refresh will set any unassigned tag audio to match the Item Pickup audio for that tag.")]
    public class DragDropAudioMap : StaticDataAudioMap<DragDropAudioMapEntry, Item>
    {
        public AudioReference GenericDragSound;
        public AudioReference GenericDropAcceptedSound;
        public AudioReference GenericDropRejectedSound;

        protected override string GetKey(Item row)
        {
            return row.tag;
        }

#if UNITY_EDITOR
        protected override void Editor_OnBeforeRefresh()
        {
            base.Editor_OnBeforeRefresh();
            
            var itemPickupMap = AssetDatabaseExtensions.DeepFindAssetOfType<ItemGainMap>(Audio.AudioSOPath);

            foreach(var entry in entries)
            {
                entry.ExampleItems = new List<string>(5);

                if (entry.DropAccepted.IsNull)
                {
                    var pickupAudioEntry = itemPickupMap.TagEntries.FirstOrDefault((pickup) => pickup.Tag.Equals(entry.Tag, StringComparison.OrdinalIgnoreCase));
                    if(!pickupAudioEntry.Audio.IsNull)
                        entry.DropAccepted = pickupAudioEntry.Audio;
                }
            }
        }

        protected override void Editor_UpdateEntry(DragDropAudioMapEntry entry, Item data)
        {
            base.Editor_UpdateEntry(entry, data);

            entry.ExampleItems ??= new List<string>(5);

            if (entry.ExampleItems.Count < 5)
            {
                entry.ExampleItems.Add(data.DisplayName);
            }
        }
#endif
    }
}