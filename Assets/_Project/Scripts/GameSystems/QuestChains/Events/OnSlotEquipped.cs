using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnSlotEquipped : OnboardingEvent
    {
        [SerializeField]
        private EquipmentSlotType slot;

        [SerializeField]
        private int minTier;

        [SerializeField]
        private bool allowCosmetics;

        public override string Description => "Triggers when the player equips an item into a particular slot.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.EquipmentState.OnUpdate += OnEquipmentUpdate;
            SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate += EquipmentPresetState_OnUpdate;
            Check();
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.EquipmentState.OnUpdate -= OnEquipmentUpdate;
            SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate -= EquipmentPresetState_OnUpdate;
        }

        private void OnEquipmentUpdate(EventContext dbEvent, EquipmentState oldValue, EquipmentState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            Check();
        }

        private void EquipmentPresetState_OnUpdate(EventContext context, EquipmentPresetState oldRow, EquipmentPresetState newRow)
        {
            Check();
        }

        private void Check()
        {
            // Note: this will check on the currently active equipment prefab (+ heart)
            // Maybe check on equipment state + all presets?
            var slots = EquipmentState.ActiveEquipmentSlots(Player.LocalEntityId, true);
            var item = slots.FirstOrDefault(s => s.Primary == slot)?.Item?.Item;
            if (item == null)
            {
                return;
            }

            if (!allowCosmetics && item.Tag.Contains("cosmetic", StringComparison.InvariantCultureIgnoreCase))
            {
                return;
            }

            if (item.Tier >= minTier)
            {
                TriggerEvent();
            }
        }
    }
}