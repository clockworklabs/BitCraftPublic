using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace BitCraft.StaticData
{
    public class SkillAndExperienceGroupFilter : StaticDataFilter<SkillAndExperienceGroup>
    {
        protected override string[] Hints => new[]
        {
            "Use 'xp>1.2' to find greater than 1.2 xp.",
            "Use 'xp>2 xp<3' to find between 2 and 3 xp.",
            "Use 'skill:hunt' to find Hunting",
            "Use 'name:t1_exp_gath' to find anything using the 'T1_Exp_Gathering' experience group.",
            "Use 'null' to find any null references. Anything else in this filter will be ignored.",
            "Can combine like 'xp=100 skill:carp' to find 100xp carpentry",
            "Big example: 'xp>=1 xp<=3 skill:hunt skill:carp' will find experiences between 1 and 3 for either hunting or carpentry."
        };

        public override bool IsMatch(SkillAndExperienceGroup obj, string searchTerm)
        {
            if (searchTerm.Contains("null", StringComparison.InvariantCultureIgnoreCase))
            {
                return !obj.Valid;
            }

            var xpMatches = Regex.Matches(searchTerm, @"xp([<>]=?|=)([-+]?\d*\.?\d+)");
            var skillMatches = Regex.Matches(searchTerm, @"skill:\s*(\w+)");
            var nameMatches = Regex.Matches(searchTerm, @"name:\s*(\w+)");

            if (xpMatches.Count > 0)
            {
                if (obj.PointGroup == null)
                {
                    return false;
                }

                var success = xpMatches.All(m => FloatFilter.EvaluateExpression(m.Value, obj.Experience) == true);
                if (!success)
                {
                    return false;
                }
            }

            if (skillMatches.Count > 0)
            {
                if (obj.Skill == null)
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

            if (nameMatches.Count > 0)
            {
                if (obj.PointGroup == null)
                {
                    return false;
                }

                var success = nameMatches
                    .Any(m =>
                    {
                        var nameString = m.Groups[1].Value;
                        return obj.PointGroup.name.Contains(nameString, StringComparison.InvariantCultureIgnoreCase);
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