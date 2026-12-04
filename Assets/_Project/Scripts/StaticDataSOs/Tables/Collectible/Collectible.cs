using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class Collectible : StaticDataScriptableObject<CollectibleDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string collectibleName;

        [TextArea]
        public string description;

        [StaticDataFilterable]
        public string tag;

        [StaticDataFilterable, Required]
        public Item deed;

        [StaticDataFilterable]
        public CollectibleType type;

        public CollectibleType invalidatesType;

        public bool autoCollect;

        [StaticDataFilterable]
        public Rarity rarity;

        [StaticDataFilterable]
        public bool startingLoadout;

        public bool locked;

        public int variant;

        public string variantMaterial;

        [ColorUsage(true, false)]
        public Color color;

        [ColorUsage(true, true)]
        public Color emission;

        public int maxEquipCount;

        public string modelAssetName;

        public string iconAssetName;

        public string displayString;

        [StaticDataFilterable]
        public List<SecondaryKnowledge> requiredKnowledgesToUse;

        [StaticDataFilterable]
        public List<SecondaryKnowledge> requiredKnowledgesToConvert;


        public override string DisplayName => collectibleName;

        protected override CollectibleDesc ToSats()
        {
            var r = emission.r.ToString(CultureInfo.InvariantCulture); // Ensures a '.' decimal point, and not a comma.
            var g = emission.g.ToString(CultureInfo.InvariantCulture);
            var b = emission.b.ToString(CultureInfo.InvariantCulture);
            var a = emission.a.ToString(CultureInfo.InvariantCulture);

            return new CollectibleDesc
            {
                Id = id,
                Name = collectibleName,
                Description = description ?? "",
                CollectibleType = type,
                InvalidatesType = invalidatesType,
                AutoCollect = autoCollect,
                CollectibleRarity = rarity,
                StartingLoadout = startingLoadout,
                Locked = locked,
                Variant = variant,
                Color = color != default ? "#" + ColorUtility.ToHtmlStringRGB(color) : "",
                Emission = emission != default ? $"Color({r},{g},{b},{a})" : "",
                MaxEquipCount = maxEquipCount,
                ModelAssetName = modelAssetName,
                VariantMaterial = variantMaterial,
                IconAssetName = iconAssetName,
                Tag = tag,
                DisplayString = displayString,
                ItemDeedId = deed.id,
                RequiredKnowledgesToUse = requiredKnowledgesToUse?.Select(x => x.id).ToList() ?? new List<int>(),
                RequiredKnowledgesToConvert = requiredKnowledgesToConvert?.Select(x => x.id).ToList() ?? new List<int>()

            };
        }

        public override Action<List<CollectibleDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportCollectibleDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_collectible_desc";
        }

        public override object GetPrimaryKey(CollectibleDesc sat)
        {
            return sat.Id;
        }

    }
}



