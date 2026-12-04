using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnItemEquipped : OnboardingEvent
    {
        public enum Mode
        {
            SingleItem,
            AnyOneItem,
            AllItems
        }

        [SerializeField, Required]
        private Mode mode;

        [SerializeField, ShowIf(nameof(mode), Mode.SingleItem)]
        private Equipment equipment;

        [SerializeField, LabelText("Equipment"), HideIf(nameof(mode), Mode.SingleItem)]
        private List<Equipment> equipmentList;

        public override string Description => "Triggers when the player equips a particular item.";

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

            switch (mode)
            {
                case Mode.SingleItem:
                    if (equipment == null)
                    {
                        return;
                    }
                    if (slots.Any(slot => slot.ItemId == equipment.item.id))
                    {
                        TriggerEvent();
                    }
                    break;

                case Mode.AnyOneItem:
                    if (equipmentList == null)
                    {
                        return;
                    }
                    if (equipmentList.Any(eq => slots.Any(slot => slot.ItemId == eq.item.id)))
                    {
                        TriggerEvent();
                    }
                    break;

                case Mode.AllItems:
                    if (equipmentList == null)
                    {
                        return;
                    }
                    if (equipmentList.All(eq => slots.Any(slot => slot.ItemId == eq.item.id)))
                    {
                        TriggerEvent();
                    }
                    break;

                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
}