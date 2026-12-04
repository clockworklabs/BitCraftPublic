using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ClaimUniqueModal : RishElement<ClaimUniqueModalProps, ClaimUniqueModalState>, IMountingListener, IPropsListener
    {
        private Dictionary<ulong, LargeHexTile> HexTiles { get; } = new();
        
        void IMountingListener.ElementDidMount()
        {
            UIState.OnModalsStateChanged += UIState_OnModalsStateChanged;
            SpacetimeService.conn.Db.ClaimMemberState.OnInsert += ClaimMemberState_OnInsert;
            SpacetimeService.conn.Db.ClaimMemberState.OnDelete += ClaimMemberState_OnDelete;
            SpacetimeService.conn.Db.ClaimState.OnUpdate += ClaimState_OnUpdate;

            InitState();
        }
        void IMountingListener.ElementWillUnmount()
        {
            UIState.OnModalsStateChanged -= UIState_OnModalsStateChanged;
            SpacetimeService.conn.Db.ClaimMemberState.OnInsert -= ClaimMemberState_OnInsert;
            SpacetimeService.conn.Db.ClaimMemberState.OnDelete -= ClaimMemberState_OnDelete;
            SpacetimeService.conn.Db.ClaimState.OnUpdate -= ClaimState_OnUpdate;
            
            HexTiles.Clear();
        }

        void IPropsListener.PropsDidChange()
        {
            var index = 0;
            if (Props.entityId > 0)
            {
                for (int i = 0, n = State.claims.Count; i < n; i++)
                {
                    if (State.claims[i].entityId == Props.entityId)
                    {
                        index = i;
                        break;
                    }
                }
            }
            SetSelectedIndex(index);
            
            // Subscription?.Unsubscribe();
            // Subscription = SpacetimeService.global.SubscriptionBuilder().Subscribe(new[]
            // {
            //     $"SELECT * FROM location_state WHERE entity_id = {claimState.OwnerBuildingEntityId}"
            // });
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            if (State.claims.Count <= 0) return Element.Null;

            var index = Mathf.Clamp(State.selectedIndex, 0, State.claims.Count - 1);

            var claim = State.claims[index];
            
            var options = new RishList<DropdownOption>();
            if(State.claims.Count > 1)
            {
                foreach (var data in State.claims)
                {
                    options.Add(I18N.DontLocalize(data.name));
                }
            }

            return UniqueModal.Create(
                type: ModalType.Claims,
                size: Modal.Size.XXL,
                title: claim.name,
                overlay: State.overlay,
                content: ClaimModalView.Create(
                    claimEntityId: claim.entityId,
                    buildingEntityId: 0,
                    onOverlay: Sappy.SetOverlay),
                dropdownOptions: options,
                onDropdown: SappyState.SetSelectedIndex,
                hyperlink: Hyperlinks.CreateClaimHyperlink(claim.entityId),
                hexTile: claim.hexTile);
        }

        private void InitState()
        {
            using (ManagedContext.New())
            {
                var data = new RishList<ClaimData>();
                foreach (var claimMemberState in SpacetimeService.conn.Db.ClaimMemberState.PlayerEntityId.Filter(Player.LocalEntityId))
                {
                    var entityId = claimMemberState.ClaimEntityId;
                    string name;
                    ulong buildingEntityId;
                    if (ClaimState.TryGet(entityId, out var claimState))
                    {
                        name = claimState.CensoredName;
                        buildingEntityId = claimState.OwnerBuildingEntityId;
                    } else if (Global.ClaimState.TryGet(entityId, out var globalClaimState))
                    {
                        name = globalClaimState.CensoredName;
                        buildingEntityId = globalClaimState.OwnerBuildingEntityId;
                    }
                    else
                    {
                        continue;
                    }
                    
                    LargeHexTile? hexTile;
                    if (HexTiles.TryGetValue(entityId, out var claimHexTile))
                    {
                        hexTile = claimHexTile;
                    }
                    else if (LocationState.TryGet(buildingEntityId, out var locationState))
                    {
                        hexTile = locationState.SmallHexTileCoordinates.ParentLargeTile;
                    }
                    else if (Global.LocationState.TryGet(buildingEntityId, out var globalLocationState))
                    {
                        hexTile = globalLocationState.SmallHexTileCoordinates.ParentLargeTile;
                    }
                    else
                    {
                        LoadHexTile(entityId, buildingEntityId);
                        hexTile = null;
                    }

                    if (hexTile.HasValue)
                    {
                        HexTiles[entityId] = hexTile.Value;
                    }
                    
                    data.Add(new ClaimData
                    {
                        entityId = entityId,
                        name = name,
                        hexTile = hexTile
                    });
                }
                SetClaims(data);
            }
        }

        private async void LoadHexTile(ulong entityId, ulong buildingEntityId)
        {
            LargeHexTile? hexTile;
            
            var results = await SpacetimeService.conn.Db.LocationState.RemoteQuery($"WHERE entity_id = {buildingEntityId}");
            if (results.Length > 0)
            {
                hexTile = results[0].SmallHexTileCoordinates.ParentLargeTile;
            }
            else
            {
                var globalResults = await SpacetimeService.global.Db.LocationState.RemoteQuery($"WHERE entity_id = {buildingEntityId}");
                if (globalResults.Length > 0)
                {
                    hexTile = globalResults[0].SmallHexTileCoordinates.ParentLargeTile;
                }
                else
                {
                    hexTile = null;
                }
            }

            if (hexTile.HasValue)
            {
                HexTiles[entityId] = hexTile.Value;

                using (ManagedContext.New())
                {
                    var claims = new RishList<ClaimData>();
                    for (int i = 0, n = State.claims.Count; i < n; i++)
                    {
                        var data = State.claims[i];
                        if (data.entityId == entityId)
                        {
                            data.hexTile = hexTile.Value;
                        }
                        claims.Add(data);
                    }
                    SetClaims(claims);
                }
            }
        }

        [SapTarget]
        private void SetOverlay(ModalOverlay value)
        {
            using (ManagedContext.New())
            {
                RishList<ModalOverlay> overlay;
                if (value.IsValid)
                {
                    overlay = new RishList<ModalOverlay> { State.overlay, value };
                }
                else
                {
                    if (State.overlay.Count <= 1)
                    {
                        overlay = RishList<ModalOverlay>.Null;
                    }
                    else
                    {
                        overlay = new RishList<ModalOverlay>();
                        for (int i = 0, n = State.overlay.Count - 1; i < n; i++)
                        {
                            overlay.Add(State.overlay[i]);
                        }
                    }
                }

                SetOverlay(overlay);
            }
        }

        private static void UIState_OnModalsStateChanged()
        {
            if (UIState.IsOpen(ModalType.Claims))
            {
                UIState.CloseInterior(ClaimInteriorModal.ActiveClaimTotemEntityId);
            }
        }

        private void ClaimMemberState_OnInsert(EventContext dbEvent, ClaimMemberState insertedValue)
        {
            if (insertedValue.PlayerEntityId == Player.LocalEntityId)
            {
                AddClaim(insertedValue.ClaimEntityId);
            }
        }
        private void ClaimMemberState_OnDelete(EventContext dbEvent, ClaimMemberState deletedValue)
        {
            if (deletedValue.PlayerEntityId == Player.LocalEntityId)
            {
                RemoveClaim(deletedValue.ClaimEntityId);
            }
        }

        private void ClaimState_OnUpdate(EventContext context, ClaimState oldRow, ClaimState newRow)
        {
            if(RemoveClaim(newRow.EntityId))
            {
                AddClaim(newRow);
            }
        }

        private bool AddClaim(ulong entityId) => AddClaim(ClaimState.Get(entityId));
        private bool AddClaim(ClaimState state)
        {
            if (state == null) return false;

            using (ManagedContext.New())
            {
                LargeHexTile? hexTile;
                if (HexTiles.TryGetValue(state.EntityId, out var claimHexTile))
                {
                    hexTile = claimHexTile;
                }
                else if (LocationState.TryGet(state.OwnerBuildingEntityId, out var locationState))
                {
                    hexTile = locationState.SmallHexTileCoordinates.ParentLargeTile;
                }
                else if (Global.LocationState.TryGet(state.OwnerBuildingEntityId, out var globalLocationState))
                {
                    hexTile = globalLocationState.SmallHexTileCoordinates.ParentLargeTile;
                }
                else
                {
                    LoadHexTile(state.EntityId, state.OwnerBuildingEntityId);
                    hexTile = null;
                }

                var data = new ClaimData
                {
                    entityId = state.EntityId,
                    name = state.CensoredName,
                    hexTile = hexTile
                };
                var claims = new RishList<ClaimData> { State.claims, data };
                claims.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.InvariantCultureIgnoreCase));
                SetClaims(claims);
            }

            return true;
        }

        private bool RemoveClaim(ulong entityId)
        {
            using (ManagedContext.New())
            {
                var claims = new RishList<ClaimData>();
                foreach (var data in State.claims)
                {
                    if (data.entityId == entityId) continue;
                    claims.Add(data);
                }

                if (claims.Count == State.claims.Count) return false;

                SetClaims(claims);
            }

            return true;
        }
    }

    [RishValueType]
    public struct ClaimUniqueModalProps
    {
        public ulong entityId;
    }

    public struct ClaimData
    {
        public ulong entityId;
        public RishString name;
        public LargeHexTile? hexTile;
    }

    [RishValueType]
    public struct ClaimUniqueModalState
    {
        public RishList<ClaimData> claims;
        public int selectedIndex;
        public RishList<ModalOverlay> overlay;
    }
}