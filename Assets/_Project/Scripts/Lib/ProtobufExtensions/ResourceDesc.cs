using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Internationalization;

namespace BitCraft.Spacetime
{
    public partial class ResourceDesc
    {
        public static IEnumerable<ResourceDesc> Enumerator => SpacetimeService.conn.Db.ResourceDesc.Iter();

        public int PrimaryKey => Id;

        // Chached Ids for specific resources
        public static int flintBoulderId;
        public static int bushId;

        public static void Init()
        {
            flintBoulderId = GetByName("Flint Pile").Id;
            bushId = GetByName("Bush").Id;
        }

        public static ResourceDesc Get(int id) => SpacetimeService.conn.Db.ResourceDesc.Id.Find(id);
        public static bool TryGet(int id, out ResourceDesc result)
        {
            result = Get(id);
            return result != null;
        }
        // Note: Only used in cheats and linking via chat. If this becomes part of a hot loop, we might want to index it on the server to get a matching index on client.
        public static ResourceDesc GetByName(string name, Language language = null) => Enumerator.FirstOrDefault(x => string.Equals(I18N.Get(x.Name, language), name, StringComparison.OrdinalIgnoreCase));
        public static bool TryGetByName(string name, out ResourceDesc result) => TryGetByName(name, null, out result);
        public static bool TryGetByName(string name, Language language, out ResourceDesc result)
        {
            result = GetByName(name, language);
            return result != null;
        }

        public static string GetDetails(int id, int count = 0) => GetDetails(Get(id), count);
        public static string GetDetails(ResourceDesc resource, int count = 0)
        {
            if (resource == null)
            {
                return null;
            }

            bool acquired = Discovery.AcquiredResource(resource.Id);
            bool discovered = Discovery.DiscoveredResource(resource.Id);

            string str = $"<b>{{0}}</b>\n|~{resource.Name}";
            //Discovery State
            if (acquired)
            {
                str = $"{{0}}[ACQUIRED]\n|~{str}";
            }
            else if (discovered)
            {
                str = $"{{0}}[DISCOVERED]\n|~{str}";
            }
            else
            {
                str = $"{{0}}[UNKNOWN]\n|~{str}";
            }
            str = $"{{0}}Max Health: {{1}}\n|~{str}|~{resource.MaxHealth}";
            //builder.AppendLine($"Walkable: {(FootprintDeltaType)resource.Footprint[0].FootprintType != FootprintDeltaType.Hitbox}"); // assuming footprint[0] is at x:0,z:0
            return str;
        }

    }
}