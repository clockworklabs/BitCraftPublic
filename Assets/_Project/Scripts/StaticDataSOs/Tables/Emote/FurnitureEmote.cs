using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class FurnitureEmote : StaticDataScriptableObject<FurnitureEmoteDesc>
    {
        [Required, StaticDataFilterable]
        public Emote emote;

        [StaticDataFilterable]
        public string emoteLocationObjectName = "EmoteLocation";

        [StaticDataFilterable]
        public string actionName;

        [StaticDataFilterable]
        public string furnitureType;

        public override string DisplayName => emote == null ? "MissingEmote" : emote.DisplayName;
        protected override bool ShowIdInInspector => false;

        protected override FurnitureEmoteDesc ToSats()
        {
            return new FurnitureEmoteDesc
            {
                EmoteId = emote?.id ?? 0,
                EmoteLocationObjectName = emoteLocationObjectName ?? string.Empty,
                ActionName = actionName ?? string.Empty,
                FurnitureType = furnitureType ?? string.Empty,
            };
        }

        public override Action<List<FurnitureEmoteDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportFurnitureEmoteDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_furniture_emote_desc";
        }

        public override object GetPrimaryKey(FurnitureEmoteDesc sat)
        {
            return sat.EmoteId;
        }
    }
}
