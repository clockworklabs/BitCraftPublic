using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace BitCraft.StaticData
{
    public class SkillAndExperienceFilter : StaticDataFilter<SkillAndExperience>
    {
        protected override string[] Hints => new[]
        {
            "Use 'xp>100' to find greater than 100 xp.",
            "Use 'xp>100 xp<1000' to find between 100 and 1000 xp.",
            "Use 'skill:hunt' to find Hunting",
            "Can combine like 'xp=100 skill:carp' to find 100xp carpentry",
            "Big example: 'xp>100 xp<2000 skill:hunt skill:carp' will find experiences between 100 and 2000 for either hunting or carpentry."
        };

        public override bool IsMatch(SkillAndExperience obj, string searchTerm)
        {
            var xpMatches = Regex.Matches(searchTerm, @"xp([<>]=?|=)([-+]?\d*\.?\d+)");
            var skillMatches = Regex.Matches(searchTerm, @"skill:\s*(\w+)");

            if (xpMatches.Count > 0)
            {
                var success = xpMatches.All(m => FloatFilter.EvaluateExpression(m.Value, obj.Experience) == true);
                if (!success)
                {
                    return false;
                }
            }

            if (skillMatches.Count > 0)
            {
                if (!obj.Valid)
                {
                    return false;
                }

                var success = skillMatches
                    .Any(m =>
                    {
                        var typeString = m.Groups[1].Value;
                        return obj.Skill.DisplayName.Contains(typeString, StringComparison.InvariantCultureIgnoreCase);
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