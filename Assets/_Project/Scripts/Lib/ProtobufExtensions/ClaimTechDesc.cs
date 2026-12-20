using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class ClaimTechDesc
    {
        public static IEnumerable<ClaimTechDesc> Enumerator => SpacetimeService.conn.Db.ClaimTechDesc.Iter();

        private static bool Initialized { get; set; }
        private static readonly HashSet<int> TiersSet = new();
        private static ReadOnlyCollection<int> _tiersReadOnly;
        private static ReadOnlyCollection<int> TiersReadOnly
        {
            get
            {
                if (_tiersReadOnly == null)
                {
                    var list = TiersSet.ToList();
                    list.Sort();
                    _tiersReadOnly = list.AsReadOnly();
                }
                return _tiersReadOnly;
            }
        }
        private static Vector2Int MembersRange { get; set; }
        private static readonly HashSet<int> MembersUpgradesSet = new();
        private static readonly Dictionary<int, int> MembersUpgradesByTier = new();
        private static Vector2Int AreaRange { get; set; }
        private static readonly HashSet<int> AreaUpgradesSet = new();
        private static readonly Dictionary<int, int> AreaUpgradesByTier = new();
        private static Vector2Int SuppliesRange { get; set; }
        private static readonly HashSet<int> SuppliesUpgradesSet = new();
        private static readonly Dictionary<int, int> SuppliesUpgradesByTier = new();
        private static readonly HashSet<int> TierUpgradesSet = new();
        private static readonly Dictionary<int, int> TierUpgradesByTier = new();
        private static int EmpireUpgrade { get; set; }
        private static readonly HashSet<int> TownshipUpgradesSet = new();
        private static readonly Dictionary<int, int> TownshipUpgradesByTier = new();
        private static readonly HashSet<int> HomesteadUpgradesSet = new();
        private static readonly Dictionary<int, int> HomesteadUpgradesByTier = new();
        private static readonly Dictionary<int, int> StarterTechsByTier = new();
        private static readonly HashSet<int> GeneralUpgradesSet = new();
        private static readonly Dictionary<int, List<int>> GeneralUpgradesByTier = new();
        private static Dictionary<int, ReadOnlyCollection<int>> _generalUpgradesByTierReadOnly;
        private static Dictionary<int, ReadOnlyCollection<int>> GeneralUpgradesByTierReadOnly
        {
            get
            {
                if (_generalUpgradesByTierReadOnly == null)
                {
                    _generalUpgradesByTierReadOnly = new Dictionary<int, ReadOnlyCollection<int>>();
                    foreach (var tier in TiersReadOnly)
                    {
                        if (GeneralUpgradesByTier.TryGetValue(tier, out var list))
                        {
                            _generalUpgradesByTierReadOnly.Add(tier, list.AsReadOnly());
                        }
                    }
                }
                return _generalUpgradesByTierReadOnly;
            }
        }
        private static readonly HashSet<int> OneOffUpgradesSet = new();
        private static readonly Dictionary<int, List<int>> OneOffUpgradesByTier = new();
        private static Dictionary<int, ReadOnlyCollection<int>> _oneOffUpgradesByTierReadOnly;
        private static Dictionary<int, ReadOnlyCollection<int>> OneOffUpgradesByTierReadOnly
        {
            get
            {
                if (_oneOffUpgradesByTierReadOnly == null)
                {
                    _oneOffUpgradesByTierReadOnly = new Dictionary<int, ReadOnlyCollection<int>>();
                    foreach (var tier in TiersReadOnly)
                    {
                        if (OneOffUpgradesByTier.TryGetValue(tier, out var list))
                        {
                            _oneOffUpgradesByTierReadOnly.Add(tier, list.AsReadOnly());
                        }
                    }
                }
                return _oneOffUpgradesByTierReadOnly;
            }
        }
        private static readonly Dictionary<int, int> ProfessionIds = new();
        private static readonly Dictionary<int, Dictionary<int, int>> ProfessionUpgradesByTierAndProfession = new();

        private HashSet<int> _requirementsSet;
        private HashSet<int> RequirementsSet
        {
            get
            {
                if (_requirementsSet == null)
                {
                    _requirementsSet = new HashSet<int>(Requirements);
                    foreach (var requirementId in Requirements)
                    {
                        if (TryGet(requirementId, out var requirement))
                        {
                            foreach (var id in requirement.RequirementsSet)
                            {
                                _requirementsSet.Add(id);
                            }
                        }
                    }
                }

                return _requirementsSet;
            }
        }

        public static ClaimTechDesc Get(int id) => SpacetimeService.conn.Db.ClaimTechDesc.Id.Find(id);
        public static bool TryGet(int id, out ClaimTechDesc value)
        {
            value = Get(id);
            return value != null;
        }

        public static bool IsShownInUi(int id) => TryGet(id, out var value) && !value.NotShownInUi;

        public bool Requires(int otherNodeId) => otherNodeId > 0 && RequirementsSet.Contains(otherNodeId);

        private static void StaticInit()
        {
            if (Initialized) return;

            var (minMembers, minArea, minSupplies) = (0, 0, 0);
            var (maxMembers, maxArea, maxSupplies) = (int.MinValue, int.MinValue, int.MinValue);
            foreach (var desc in Enumerator)
            {
                var tier = desc.Tier;
                if (tier <= 0 || desc.TechType == ClaimTechType.Undefined)
                {
                    if (IsInitialValues(desc))
                    {
                        minMembers = desc.Members;
                        minArea = desc.Area;
                        minSupplies = desc.Supplies;
                    }
                    continue;
                }
                var id = desc.Id;
                TiersSet.Add(tier);
                if (EmpireUpgrade <= 0 && IsEmpireUpgrade(desc))
                {
                    EmpireUpgrade = id;
                }
                if (IsMembersUpgrade(desc))
                {
                    maxMembers = Mathf.Max(desc.Members, maxMembers);
                    MembersUpgradesSet.Add(id);
                    MembersUpgradesByTier.Add(tier, id);
                }
                else if (IsAreaUpgrade(desc))
                {
                    maxArea = Mathf.Max(desc.Area, maxArea);
                    AreaUpgradesSet.Add(id);
                    AreaUpgradesByTier.Add(tier, id);
                }
                else if (IsSuppliesUpgrade(desc))
                {
                    maxSupplies = Mathf.Max(desc.Supplies, maxSupplies);
                    SuppliesUpgradesSet.Add(id);
                    SuppliesUpgradesByTier.Add(tier, id);
                }
                else if (IsTierUpgrade(desc))
                {
                    TierUpgradesSet.Add(id);
                    TierUpgradesByTier.Add(tier, id);
                }
                else if (IsTownshipUpgrade(desc))
                {
                    TownshipUpgradesSet.Add(id);
                    TownshipUpgradesByTier.Add(tier, id);
                }
                else if (IsHomesteadUpgrade(desc))
                {
                    HomesteadUpgradesSet.Add(id);
                    HomesteadUpgradesByTier.Add(tier, id);
                }
                else if (desc.TechType == ClaimTechType.StarterTech)
                {
                    StarterTechsByTier.Add(tier, id);
                }
                else if (IsGeneralUpgrade(desc))
                {
                    GeneralUpgradesSet.Add(id);
                    if (!GeneralUpgradesByTier.TryGetValue(tier, out var list))
                    {
                        list = new List<int>();
                        GeneralUpgradesByTier.Add(tier, list);
                    }
                    list.Add(id);
                }
                else if (IsOneOffUpgrade(desc))
                {
                    OneOffUpgradesSet.Add(id);
                    if (!OneOffUpgradesByTier.TryGetValue(tier, out var list))
                    {
                        list = new List<int>();
                        OneOffUpgradesByTier.Add(tier, list);
                    }
                    list.Add(id);
                }
                else if (IsProfessionUpgrade(desc, out var professionId))
                {
                    ProfessionIds.Add(id, professionId);
                    if (!ProfessionUpgradesByTierAndProfession.TryGetValue(tier, out var dictionary))
                    {
                        dictionary = new Dictionary<int, int>();
                        ProfessionUpgradesByTierAndProfession.Add(tier, dictionary);
                    }
                    dictionary.Add(professionId, id);
                }
            }
            MembersRange = new Vector2Int(minMembers, maxMembers);
            AreaRange = new Vector2Int(minArea, maxArea);
            SuppliesRange = new Vector2Int(minSupplies, maxSupplies);

            Initialized = true;
        }

        public bool IsMembersUpgrade()
        {
            StaticInit();
            return MembersUpgradesSet.Contains(Id);
        }
        public bool IsAreaUpgrade()
        {
            StaticInit();
            return AreaUpgradesSet.Contains(Id);
        }
        public bool IsSuppliesUpgrade()
        {
            StaticInit();
            return SuppliesUpgradesSet.Contains(Id);
        }
        public bool IsTierUpgrade()
        {
            StaticInit();
            return TierUpgradesSet.Contains(Id);
        }
        public bool IsEmpireUpgrade()
        {
            StaticInit();
            return EmpireUpgrade == Id;
        }
        public bool IsTownshipUpgrade()
        {
            StaticInit();
            return TownshipUpgradesSet.Contains(Id);
        }
        public bool IsHomesteadUpgrade()
        {
            StaticInit();
            return HomesteadUpgradesSet.Contains(Id);
        }
        public bool IsGeneralUpgrade()
        {
            StaticInit();
            return GeneralUpgradesSet.Contains(Id);
        }
        public bool IsOneOffUpgrade()
        {
            StaticInit();
            return OneOffUpgradesSet.Contains(Id);
        }
        public bool IsProfessionUpgrade()
        {
            StaticInit();
            return ProfessionIds.ContainsKey(Id);
        }
        public bool IsProfessionUpgrade(out int professionId)
        {
            StaticInit();
            return ProfessionIds.TryGetValue(Id, out professionId);
        }

        public int ProfessionId
        {
            get
            {
                StaticInit();
                return ProfessionIds.GetValueOrDefault(Id, 0);
            }
        }

        public static int GetMinMembers()
        {
            StaticInit();
            return MembersRange.x;
        }
        public static int GetMaxMembers()
        {
            StaticInit();
            return MembersRange.y;
        }
        public static int GetMinArea()
        {
            StaticInit();
            return AreaRange.x;
        }
        public static int GetMaxArea()
        {
            StaticInit();
            return AreaRange.y;
        }
        public static int GetMinSupplies()
        {
            StaticInit();
            return SuppliesRange.x;
        }
        public static int GetMaxSupplies()
        {
            StaticInit();
            return SuppliesRange.y;
        }
        public static int GetMinTier()
        {
            StaticInit();
            return TiersReadOnly[0];
        }
        public static int GetMaxTier()
        {
            StaticInit();
            return TiersReadOnly[^1];
        }
        public static ReadOnlyCollection<int> GetTiers()
        {
            StaticInit();
            return TiersReadOnly;
        }
        public static int GetMembersUpgrade(int tier)
        {
            StaticInit();
            return MembersUpgradesByTier.GetValueOrDefault(tier, 0);
        }
        public static int GetAreaUpgrade(int tier)
        {
            StaticInit();
            return AreaUpgradesByTier.GetValueOrDefault(tier, 0);
        }
        public static int GetSuppliesUpgrade(int tier)
        {
            StaticInit();
            return SuppliesUpgradesByTier.GetValueOrDefault(tier, 0);
        }
        public static int GetTierUpgrade(int tier)
        {
            StaticInit();
            return TierUpgradesByTier.GetValueOrDefault(tier, 0);
        }
        public static int GetEmpireUpgrade()
        {
            StaticInit();
            return EmpireUpgrade;
        }
        public static int GetTownshipUpgrade(int tier)
        {
            StaticInit();
            return TownshipUpgradesByTier.GetValueOrDefault(tier, 0);
        }
        public static int GetHomesteadUpgrade(int tier)
        {
            StaticInit();
            return HomesteadUpgradesByTier.GetValueOrDefault(tier, 0);
        }
        public static int GetStarterTech(int tier)
        {
            StaticInit();
            return StarterTechsByTier.GetValueOrDefault(tier, 0);
        }
        public static ReadOnlyCollection<int> GetGeneralUpgrades(int tier)
        {
            StaticInit();
            return GeneralUpgradesByTierReadOnly.GetValueOrDefault(tier, null);
        }
        public static ReadOnlyCollection<int> GetOneOffUpgrades(int tier)
        {
            StaticInit();
            return OneOffUpgradesByTierReadOnly.GetValueOrDefault(tier, null);
        }
        public static int GetProfessionUpgrade(int professionId, int tier)
        {
            StaticInit();
            return ProfessionUpgradesByTierAndProfession.GetValueOrDefault(tier, null)?.GetValueOrDefault(professionId, 0) ?? 0;
        }

        private static bool IsInitialValues(ClaimTechDesc desc) => desc.TechType == ClaimTechType.Undefined && desc.Members > 0 && desc.Area > 0 && desc.Supplies > 0;
        private static bool IsMembersUpgrade(ClaimTechDesc desc) => desc.TechType == ClaimTechType.MemberCount && desc.Members > 0;
        private static bool IsAreaUpgrade(ClaimTechDesc desc) => desc.TechType == ClaimTechType.ClaimArea && desc.Area > 0;
        private static bool IsSuppliesUpgrade(ClaimTechDesc desc) => desc.TechType == ClaimTechType.MaxSupplies && desc.Supplies > 0;

        private static bool IsTierUpgrade(ClaimTechDesc desc)
        {
            if (desc.Tier < 2 || desc.TechType != ClaimTechType.TierUpgrade) return false;
            if (desc.Tier == 2 && desc.Requirements.Count != 0) return false;
            if (desc.Tier > 2 && desc.Requirements.Count != 1) return false;

            return desc.Requirements.Count == 0 || (TryGet(desc.Requirements[0], out var requirement) && requirement.Tier == desc.Tier - 1 && IsTierUpgrade(requirement));
        }

        private static bool IsEmpireUpgrade(ClaimTechDesc desc) => desc.TechType == ClaimTechType.Empire && desc.Tier > 0;

        private static bool IsProfessionUpgrade(ClaimTechDesc desc) => IsProfessionUpgrade(desc, out _);
        private static bool IsProfessionUpgrade(ClaimTechDesc desc, out int professionId)
        {
            professionId = desc.TechType switch
            {
                ClaimTechType.Forestry => (int)SkillType.Forestry,
                ClaimTechType.Carpentry => (int)SkillType.Carpentry,
                ClaimTechType.Masonry => (int)SkillType.Masonry,
                ClaimTechType.Mining => (int)SkillType.Mining,
                ClaimTechType.Smithing => (int)SkillType.Smithing,
                ClaimTechType.Scholar => (int)SkillType.Scholar,
                ClaimTechType.Leatherworking => (int)SkillType.Leatherworking,
                ClaimTechType.Hunting => (int)SkillType.Hunting,
                ClaimTechType.Tailoring => (int)SkillType.Tailoring,
                ClaimTechType.Farming => (int)SkillType.Farming,
                ClaimTechType.Fishing => (int)SkillType.Fishing,
                ClaimTechType.Foraging => (int)SkillType.Foraging,
                _ => -1
            };
            if (professionId <= 0 || desc.Tier <= 2 || (desc.Tier == 3 && desc.Requirements.Count != 1) || (desc.Tier > 3 && desc.Requirements.Count != 2)) return false;

            var hasTierRequirement = false;
            var hasPrevRequirement = desc.Tier == 3 || false;
            foreach (var requirementId in desc.Requirements)
            {
                if (!TryGet(requirementId, out var requirement)) return false;

                if (requirement.Tier == desc.Tier)
                {
                    hasTierRequirement |= IsTierUpgrade(requirement);
                }
                else if (requirement.Tier == desc.Tier - 1)
                {
                    hasPrevRequirement |= IsProfessionUpgrade(requirement, out var requirementProfessionId) && requirementProfessionId == professionId;
                }
                else return false;
            }

            return hasTierRequirement && hasPrevRequirement;
        }

        private static bool IsTownshipUpgrade(ClaimTechDesc desc)
        {
            if (desc.TechType != ClaimTechType.Settlement || desc.Tier <= 2) return false;
            if (desc.Tier == 3 && desc.Requirements.Count != 1) return false;
            if (desc.Tier > 3 && desc.Requirements.Count != 2) return false;

            foreach (var requirementId in desc.Requirements)
            {
                if (!TryGet(requirementId, out var requirement)) return false;

                if (requirement.Tier == desc.Tier)
                {
                    if (!IsTierUpgrade(requirement)) return false;
                }
                else if (requirement.Tier == desc.Tier - 1)
                {
                    if (!IsTownshipUpgrade(requirement)) return false;
                }
                else return false;
            }

            return true;
        }

        private static bool IsHomesteadUpgrade(ClaimTechDesc desc) => desc.TechType == ClaimTechType.Homestead && desc.Tier > 0;

        private static bool IsGeneralUpgrade(ClaimTechDesc desc) =>
            desc.Tier > 0 && desc.TechType is ClaimTechType.TownBank or ClaimTechType.OneWayWaystones or ClaimTechType.IrrigationTech;

        private static bool IsOneOffUpgrade(ClaimTechDesc desc)
        {
            if (IsEmpireUpgrade(desc)) return true;
            if (desc.TechType == ClaimTechType.RegionalBank) return desc.Tier > 0;
            if (desc.TechType == ClaimTechType.DestinationWaystones) return desc.Tier > 0;
            if (desc.Tier < 2 || desc.Requirements.Count != 1) return false;
            return TryGet(desc.Requirements[0], out var requirement) && requirement.Tier == desc.Tier && (desc.Tier == 2 ? IsTierUpgrade(requirement) : IsTownshipUpgrade(requirement));
        }
    }
}