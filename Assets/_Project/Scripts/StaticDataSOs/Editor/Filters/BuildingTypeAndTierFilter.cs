using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace BitCraft.StaticData
{
    public class BuildingTypeAndTierFilter : StaticDataFilter<BuildingTypeAndTier>
    {
        protected override string[] Hints => new[]
        {
            "Use 'tier:2' to find tier 2 buildings.", 
            "Use 'type:\"Claim Totem\"' to find Claim Totem, or 'type:Loom' for looms.",
            "Can combine like 'tier:2 type:\"Claim Totem\"' to find tier 2 claim totem.",
            "Or combine like 'tier:1 tier:2' to show both tier 1 and 2.",
            "Big example: 'tier:1 tier:3 type:tailor type:farm' will find tier 1 and 3 buildings of any type with either the word 'tailor' or 'farm' in it."
        };

        public override bool IsMatch(BuildingTypeAndTier obj, string searchTerm)
        {
            var tierMatches = Regex.Matches(searchTerm, @"tier:\s*(\d+)");
            var typeMatches = Regex.Matches(searchTerm, @"type:\s*((?:"".+"")|(?:\w+))");

            if (tierMatches.Count > 0)
            {
                var success = tierMatches.Any(m => int.Parse(m.Groups[1].Value) == obj.Tier);
                if (!success)
                {
                    return false;
                }
            }

            if (typeMatches.Count > 0)
            {
                if (!obj.Valid)
                {
                    return false;
                }
                
                var success = typeMatches
                    .Any(m =>
                    {
                        var typeString = m.Groups[1].Value;
                        if (typeString.StartsWith("\""))
                        {
                            typeString = typeString.Substring(1, typeString.Length - 2);
                        }
                        return obj.Building.DisplayName.Contains(typeString, StringComparison.InvariantCultureIgnoreCase);
                    });
                if (!success)
                {
                    return false;
                }
            }

            return true;
        }
    }
}