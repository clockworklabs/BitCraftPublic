using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace BitCraft.StaticData
{
    public class SkillAndLevelFilter : StaticDataFilter<SkillAndLevel>
    {
        protected override string[] Hints => new[]
        {
            "Use 'l>10' to find greater than 10 level.",
            "Use 'l>10 l<20' to find between 10 and 20.",
            "Use 'skill:hunt' to find Hunting",
            "Can combine like 'l=100 skill:carp' to find level 100 carpentry",
            "Big example: 'l>10 l<30 skill:hunt skill:carp' will find levels between 10 and 30 for either hunting or carpentry."
        };

        public override bool IsMatch(SkillAndLevel obj, string searchTerm)
        {
            var levelMatches = Regex.Matches(searchTerm, @"l([<>]=?|=)(\d+)");
            var skillMatches = Regex.Matches(searchTerm, @"skill:\s*(\w+)");

            if (levelMatches.Count > 0)
            {
                var success = levelMatches.All(m => IntFilter.Evaluate(m.Value, obj.Level) == true);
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