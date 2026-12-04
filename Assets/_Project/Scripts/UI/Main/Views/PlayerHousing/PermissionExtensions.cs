using System;
using System.Collections.ObjectModel;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public static class PermissionExtensions
    {
        private static ReadOnlyCollection<Permission> _all;
        public static ReadOnlyCollection<Permission> All => _all ??= Enum.GetValues(typeof(Permission)).Cast<Permission>().ToList().AsReadOnly();

        public static string GetIcon(this Permission group) => group switch
        {
            Permission.PendingVisitor => BasicIcons.Placeholder,
            Permission.Visitor => BasicIcons.User,
            Permission.Usage => SimplifiedIcons.Placeholder,
            Permission.Inventory => BasicIcons.Box,
            Permission.Build => BasicIcons.Durability,
            Permission.CoOwner => BasicIcons.LesserCrown,
            Permission.OverrideNoAccess => BasicIcons.Cross,
            Permission.Owner => BasicIcons.Crown,
        };
        public static string GetName(this Permission group) => group switch
        {
            Permission.PendingVisitor => "Pending Visitor",
            Permission.Visitor => "Visitor",
            Permission.Usage => "Usage",
            Permission.Inventory => "Inventory",
            Permission.Build => "Builder",
            Permission.CoOwner => "Co-Owner",
            Permission.OverrideNoAccess => "No Access",
            Permission.Owner => "Owner",
        };
    }
}