using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public struct MemberData : IEquatable<MemberData>
    {
        public ulong EntityId;
        public RishString UserName;
        public RishString Title;
        public ClaimMemberPermissionsCode Permissions;

        public MemberData(ulong entityId, string userName, string title,
            ClaimMemberPermissionsCode memberPermissions = ClaimMemberPermissionsCode.None)
        {
            EntityId = entityId;
            UserName = userName;
            Title = title;
            Permissions = memberPermissions;
        }

        public bool Equals(MemberData other)
        {
            return EntityId == other.EntityId &&
                   UserName.Equals(other.UserName) &&
                   Title.Equals(other.Title) &&
                   Permissions == other.Permissions;
        }

        public override bool Equals(object obj)
        {
            return obj is MemberData other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(EntityId, UserName, Title, (int)Permissions);
        }
    }
}