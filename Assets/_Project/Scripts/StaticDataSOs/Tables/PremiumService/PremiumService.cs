using System;
using System.Collections.Generic;
using BitCraft.Spacetime;

namespace BitCraft.StaticData
{
    public class PremiumService : StaticDataScriptableObject<PremiumServiceDesc>
    {
        public string name;

        public string description;

        public string imageAddress;

        public PremiumServiceType type;

        public uint price;

        public uint basePrice;

        public bool isEnabled;

        public override string DisplayName => type.ToString();

        protected override PremiumServiceDesc ToSats()
        {
            return new PremiumServiceDesc
            {
                Id = id,
                Name = name,
                Description = description,
                ImageAddress = imageAddress,
                ServiceType = type,
                Price = price,
                BasePrice = basePrice,
                IsEnabled = isEnabled
            };
        }
        public override Action<List<PremiumServiceDesc>> GetUploadReducer() => SpacetimeService.conn.Reducers.ImportPremiumServiceDesc;

        public override string GetStageReducer() => "stage_premium_service_desc";

        public override object GetPrimaryKey(PremiumServiceDesc sat) => sat.Id;
    }
}