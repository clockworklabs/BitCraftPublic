using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SignModal
    {
        private partial class Text : RishElement<TextProps, TextState>, IMountingListener, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                if (PlayerNoteState.TryGet(Props.entityId, out var playerNoteState))
                {
                    SetText(playerNoteState.CensoredText);
                }

                if (LocationState.TryGet(Props.entityId, out var locationState) && ClaimState.TryGetClaimDescOnTile(locationState.SmallHexTileCoordinates, out var claim))
                {
                    SetCanEdit(claim.CanInteractWith(ClaimPermission.Build));
                    return;
                }

                SetCanEdit(true);
            }

            void IPropsListener.PropsWillChange()
            {
            }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PlayerNoteState.OnInsert += PlayerNoteState_OnInsert;
                SpacetimeService.conn.Db.PlayerNoteState.OnUpdate += PlayerNoteState_OnUpdate;
                SpacetimeService.conn.Db.PlayerNoteState.OnDelete += PlayerNoteState_OnDelete;
                SpacetimeService.conn.Db.ClaimState.OnUpdate += ClaimState_OnUpdate;
                SpacetimeService.conn.Db.ClaimMemberState.OnInsert += ClaimMemberState_OnInsert;
                SpacetimeService.conn.Db.ClaimMemberState.OnUpdate += ClaimMemberState_OnUpdate;
                SpacetimeService.conn.Db.ClaimMemberState.OnDelete += ClaimMemberState_OnDelete;
                SpacetimeService.conn.Db.ClaimTileState.OnInsert += ClaimTileState_OnInsert;
                SpacetimeService.conn.Db.ClaimTileState.OnDelete += ClaimTileState_OnDelete;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PlayerNoteState.OnUpdate -= PlayerNoteState_OnUpdate;
                SpacetimeService.conn.Db.ClaimState.OnUpdate -= ClaimState_OnUpdate;
                SpacetimeService.conn.Db.ClaimMemberState.OnInsert -= ClaimMemberState_OnInsert;
                SpacetimeService.conn.Db.ClaimMemberState.OnUpdate -= ClaimMemberState_OnUpdate;
                SpacetimeService.conn.Db.ClaimMemberState.OnDelete -= ClaimMemberState_OnDelete;
                SpacetimeService.conn.Db.ClaimTileState.OnInsert -= ClaimTileState_OnInsert;
                SpacetimeService.conn.Db.ClaimTileState.OnDelete -= ClaimTileState_OnDelete;
            }

            protected override Element Render() => TextContent.Create(
                text: State.text,
                canEdit: State.canEdit,
                saveAction: OnTextSaved);

            private void PlayerNoteState_OnInsert(EventContext dbEvent, PlayerNoteState insertedValue)
            {
                if (insertedValue.EntityId == Props.entityId)
                {
                    SetText(insertedValue.CensoredText);
                }
            }

            private void PlayerNoteState_OnUpdate(EventContext dbEvent, PlayerNoteState oldValue, PlayerNoteState newValue)
            {
                if (newValue.EntityId == Props.entityId)
                {
                    SetText(newValue.CensoredText);
                }
            }

            private void PlayerNoteState_OnDelete(EventContext dbEvent, PlayerNoteState deletedValue)
            {
                if (deletedValue.EntityId == Props.entityId)
                {
                    SetText(string.Empty);
                }
            }

            private void ClaimState_OnUpdate(EventContext dbEvent, ClaimState oldValue, ClaimState newValue)
            {
                if (LocationState.TryGet(Props.entityId, out var locationState) &&
                    ClaimState.TryGetClaimDescOnTile(locationState.SmallHexTileCoordinates, out var claim) &&
                    claim.EntityId == newValue.EntityId)
                {
                    SetCanEdit(newValue.CanInteractWith(ClaimPermission.Build));
                }
            }

            private void ClaimMemberState_OnInsert(EventContext context, ClaimMemberState row)
            {
                if (row.PlayerEntityId == Player.LocalEntityId && row.ClaimEntityId == Props.entityId)
                {
                    SetCanEdit(ClaimState.Get(row.ClaimEntityId).CanInteractWith(ClaimPermission.Build));
                }
            }

            private void ClaimMemberState_OnUpdate(EventContext context, ClaimMemberState oldRow, ClaimMemberState newRow)
            {
                if (newRow.PlayerEntityId == Player.LocalEntityId && newRow.ClaimEntityId == Props.entityId)
                {
                    SetCanEdit(ClaimState.Get(newRow.ClaimEntityId).CanInteractWith(ClaimPermission.Build));
                }
            }

            private void ClaimMemberState_OnDelete(EventContext context, ClaimMemberState row)
            {
                if (row.PlayerEntityId == Player.LocalEntityId && row.ClaimEntityId == Props.entityId)
                {
                    SetCanEdit(ClaimState.Get(row.ClaimEntityId).CanInteractWith(ClaimPermission.Build));
                }
            }

            private void ClaimTileState_OnInsert(EventContext dbEvent, ClaimTileState insertedValue)
            {
                if (LocationState.TryGet(Props.entityId, out var buildingLocationState) &&
                    LocationState.TryGet(insertedValue.EntityId, out var claimTileLocationState) &&
                    buildingLocationState.Coordinates == claimTileLocationState.Coordinates &&
                    ClaimState.TryGet(insertedValue.ClaimId, out var claim))
                {
                    SetCanEdit(claim.CanInteractWith(ClaimPermission.Build));
                }
            }

            private void ClaimTileState_OnDelete(EventContext dbEvent, ClaimTileState deletedValue)
            {
                if (LocationState.TryGet(Props.entityId, out var buildingLocationState) &&
                    LocationState.TryGet(deletedValue.EntityId, out var claimTileLocationState) &&
                    buildingLocationState.Coordinates == claimTileLocationState.Coordinates)
                {
                    SetCanEdit(true);
                }
            }

            private void OnTextSaved(RishString name) => RequestManager.Shared.SetSignText(Props.entityId, name);
        }
    }

    [RishValueType]
    public struct TextProps
    {
        public ulong entityId;
    }

    [RishValueType]
    public struct TextState
    {
        public RishString text;
        public bool canEdit;
    }
}