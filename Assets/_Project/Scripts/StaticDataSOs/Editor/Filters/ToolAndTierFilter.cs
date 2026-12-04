using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace BitCraft.StaticData
{
    public class ToolAndTierFilter : StaticDataFilter<ToolAndTier>
    {
        protected override string[] Hints => new[]
        {
            "Use 'tier:2' to find tier 2 tools.", 
            "Use 'type:axe' to find axe",
            "Can combine like 'tier:2 type:axe' to find tier 2 axe.",
            "Or combine like 'tier:1 tier:2' to show both tier 1 and 2.",
            "Big example: 'tier:1 tier:3 type:axe type:ham' will find tier 1 and 3 axes and hammers."
        };

        public override bool IsMatch(ToolAndTier obj, string searchTerm)
        {
            var tierMatches = Regex.Matches(searchTerm, @"tier:\s*(\d+)");
            var typeMatches = Regex.Matches(searchTerm, @"type:\s*(\w+)");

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
                        return obj.Tool.DisplayName.Contains(typeString, StringComparison.InvariantCultureIgnoreCase);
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