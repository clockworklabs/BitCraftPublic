using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class EquipmentState
    {
        private static readonly EquipmentSlotType[] EquipmentPresetSlots =
        {
            EquipmentSlotType.MainHand,
            EquipmentSlotType.OffHand,
            EquipmentSlotType.TorsoArtifact,
            EquipmentSlotType.HandArtifact,
            EquipmentSlotType.FeetArtifact,
            EquipmentSlotType.HeadClothing,
            EquipmentSlotType.TorsoClothing,
            EquipmentSlotType.HandClothing,
            EquipmentSlotType.BeltClothing,
            EquipmentSlotType.LegClothing,
            EquipmentSlotType.FeetClothing
        };

        // Get should never be used; use ActiveEquipmentSlots() or GetEquipmentSlots() instead
        // If you REALLY need the EntityState for some reason, use the full SpacetimeService call.
        private static EquipmentState Get(ulong entityId)
        {
            return SpacetimeService.conn.Db.EquipmentState.EntityId.Find(entityId);
        }

        public static List<EquipmentSlot> GetEquipmentSlots(ulong entityId, int presetIndex, bool includeHeart = false)
        {
            var preset = EquipmentPresetState.Get(entityId, presetIndex);
            var baseSlots = Get(entityId)?.EquipmentSlots ?? new List<EquipmentSlot>();

            if (preset == null)
            {
                // Main Equipment
                return baseSlots;
            }

            var presetSlots = preset.EquipmentSlots;
            if (!includeHeart)
            {
                // Preset
                return presetSlots;
            }

            // Preset values, but adding the base-only equipment slots.
            var slots = new List<EquipmentSlot>(presetSlots);
            for (int i = 0; i < slots.Count; i++)
            {
                if (!EquipmentPresetSlots.Contains((EquipmentSlotType)i))
                {
                    slots[i] = baseSlots[i];
                }
            }

            return slots;
        }


        public static List<EquipmentSlot> ActiveEquipmentSlots(ulong entityId, bool includeHeart = false) => GetEquipmentSlots(entityId, EquipmentPresetState.GetActiveIndex(entityId), includeHeart);

        public static bool IsItemEquippedAnywhere(ulong entityId, int itemId)
        {
            if ((Get(entityId)?.EquipmentSlots ?? new List<EquipmentSlot>()).Any(s => s.ItemId == itemId))
            {
                return true;
            }

            foreach (var preset in EquipmentPresetState.Get(entityId))
            {
                var slots = GetEquipmentSlots(entityId, preset.Index, true);
                var item = slots.FirstOrDefault(s => s.ItemId == itemId)?.Item?.Item;
                if (item != null)
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsSlotEquippedAnywhere(ulong entityId, EquipmentSlotType slot)
        {
            if (!EquipmentPresetSlots.Contains(slot))
            {
                return (Get(entityId)?.EquipmentSlots ?? new List<EquipmentSlot>()).FirstOrDefault(s => s.Primary == slot)?.Item?.Item != null;
            }

            foreach (var preset in EquipmentPresetState.Get(entityId))
            {
                var slots = GetEquipmentSlots(entityId, preset.Index);
                var item = slots.FirstOrDefault(s => s.Primary == slot)?.Item?.Item;
                if (item != null)
                {
                    return true;
                }
            }

            return false;
        }
    }
}