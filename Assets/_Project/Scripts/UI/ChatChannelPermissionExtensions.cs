using BitCraft.Global;

namespace BitCraft.UI.Randy
{
    public static class ChatChannelPermissionExtensions
    {
        public static string GetIcon(this ChatChannelPermission permission) => permission switch
        {
            ChatChannelPermission.PendingInvitation => BasicIcons.Timer,
            ChatChannelPermission.AccessRequested => BasicIcons.Question,
            ChatChannelPermission.Member => BasicIcons.User,
            ChatChannelPermission.Officer => BasicIcons.LesserCrown,
            ChatChannelPermission.Banned => BasicIcons.Cross,
            ChatChannelPermission.Owner => BasicIcons.Crown,
        };
        public static string GetName(this ChatChannelPermission permission) => permission switch
        {
            ChatChannelPermission.PendingInvitation => "Pending Invitation",
            ChatChannelPermission.AccessRequested => "Access Requested",
            ChatChannelPermission.Member => "Member",
            ChatChannelPermission.Officer => "Officer",
            ChatChannelPermission.Banned => "Banned",
            ChatChannelPermission.Owner => "Owner"
        };
    }
}