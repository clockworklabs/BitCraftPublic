using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;

using System.Linq;
using RishUI.MemoryManagement;
using SpacetimeDB;

namespace BitCraft.UI.Randy
{
    public partial class RentalTerminalModal : RishElement<RentalTerminalModalProps, RentalTerminalModalState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.RentState.OnUpdate += RentState_OnUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.RentState.OnUpdate -= RentState_OnUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            var dimension = GameState.Coordinates(Props.buildingEntityId).Dimension;
            var dimensionDescriptionNetwork = DimensionNetworkState.Get(dimension);
            var rent = SpacetimeService.conn.Db.RentState.DimensionNetworkId.Find(dimensionDescriptionNetwork.EntityId);
            UpdateState(rent);
        }
        void IPropsListener.PropsWillChange() { }


        protected override Element Render()
        {
            return InteriorModal.Create(
                entityId: Props.buildingEntityId,
                size: Modal.Size.MD,
                title: "Rental Terminal",
                subtitle: State.subTitle,
                icon: BasicIcons.House,
                content: RentalTerminalView.Create(props: State));
        }

        private void RentState_OnUpdate(EventContext dbEvent, RentState oldValue, RentState newValue)
        {
            if (newValue.EntityId != State.rentEntityId) return;

            UpdateState(newValue);
        }

        void UpdateState(RentState rent)
        {
            var claim = ClaimState.Get(rent.ClaimEntityId);

            SetAlert(Element.Null);
            SetRentEntityId(rent.EntityId);

            var isActive = rent.Active;
            SetActive(isActive);

            using (ManagedContext.New())
            {
                RishList<ulong> tenants;
                if (claim != null)
                {
                    List<ulong> tempTenants = rent.WhiteList.Select(a => claim.GetMemberEntry(a)).Where(a => a != null)
                        .Select(a => a.PlayerEntityId).ToList();
                    // Add players on the whitelist that are not part of the claim at the end of the list
                    foreach (var p in rent.WhiteList)
                    {
                        if (!tempTenants.Contains(p))
                        {
                            tempTenants.Add(p);
                        }
                    }

                    tenants = tempTenants;
                }
                else
                {
                    tenants = rent.WhiteList;
                }

                SetTenants(tenants);

                var isRented = tenants.Any();
                SetSubTitle(isRented ? "Rented" : (isActive ? "Listed" : "Unlisted"));

                AsyncUpdateState(rent, tenants);
            }

            SetEvictionEnd(rent.EvictionTimestamp != null ? (ulong)rent.EvictionTimestamp.Value.MicrosecondsSinceUnixEpoch : 0);

            //Time to Vacate if Evict Always 24 hours for Release 5.0
            SetTimeToVacate(86400);

            SetDailyRent(rent.DailyRent);
            SetPaidRent(rent.PaidRent);

            //Initial Required Deposit Always 2x of the Rent Price Per Day.
            SetCoinDeposit((int)(rent.DailyRent * 2));
        }

        async void AsyncUpdateState(RentState rent, RishList<ulong> tenants)
        {
            // Delayed fetching tenant names
            if (rent.WhiteList.Count > 0)
            {
                var tenantNames = new List<RishString>();
                var tenantTitles = new List<RishString>();

                var tenantsQuery = $"WHERE entity_id = {tenants[0]}";
                for (int i = 1; i < tenants.Count; i++)
                {
                    tenantsQuery += $"OR entity_id = {tenants[i]}";
                }

                var tenantPlayers = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery(tenantsQuery);
                var tenantExperienceStates = await SpacetimeService.conn.Db.ExperienceState.RemoteQuery(tenantsQuery);
                foreach (var tenantEntityId in tenants)
                {
                    var experienceState = tenantExperienceStates.First(a => a.EntityId == tenantEntityId);
                    var bestSkill = experienceState.GetBestSkill();
                    var title = ClaimModalCommon.GetMemberTitle(bestSkill);

                    tenantTitles.Add(title);
                    tenantNames.Add(tenantPlayers.First(t => t.EntityId == tenantEntityId).CensoredUsername);
                }

                using (ManagedContext.New())
                {
                    SetTenantNames(tenantNames);
                    SetTenantTitles(tenantTitles);
                }
            }
        }
    }

    [RishValueType]
    public struct RentalTerminalModalProps
    {
        public ulong buildingEntityId;
    }

    [RishValueType]
    public struct RentalTerminalModalState
    {
        public RishList<ulong> tenants;
        public RishList<RishString> tenantNames;
        public RishList<RishString> tenantTitles;
        public RishString searchPlayerText;
        public int coinDeposit;
        public ulong rentEntityId;
        public bool active;
        public uint dailyRent;
        public ulong evictionEnd;
        public Element alert;
        public RishString subTitle;
        public ulong timeToVacate;
        public uint paidRent;
    }


}