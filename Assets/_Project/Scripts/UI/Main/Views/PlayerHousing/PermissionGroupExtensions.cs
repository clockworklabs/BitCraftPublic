using System;
using System.Collections.ObjectModel;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public static class PermissionGroupExtensions
    {
        private static ReadOnlyCollection<PermissionGroup> _all;
        public static ReadOnlyCollection<PermissionGroup> All => _all ??= Enum.GetValues(typeof(PermissionGroup)).Cast<PermissionGroup>().ToList().AsReadOnly();

        public static string GetIcon(this PermissionGroup group) => group switch
        {
            PermissionGroup.Player => BasicIcons.Player,
            PermissionGroup.Claim => BasicIcons.Claim,
            PermissionGroup.Empire => SimplifiedIcons.Empire,
            PermissionGroup.Everyone => BasicIcons.Globe
        };
        public static string GetName(this PermissionGroup group) => group switch
        {
            PermissionGroup.Player => "Player",
            PermissionGroup.Claim => "Claim",
            PermissionGroup.Empire => "Empire",
            PermissionGroup.Everyone => "Everyone"
        };
    }
}