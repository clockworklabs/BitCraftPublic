using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using BitCraft.Internationalization;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class SkillDesc
    {
        public const int Any = 1;

        public static IEnumerable<SkillDesc> Enumerator => SpacetimeService.conn.Db.SkillDesc.Iter();

        private static ReadOnlyCollection<SkillDesc> _professionSkills;
        public static ReadOnlyCollection<SkillDesc> ProfessionSkills
        {
            get
            {
                if (_professionSkills is not { Count: > 0 })
                {
                    _professionSkills =
                        new ReadOnlyCollection<SkillDesc>(Enumerator.Where(a =>
                            a.SkillCategory == SkillCategory.Profession).ToList());
                }

                return _professionSkills;
            }
        }
        private static ReadOnlyCollection<int> _professionalSkillIds;
        public static ReadOnlyCollection<int> ProfessionalSkillIds
        {
            get
            {
                if (_professionalSkillIds is not { Count: > 0 })
                {
                    _professionalSkillIds = ProfessionSkills.OrderBy(a => a.Name).Select(s => s.Id).ToList().AsReadOnly();
                }

                return _professionalSkillIds;
            }
        }

        private static ReadOnlyCollection<SkillDesc> _nonProfessionSkills;
        public static ReadOnlyCollection<SkillDesc> NonProfessionSkills
        {
            get
            {
                if (_nonProfessionSkills is not { Count: > 0 })
                {
                    _nonProfessionSkills =
                        new ReadOnlyCollection<SkillDesc>(Enumerator.Where(a =>
                            a.SkillCategory == SkillCategory.Adventure).ToList());
                }

                return _nonProfessionSkills;
            }
        }
        private static ReadOnlyCollection<int> _nonProfessionalSkillIds;
        public static ReadOnlyCollection<int> NonProfessionalSkillIds
        {
            get
            {
                if (_nonProfessionalSkillIds is not { Count: > 0 })
                {
                    _nonProfessionalSkillIds = NonProfessionSkills.OrderBy(a => a.Name).Select(s => s.Id).ToList().AsReadOnly();
                }

                return _nonProfessionalSkillIds;
            }
        }

        private static ReadOnlyCollection<int> _allIds;
        public static ReadOnlyCollection<int> AllIds
        {
            get
            {
                if (_allIds is not { Count: > 0 })
                {
                    _allIds = Enumerator.Where(s => s.Id != Any).OrderBy(a => a.Name).Select(s => s.Id).ToList().AsReadOnly();
                }

                return _allIds;
            }
        }

        public string GetLevelTitle(int level)
        {
            return $"{{0}} {{1}}|~{Titles[Mathf.CeilToInt(level / 10f) - 1]}|~{Title}";
        }

        public static List<string> Titles = new List<string>
        {
            "Untrained",
            "Beginner",
            "Novice",
            "Apprentice",
            "Journeyman",
            "Adept",
            "Professional",
            "Expert",
            "Master",
            "Grandmaster",
            "Legendary"
        };

        public static SkillDesc Get(int id) => SpacetimeService.conn.Db.SkillDesc.Id.Find(id);
        public static bool TryGet(int id, out SkillDesc result)
        {
            result = Get(id);
            return result != null;
        }
        // Note: Only used in cheats and linking via chat. If this becomes part of a hot loop, we might want to index it on the server to get a matching index on client.
        public static SkillDesc GetByName(string name, Language language = null) => Enumerator.FirstOrDefault(x => string.Equals(I18N.Get(x.Name, language), name, StringComparison.OrdinalIgnoreCase));
        public static bool TryGetByName(string name, out SkillDesc result) => TryGetByName(name, null, out result);
        public static bool TryGetByName(string name, Language language, out SkillDesc result)
        {
            result = GetByName(name, language);
            return result != null;
        }

        public string ColorName => Name.ToLowerInvariant();
    }
}