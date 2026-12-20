using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class FoodDesc
    {
        public static IEnumerable<FoodDesc> Enumerator
        {
            get
            {
                return SpacetimeService.conn.Db.FoodDesc.Iter();
            }
        }

        public int PrimaryKey => ItemId;

        public static FoodDesc Get(int index)
        {
            return SpacetimeService.conn.Db.FoodDesc.ItemId.Find(index);
        }

        public static bool TryGet(int id, out FoodDesc food)
        {
            food = Get(id);

            return food != null;
        }

        /// <summary>
        /// A throwable food (e.g. Snowball) outputs the deed of an emote. "Eating" it is how the server takes the item,
        /// and that emote, sent with the clicked tile as its facing, is how other clients learn where it was thrown.
        /// The deed auto-collects, so the first throw also unlocks the emote.
        /// </summary>
        public bool TryGetThrowEmote(out EmoteDesc emote)
        {
            emote = null;
            if (OutputItemStacks == null)
            {
                return false;
            }

            foreach (var stack in OutputItemStacks)
            {
                if (stack.ItemType == ItemType.Item
                    && CollectibleDesc.TryGetCollectibleFromItemDeed(stack.ItemId, out var collectible)
                    && collectible.CollectibleType == CollectibleType.Emote
                    && EmoteDesc.TryGetFromCollectible(collectible.Id, out emote))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool TryGetThrowEmote(int itemId, out EmoteDesc emote)
        {
            emote = null;
            return TryGet(itemId, out var food) && food.TryGetThrowEmote(out emote);
        }

        public static bool IsThrowable(int itemId) => TryGetThrowEmote(itemId, out _);

        // Throw emote id -> throwable food item id. Built on first use, rebuilt after static data (re)loads.
        private static Dictionary<int, int> _throwableByEmote;

        /// <summary>Finds the throwable food whose throw is shown by <paramref name="emoteId"/>.</summary>
        public static bool TryGetThrowableForEmote(int emoteId, out FoodDesc food)
        {
            if (_throwableByEmote == null)
            {
                _throwableByEmote = new Dictionary<int, int>();
                foreach (var candidate in Enumerator)
                {
                    if (candidate.TryGetThrowEmote(out var emote))
                    {
                        _throwableByEmote.TryAdd(emote.Id, candidate.ItemId);
                    }
                }

                SubscriptionQueries.OnStaticDataLoaded -= ClearThrowableCache;
                SubscriptionQueries.OnStaticDataLoaded += ClearThrowableCache;
            }

            food = _throwableByEmote.TryGetValue(emoteId, out var itemId) ? Get(itemId) : null;
            return food != null;
        }

        private static void ClearThrowableCache() => _throwableByEmote = null;
    }
}