using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    [InfoBox("Furniture-specific emote behavior is configured in the FurnitureEmote table.")]
    public class Emote : StaticDataScriptableObject<EmoteDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string emoteName;

        public string animation;

        [HorizontalGroup, SerializeField, LabelWidth(50)]
        public ToolType tool;

        public int toolMeshIndex;

        [HorizontalGroup("Duration")]
        public bool isLooping;

        [Unit(Units.Second), HorizontalGroup("Duration"), HideIf(nameof(isLooping))]
        public float duration;

        public string keyCode;

        public string commandLine;

        public bool allowWhileMounted;

        public bool allowWhileMoving;

        public Collectible enabledByCollectible;

        public override string DisplayName => emoteName;

        protected override EmoteDesc ToSats()
        {
            return new EmoteDesc
            {
                Id = id,
                Name = emoteName,
                Animation = animation,
                Duration = isLooping ? -1 : duration,
                KeyCode = keyCode,
                CommandLine = commandLine,
                AllowWhileMounted = allowWhileMounted,
                AllowWhileMoving = allowWhileMoving,
                EnabledByCollectibleId = enabledByCollectible?.id ?? 0,
                ToolType = tool?.id ?? 0,
                ToolMeshIndex = toolMeshIndex,
            };
        }

        public override Action<List<EmoteDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportEmoteDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_emote_desc";
        }

        public override object GetPrimaryKey(EmoteDesc sat)
        {
            return sat.Id;
        }

    }
}