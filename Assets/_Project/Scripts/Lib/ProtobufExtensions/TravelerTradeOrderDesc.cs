

namespace BitCraft.Spacetime
{
    public partial class TravelerTradeOrderDesc
    {
        public static bool TryGet(int? value, out TravelerTradeOrderDesc desc)
        {
            desc = SpacetimeService.conn.Db.TravelerTradeOrderDesc.Id.Find(value.GetValueOrDefault());
            return desc != null;
        }
    }
}