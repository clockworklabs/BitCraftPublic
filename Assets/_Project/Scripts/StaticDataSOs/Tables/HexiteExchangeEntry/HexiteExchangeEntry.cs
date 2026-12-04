using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class HexiteExchangeEntry : StaticDataScriptableObject<HexiteExchangeEntryDesc>
    {
        [Required]
        public string imageAddress;

        public uint shardAmount;

        public uint baseShardAmount;

        public string name;

        public float price;

        public string eventName;

        public override string DisplayName => $"{shardAmount} {name}";

        protected override HexiteExchangeEntryDesc ToSats()
        {
            return new HexiteExchangeEntryDesc
            {
                Id = id,
                ImageAddress = imageAddress,
                ShardAmount = shardAmount,
                BaseShardAmount = baseShardAmount,
                Name = name,
                Price = price,
                EventName = eventName,
            };
        }

        public override Action<List<HexiteExchangeEntryDesc>> GetUploadReducer() => SpacetimeService.conn.Reducers.ImportHexiteExchangeEntryDesc;

        public override string GetStageReducer() => "stage_hexite_exchange_entry_desc";

        public override object GetPrimaryKey(HexiteExchangeEntryDesc sat) => sat.Id;
    }
}