using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class Weapon : StaticDataScriptableObject<WeaponDesc>
    {
        [StaticDataFilterable, Required]
        public Item item;

        [StaticDataFilterable]
        public int tier;

        [Required, StaticDataFilterable]
        public WeaponType type;

        [DisplayAsString, LabelText("Damage"), EnableGUI]
        [InlineButton("OpenEquipmentEntry", SdfIconType.BoxArrowUpRight, "Open Equipment")]
        public string DamageInfo =>
            "Set by the +WeaponPower stat on the Equipment. Open the Equipment entry with the button -->";

        public int minDamage;

        public int maxDamage;

        public float cooldown;

        public float staminaUseMultiplier;

        protected override bool ShowIdInInspector => false;
        public override string DisplayName => item != null ? item.DisplayName : "=== Null Item ===";

        protected override WeaponDesc ToSats()
        {
            return new WeaponDesc
            {
                ItemId = item.id,
                Tier = tier,
                WeaponType = type.id,
                MinDamage = minDamage,
                MaxDamage = maxDamage,
                Cooldown = cooldown,
                StaminaUseMultiplier = staminaUseMultiplier
            };
        }

        public override Action<List<WeaponDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportWeaponDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_weapon_desc";
        }

#if UNITY_EDITOR && ODIN_INSPECTOR
        private void OpenEquipmentEntry()
        {
            var equipment = StaticDataCache<Equipment>.Get().FirstOrDefault(e => e.item == item);
            if (equipment == null)
            {
                return;
            }
            StaticDataHelper.OpenInspectorWindowNearCursor(equipment);
        }
#endif

        public override object GetPrimaryKey(WeaponDesc sat)
        {
            return sat.ItemId;
        }

    }
}