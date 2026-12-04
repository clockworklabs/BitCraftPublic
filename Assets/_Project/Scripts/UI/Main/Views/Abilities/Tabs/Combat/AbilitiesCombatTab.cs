using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class AbilitiesCombatTab : RishElement<NoProps, AbilitiesCombatTabState>
    {
        private static readonly List<CombatGroupData> Data;

        static AbilitiesCombatTab()
        {
            var byWeaponType = new Dictionary<int, List<int>>();
            foreach (var combatActionDesc in CombatActionDesc.Enumerator)
            {
                if (combatActionDesc.AutoCast || !combatActionDesc.LearnedByPlayer || combatActionDesc.WeaponTypeRequirements.Count <= 0) continue;
                var weaponTypeId = combatActionDesc.WeaponTypeRequirements[0];
                if (!byWeaponType.TryGetValue(weaponTypeId, out var list))
                {
                    list = new List<int>();
                    byWeaponType.Add(weaponTypeId, list);
                }
                list.Add(combatActionDesc.Id);
            }

            var huntingIds = new List<int>();
            Data = new List<CombatGroupData>();
            foreach (var (weaponTypeId, list) in byWeaponType)
            {
                var weaponTypeDesc = WeaponTypeDesc.Get(weaponTypeId);
                if (weaponTypeDesc.Hunting)
                {
                    huntingIds.AddRange(list);
                }
                else
                {
                    Data.Add(new CombatGroupData(weaponTypeDesc.Name, list));
                }
            }

            Data.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.InvariantCultureIgnoreCase));

            if (huntingIds.Count > 0)
            {
                Data.Insert(0, new CombatGroupData("Hunting", huntingIds));
            }
        }

        protected override Element Render()
        {
            var children = new Children { AutoAttackGroup.Create(searchString: State.searchString) };
            foreach (var data in Data)
            {
                children.Add(CombatGroup.Create(title: data.Title, ids: data.Ids, searchString: State.searchString));
            }

            return VStack.Create(
                className: "flex-grow-1",
                gap: 2,
                children: new Children
                {
                    TextInput.Create(displayValue: "Search", displayValueIsPlaceholder: true, value: State.searchString, onChange: Sappy.OnSearchChanged),
                    VScrollView.Create(className: "flex-grow-1", gap: 3, children: children)
                });
        }

        [SapTarget]
        private void OnSearchChanged(string value) => SetSearchString(value);

        private class CombatGroupData
        {
            public string Title { get; private set; }
            public List<int> Ids { get; private set; }

            public CombatGroupData(string title, List<int> ids)
            {
                Title = title;
                Ids = new List<int>(ids);
                Ids.Sort((a, b) => string.Compare(CombatActionDesc.Get(a).Name, CombatActionDesc.Get(b).Name, StringComparison.InvariantCultureIgnoreCase));
            }
        }

    }

    [RishValueType]
    public struct AbilitiesCombatTabState
    {
        public RishString searchString;
    }
}