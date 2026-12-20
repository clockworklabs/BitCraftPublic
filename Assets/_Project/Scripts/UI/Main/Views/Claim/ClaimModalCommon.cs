using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;


namespace BitCraft.UI.Randy
{
    public static class ClaimModalCommon
    {
        public const int MaxResearchTiers = 10;

        private static int GetPermissionScore(this ClaimMemberState a, ulong claimOwner)
        {
            var score = a.PlayerEntityId == claimOwner ? 0 : 10000;
            score += a.CoOwnerPermission ? 0 : 1000;
            score += a.OfficerPermission ? 0 : 100;
            score += a.BuildPermission ? 0 : 10;
            score += a.InventoryPermission ? 0 : 1;

            return score;
        }

        public class MemberPermissionsComparer : IComparer<ClaimMemberState>
        {
            private readonly ulong _claimOwner;

            public MemberPermissionsComparer(ulong ownerId)
            {
                _claimOwner = ownerId;
            }

            public int Compare(ClaimMemberState x, ClaimMemberState y)
            {
                var xScore = x.GetPermissionScore(_claimOwner);
                var yScore = y.GetPermissionScore(_claimOwner);

                if (xScore == yScore)
                {
                    return string.Compare(x.UserName, y.UserName, StringComparison.Ordinal);
                }

                return xScore - yScore;
            }
        }

        public static ClaimMemberPermissionsCode GetClaimMemberPermissions(this ClaimState claim, ulong tenantEntityId)
        {
            if (claim == null)
            {
                return ClaimMemberPermissionsCode.None;    // In theory, a null claim or supplies of 0f should/could grant Owner permissions. Guess it's a case-by-case
            }

            var claimMember = claim.GetMemberEntry(tenantEntityId);

            return claimMember.GetClaimMemberPermissions(claim);
        }

        public static ClaimMemberPermissionsCode GetClaimMemberPermissions(this ClaimMemberState claimMember, ClaimState claim = null)
        {
            var memberPermission = ClaimMemberPermissionsCode.None;

            if (claimMember == null)
            {
                return memberPermission;    // In theory, a null claim or supplies of 0f should/could grant Owner permissions. Guess it's a case-by-case
            }

            memberPermission |= ClaimMemberPermissionsCode.Member;

            if (claimMember.PlayerEntityId == (claim ?? ClaimState.Get(claimMember.ClaimEntityId)).OwnerPlayerEntityId)
            {
                memberPermission |= ClaimMemberPermissionsCode.Owner;
            }

            if (claimMember.CoOwnerPermission)
            {
                memberPermission |= ClaimMemberPermissionsCode.CoOwner;
            }

            if (claimMember.OfficerPermission)
            {
                memberPermission |= ClaimMemberPermissionsCode.Officer;
            }

            if (claimMember.InventoryPermission)
            {
                memberPermission |= ClaimMemberPermissionsCode.StorageAuthorization;
            }

            if (claimMember.BuildPermission)
            {
                memberPermission |= ClaimMemberPermissionsCode.BuildingAuthorization;
            }

            return memberPermission;
        }

        public static Portrait.Type GetRentMemberPortrait(ulong rentEntityId, ulong playerEntityId)
        {
            //self
            if (playerEntityId == Player.LocalEntityId) return Portrait.Type.Self;

            //claim member
            var rent = SpacetimeService.conn.Db.RentState.EntityId.Find(rentEntityId);
            if (rent != null)
            {
                return GetClaimMemberPortrait(rent.ClaimEntityId, playerEntityId);
            }

            return Portrait.Type.Traveler;
        }

        public static Portrait.Type GetClaimMemberPortrait(ulong claimEntityId, ulong playerEntityId)
        {
            //self
            if (playerEntityId == Player.LocalEntityId) return Portrait.Type.Self;

            if (ClaimState.TryGet(claimEntityId, out var claim))
            {
                return claim.Members.Any(a => a.PlayerEntityId == playerEntityId)
                    ? Portrait.Type.ClaimMember
                    : Portrait.Type.NonClaimMember;
            }

            return Portrait.Type.Traveler;
        }


        public static bool PlayerCanEditMemberPermissions(MemberData memberData, ClaimMemberPermissionsCode playerPermissions)
        {
            //owner or officer can edit players
            var editable = (playerPermissions.HasFlag(ClaimMemberPermissionsCode.Officer) ||
                                playerPermissions.HasFlag(ClaimMemberPermissionsCode.CoOwner) ||
                                playerPermissions.HasFlag(ClaimMemberPermissionsCode.Owner)) &&

                           Player.LocalEntityId != memberData.EntityId;

            // Only co-owners and owner can edit an officer's permission
            if (memberData.Permissions.HasFlag(ClaimMemberPermissionsCode.Officer) &&

                !(playerPermissions.HasFlag(ClaimMemberPermissionsCode.Owner) ||
                  playerPermissions.HasFlag(ClaimMemberPermissionsCode.CoOwner)))
            {
                editable = false;
            }

            // only owner can edit co-owner
            if (memberData.Permissions.HasFlag(ClaimMemberPermissionsCode.CoOwner) &&
                !playerPermissions.HasFlag(ClaimMemberPermissionsCode.Owner))
            {
                editable = false;
            }

            return editable;
        }

        public static ClaimMemberPermissionsCode SetPermission(this ClaimMemberPermissionsCode perm, ClaimMemberPermissionsCode permToUpdate, bool hasPerm)
        {
            if (hasPerm)
            {
                perm |= permToUpdate;

                //Officer permission ALWAYS have storage + building
                //so these toggles should turn ON if you set Officer to true
                if (permToUpdate == ClaimMemberPermissionsCode.Officer)
                {
                    perm |= ClaimMemberPermissionsCode.StorageAuthorization;
                    perm |= ClaimMemberPermissionsCode.BuildingAuthorization;
                }
                //co-owner disables officer and vice-versa
                else if (permToUpdate == ClaimMemberPermissionsCode.CoOwner)
                {
                    perm |= ClaimMemberPermissionsCode.Officer;
                    perm |= ClaimMemberPermissionsCode.StorageAuthorization;
                    perm |= ClaimMemberPermissionsCode.BuildingAuthorization;
                }
            }
            else
            {
                perm &= ~permToUpdate;

                //officers always have storage and building
                if (permToUpdate == ClaimMemberPermissionsCode.StorageAuthorization ||
                    permToUpdate == ClaimMemberPermissionsCode.BuildingAuthorization)
                {
                    perm &= ~ClaimMemberPermissionsCode.Officer;
                    perm &= ~ClaimMemberPermissionsCode.CoOwner;
                }
                //co-owner disables officer and vice-versa
                //note: is this true? Looks like server says co-owner permission can be set without setting officer)
                else if (permToUpdate == ClaimMemberPermissionsCode.Officer)
                {
                    perm &= ~ClaimMemberPermissionsCode.CoOwner;
                }
                // else if (permToUpdate == ClaimMemberPermissionsCode.CoOwner)
                // {
                //     perm &= ~ClaimMemberPermissionsCode.Officer;
                // }
            }

            return perm;
        }

        public static string GetMemberTitle(ExperienceStack bestSkill)
        {
            if (bestSkill == null)
            {
                return null;
            }

            return $"{{0}}, Level {{1}}|~{bestSkill.Skill.Title}|~{bestSkill.Level}";
        }

        public static string GetResearchTileIcon(ClaimTechDesc techDesc)
        {
            if (techDesc.Id == GetResearchTierTechId(techDesc.Tier)) return SimplifiedIcons.Flag;
            if (techDesc.Id == GetResearchToolsTechId(techDesc.Tier)) return SimplifiedIcons.ClaimResearchTools;
            if (techDesc.Id == GetEmpireTechId()) return SimplifiedIcons.Empire;

            if (techDesc.Members > 0) return SimplifiedIcons.ClaimResearchMembers;
            if (techDesc.Area > 0) return SimplifiedIcons.ClaimResearchArea;
            if (techDesc.Supplies > 0) return SimplifiedIcons.ClaimResearchSupplies;
            return SimplifiedIcons.Flag;
        }

        public static string GetResearchTechName(ClaimTechDesc techDesc)
        {
            return $"{{0}} {{1}}|~{GetResearchTechTitle(techDesc)}|~{GetResearchEffectText(techDesc)}";
        }

        public static string GetResearchTechTitle(ClaimTechDesc techDesc)
        {
            if (techDesc.Id == GetResearchTierTechId(techDesc.Tier)) return "Tier";
            if (techDesc.Id == GetResearchToolsTechId(techDesc.Tier)) return "Perfected Tools";
            if (techDesc.Id == GetEmpireTechId()) return string.Empty;

            if (techDesc.Members > 0) return "Members";
            if (techDesc.Area > 0) return "Area";
            if (techDesc.Supplies > 0) return "Supplies";
            return "Tier";
        }

        public static string GetResearchEffectText(ClaimTechDesc techDesc)
        {
            if (techDesc.Id == GetResearchTierTechId(techDesc.Tier)) return $"{techDesc.Tier}";
            if (techDesc.Id == GetResearchToolsTechId(techDesc.Tier)) return $"Tier {{0}}|~{techDesc.Tier}";
            if (techDesc.Id == GetEmpireTechId()) return "Empire";

            if (techDesc.Members > 0) return $"{techDesc.Members}";
            if (techDesc.Area > 0) return $"{techDesc.Area}";
            if (techDesc.Supplies > 0) return $"+{{0}}|~{NumberFormat.ToDisplay(techDesc.Supplies)}";
            return $"{techDesc.Tier}";
        }

        public static int GetResearchTierTechId(int tier)
        {
            return tier * 100;
        }

        public static int GetResearchToolsTechId(int tier)
        {
            return GetResearchTierTechId(tier + 1) - 10;
        }

        private static int GetEmpireTechId()
        {
            return 10000;
        }

        public static ClaimTechDesc[] FilterTechsByType(int i, int tier, ClaimTechDesc[] techs)
        {
            var techsByType = techs;
            switch (i)
            {
                //0: member cap increase
                case 0:
                    {
                        techsByType = techsByType.Where(a => a.Members > 0).ToArray();
                        break;
                    }
                //1: tile cap increase
                case 1:
                    {
                        techsByType = techsByType.Where(a => a.Area > 0).ToArray();
                        break;
                    }
                //2: perfected tools
                case 2:
                    {
                        techsByType = techsByType.Where(a => a.Id == ((tier + 1) * 100) - 10).ToArray();
                        break;
                    }
                //3: supply pool cap increase
                case 3:
                    {
                        techsByType = techsByType.Where(a => a.Supplies > 0).ToArray();
                        break;
                    }
                //4: empire tech
                case 4:
                    {
                        // 10000 is the Empire Tech Id. The alternative is to add an extra column in the csv where this will be the only entry with a TRUE value.
                        techsByType = techsByType.Where(a => a.Id == GetEmpireTechId()).ToArray();
                        break;
                    }
            }

            return techsByType;
        }

    }
}