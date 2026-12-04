using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class BuildingMapIcon : StaticDataScriptableObject<BuildingMapIconDesc>
    {
        [StaticDataFilterable, Required]
        public Building building;

        [IconDropdown]
        public char icon;

        public string title;

        [TextArea]
        public string text;

        public override string DisplayName => building != null ? building.DisplayName : "=== Null Building ===";
        protected override bool ShowIdInInspector => false;

        protected override BuildingMapIconDesc ToSats()
        {
            return new BuildingMapIconDesc
            {
                BuildingId = building.id,
                IconAddress = icon != default ? StaticDataHelper.CharToUnicode(icon) : "",
                Title = title,
                Text = text
            };
        }

        public override Action<List<BuildingMapIconDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportBuildingMapIconDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_building_map_icon_desc";
        }

        public override object GetPrimaryKey(BuildingMapIconDesc sat)
        {
            return sat.BuildingId;
        }
    }
}