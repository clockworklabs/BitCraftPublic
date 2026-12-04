using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class RentalTerminalView : RishElement<RentalTerminalModalState>
    {
        protected override Element Render()
        {
            var rent = SpacetimeService.conn.Db.RentState.EntityId.Find(Props.rentEntityId);

            if (rent == null)
            {
                // No rent at all, this shouldn't happen.
                return UnauthorizedContent(false, false);
            }

            var claim = ClaimState.Get(rent.ClaimEntityId);

            if (claim == null)
            {
                // No rent at all, this shouldn't happen.
                return UnauthorizedContent(false, false);
            }

            var member = claim.GetMemberEntry(Player.LocalEntityId);
            var isCoOwner = claim.OwnerPlayerEntityId == Player.LocalEntityId ||
                            (member != null && member.CoOwnerPermission);
            var isRented = Props.tenants.Any();
            var isListed = Props.active;
            var isTenant = isRented && Props.tenants.Contains(Player.LocalEntityId);

            // Tenants have the normal view, whoever they are.
            if (isTenant)
            {
                //being evicted
                if (Props.evictionEnd > 0)
                {
                    return RentalTerminalBeingEvictedView.Create(
                        rentEntityId: Props.rentEntityId,
                        paidRent: Props.paidRent,
                        dailyRent: Props.dailyRent,
                        duration: RentalTerminalCommon.GetRentedDuration(Props.dailyRent, Props.paidRent, Props.evictionEnd),
                        startTime: ServerTime.CurrentTime);
                }

                return RentalTerminalRentedView.Create(
                    rentEntityId: Props.rentEntityId,
                    tenantEntityId: Props.tenants.Any() ? Props.tenants[0] : 0,
                    tenants: Props.tenants,
                    tenantNames: Props.tenantNames,
                    tenantTitles: Props.tenantTitles,
                    evictionEnd: Props.evictionEnd,
                    dailyRent: Props.dailyRent,
                    paidRent: Props.paidRent);
            }

            //not tenant (owner or prospective owner)
            var listedNotRented = isListed &&
                                  !isRented &&
                                  claim.Members.Any(m => m.PlayerEntityId == Player.LocalEntityId);

            // Claim owners can list and unlist and manage other rentals
            if (isCoOwner ||

                // Listed unrented rentals can be rented by a claim member
                listedNotRented)
            {
                return RentalTerminalMainView.Create(props: new RentalTerminalRentMainViewProps()
                {
                    isCoOwner = isCoOwner,
                    rentEntityId = Props.rentEntityId,
                    timeToVacate = Props.timeToVacate,
                    isRented = isRented,
                    isListed = isListed,
                    dailyRent = Props.dailyRent,
                    tenantName = Props.tenantNames.Any() ? Props.tenantNames[0] : string.Empty,
                    coinDeposit = Props.coinDeposit
                });
            }

            // Not authorized
            return UnauthorizedContent(isListed, isRented);
        }

        private Element UnauthorizedContent(bool isActive, bool isRented)
        {
            return Element.Null;
        }

    }
}