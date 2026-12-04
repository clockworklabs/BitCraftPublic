using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class PremiumItem : StaticDataScriptableObject<PremiumItemDesc>
    {
        public string name;

        public string description;

        public string imageAddress;

        public List<Collectible> collectibles;

        public uint price;

        public uint basePrice;

        public bool isEnabled;

        [MinValue(1)]
        public uint quantity;

        public ushort sortingPriority;

        public override string DisplayName => !string.IsNullOrEmpty(name) ? name : "Empty";

        protected override PremiumItemDesc ToSats()
        {
            return new PremiumItemDesc
            {
                Id = id,
                Name = name,
                Description = description,
                ImageAddress = imageAddress,
                CollectibleIds = collectibles.Select(c => c.id).ToList(),
                Price = price,
                BasePrice = basePrice,
                IsEnabled = isEnabled,
                Quantity = quantity,
                SortingPriority = sortingPriority
            };
        }

        public override Action<List<PremiumItemDesc>> GetUploadReducer() => SpacetimeService.conn.Reducers.ImportPremiumItemDesc;

        public override string GetStageReducer() => "stage_premium_item_desc";

        public override object GetPrimaryKey(PremiumItemDesc sat) => sat.Id;
    }
}