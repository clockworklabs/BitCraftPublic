using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class TeleportItem : StaticDataScriptableObject<TeleportItemDesc>
    {
        [StaticDataFilterable, Required]
        public Item item;

        [Required]
        public Buff buff;

        public override string DisplayName => item != null ? item.DisplayName : "=== Null Item ===";

        protected override TeleportItemDesc ToSats()
        {
            return new TeleportItemDesc
            {
                Id = item.id,
                Name = item.DisplayName,
                BuffId = buff.id
            };
        }

        public override Action<List<TeleportItemDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportTeleportItemDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_teleport_item_desc";
        }

        public override object GetPrimaryKey(TeleportItemDesc sat)
        {
            return sat.Id;
        }

    }
}



