using System;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;
using System.Collections.Generic;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class PermissionList : RishElement<PermissionListProps>
        {
            private static Dictionary<Global.EmpirePermission, string> PermissionNames = new Dictionary<Global.EmpirePermission, string>()
            {
                { Global.EmpirePermission.SupplyNode, "Supply Watchtowers" },
                { Global.EmpirePermission.CollectHexiteCapsule, "Collect Hexite Capsules" },
                { Global.EmpirePermission.BuildWatchtower, "Build Watchtowers" },
                { Global.EmpirePermission.FlagWatchtowerToSiege, "Mark Watchtowers for Siege" },
                { Global.EmpirePermission.AproveEmpireSubmissions, "Approve Empire Submissions" },
                { Global.EmpirePermission.PromoteLesserRanks, "Promote Lower Ranks" },
                { Global.EmpirePermission.CraftHexiteCapsule, "Craft Hexite Capsules" },
                { Global.EmpirePermission.HarvestEmpireResources, "Harvest Empire Resources" },
                { Global.EmpirePermission.WithdrawEmpireCurrency, $"Withdraw {{0}}|~{ItemDesc.EmpireCurrencyName}" },
                { Global.EmpirePermission.ManageBlacklist, "Manage Blocklist" },
            };

#if UNITY_EDITOR
            static PermissionList()
            {
                var numPermissions = Enum.GetNames(typeof(Global.EmpirePermission)).Length;
                for (int i = 0; i < numPermissions; i++)
                {
                    var val = (Global.EmpirePermission)i;
                    if (val != Global.EmpirePermission.Count && !PermissionNames.ContainsKey(val))
                    {
                        Debug.LogError($"EmpireModal.PermissionList.PermissionName missing {val}");
                    }
                }
            }
#endif

            protected override Element Render()
            {
                var leftListItems = new Children();
                var rightListItems = new Children();
                var leftListCount = Mathf.CeilToInt((Props.permissions.Count - 1) / 2f);

                for (var i = 0; i < Props.permissions.Count; i++)
                {
                    if (i == (int)Global.EmpirePermission.Count)
                    {
                        continue;
                    }

                    var listItem = PermissionListItem.Create(
                        index: i,
                        isOn: Props.permissions[i],
                        text: PermissionNames[(Global.EmpirePermission)i],
                        isEditable: Props.isEditable,
                        toggleAction: OnPermissionListItemToggled);

                    if (i < leftListCount)
                    {
                        leftListItems.Add(listItem);
                        continue;
                    }

                    rightListItems.Add(listItem);
                }

                return HStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        VStack.Create(
                            className: "flex-basis-50",
                            gap: 2,
                            children: leftListItems),
                        VStack.Create(
                            className: "flex-basis-50",
                            gap: 2,
                            children: rightListItems)
                    }
                );
            }

            private void OnPermissionListItemToggled(int index, bool value) => Props.changeAction?.Invoke(index, value);
        }

        [RishValueType]
        public struct PermissionListProps
        {
            public RishList<bool> permissions;
            public bool isEditable;

            [IgnoreComparison]
            public Action<int, bool> changeAction;
        }
    }
}