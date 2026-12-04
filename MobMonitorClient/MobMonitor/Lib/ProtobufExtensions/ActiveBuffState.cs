using System;

namespace BitCraft.Spacetime
{
    public partial class ActiveBuffState
    {
        public static ActiveBuffState Get(ulong EntityId)
        {
            return SpacetimeRegionService.Conn.Db.ActiveBuffState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out ActiveBuffState result)
        {
            result = Get(EntityId);
            return result != null;
        }

        public static ActiveBuffState TryGet(ulong EntityId)
        {
            TryGet(EntityId, out ActiveBuffState result);
            return result;
        }

        public int BuffRemainingTime(int buffId)
        {
            foreach (var bs in ActiveBuffs)
            {
                if (bs.BuffId == buffId)
                {
                    return BuffRemainingTime(bs);
                }
            }
            return 0;
        }

        public static int BuffRemainingTime(ActiveBuff activeBuff)
        {
            if (activeBuff.BuffDuration < 0)
            {
                return -1; // -1 is active with no expiry time
            }

            var time = ServerTime.CurrentTime;
            var debuffEndTime = ((long)activeBuff.BuffStartTimestamp.Value + activeBuff.BuffDuration) * 1000;
            return Math.Max(0, (int)((debuffEndTime - time) / 1000));
        }
        /*
        public int BuffRemainingTime(BuffCategory type)
        {
            if (!type.HasOnlyOneBuff())
            {
                throw new Exception("Category has more than one buff - use BuffRemainingTimeByType instead");
            }
            // Will return time left for the first *active* buff of the provided type.
            foreach (var bs in ActiveBuffs)
            {
                var buff = BuffDesc.Id.Find(bs.BuffId);
                if (buff?.BuffTypeId == (int)type)
                {
                    var remainingTime = BuffRemainingTime(buff.Id);
                    if (remainingTime != 0)
                    {
                        return remainingTime;
                    }
                }
            }
            return 0;
        }
        */

        public int BuffRemainingTimeByType(int buffTypeId)
        {
            // Will return time left for the first *active* buff of the provided type.
            foreach (var bs in ActiveBuffs)
            {
                var buff = SpacetimeRegionService.Conn.Db.BuffDesc.Id.Find(bs.BuffId);
                if (buff?.BuffTypeId == buffTypeId)
                {
                    var remainingTime = BuffRemainingTime(buff.Id);
                    if (remainingTime != 0)
                    {
                        return remainingTime;
                    }
                }
            }
            return 0;
        }
    }
}

