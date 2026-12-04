using System;

namespace BitCraft.UI.Randy
{
    [Flags]
    public enum ClaimMemberPermissionsCode
    {
        None = 0,
        Member = 1,
        BuildingAuthorization = 2,
        StorageAuthorization = 4,
        Officer = 8,
        CoOwner = 16,
        Owner = 32,

    }
}