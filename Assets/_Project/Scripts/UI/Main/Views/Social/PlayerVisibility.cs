using System;
using BitCraft.Global;

namespace BitCraft.UI.Randy
{
    public static class VisibilityTypeExtensions
    {
        private static int? _count;
        public static int Count => _count ??= Enum.GetValues(typeof(VisibilityType)).Length;

        public static string GetName(this VisibilityType visibility) => visibility switch
        {
            VisibilityType.Public => "Public",
            VisibilityType.FriendsAndClaim => "Claim & Friends",
            VisibilityType.Friends => "Friends",
            VisibilityType.Private => "Private",
            _ => throw new ArgumentOutOfRangeException(nameof(visibility), visibility, null)
        };
        public static string GetDescription(this VisibilityType visibility) => visibility switch
        {
            VisibilityType.Public => "Status and location shared to everyone",
            VisibilityType.FriendsAndClaim => "Status and location shared to only claim and friends",
            VisibilityType.Friends => "Status and location shared to only friends",
            VisibilityType.Private => "Status and location shared to no one",
            _ => throw new ArgumentOutOfRangeException(nameof(visibility), visibility, null)
        };
    }
}