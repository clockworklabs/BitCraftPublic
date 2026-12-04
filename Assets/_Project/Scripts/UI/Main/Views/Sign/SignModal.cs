using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SignModal : RishElement<SignModalProps, SignModalState>, IMountingListener, IPropsListener
    {
        void IPropsListener.PropsDidChange()
        {
            SetupTitle();
        }

        void IPropsListener.PropsWillChange()
        {
        }

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.BuildingNicknameState.OnInsert += BuildingNicknameState_OnInsert;
            SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate += BuildingNicknameState_OnUpdate;
            SpacetimeService.conn.Db.ClaimState.OnUpdate += ClaimState_OnUpdate;
            SpacetimeService.conn.Db.ClaimMemberState.OnInsert += ClaimMemberState_OnInsert;
            SpacetimeService.conn.Db.ClaimMemberState.OnUpdate += ClaimMemberState_OnUpdate;
            SpacetimeService.conn.Db.ClaimMemberState.OnDelete += ClaimMemberState_OnDelete;
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.BuildingNicknameState.OnInsert -= BuildingNicknameState_OnInsert;
            SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate -= BuildingNicknameState_OnUpdate;
            SpacetimeService.conn.Db.ClaimState.OnUpdate -= ClaimState_OnUpdate;
        }

        protected override Element Render() => InteriorModal.Create(
            entityId: Props.entityId,
            title: State.title,
            size: Modal.Size.MD,
            content: Text.Create(entityId: Props.entityId),
            editableTitle: true,
            canEditTitle: State.canEditTitle,
            onTitleEdited: OnTitleEdited
        );

        private void SetupTitle()
        {
            if (!BuildingState.TryGet(Props.entityId, out var buildingState))
            {
                return;
            }

            if (BuildingNicknameState.TryGet(buildingState.EntityId, out var buildingNicknameState) && !string.IsNullOrEmpty(buildingNicknameState.CensoredNickname))
            {
                SetTitle(Internationalization.I18N.DontLocalize(buildingNicknameState.CensoredNickname));
            }
            else if (BuildingDesc.TryGet(buildingState.BuildingDescriptionId, out var buildingDesc))
            {
                SetTitle(buildingDesc.Name);
            }
            else
            {
                SetTitle(default(RishString));
            }

            SetCanEditTitle(ClaimState.CanInteractWithBuilding(BuildingState.Get(buildingState.EntityId), ClaimPermission.Build));
        }

        private void SetupTitle(BuildingNicknameState buildingNicknameState)
        {
            if (!string.IsNullOrEmpty(buildingNicknameState.CensoredNickname))
            {
                SetTitle(Internationalization.I18N.DontLocalize(buildingNicknameState.CensoredNickname));
            }
            else if (BuildingState.TryGet(buildingNicknameState.EntityId, out var buildingState) && BuildingDesc.TryGet(buildingState.BuildingDescriptionId, out var buildingDesc))
            {
                SetTitle(buildingDesc.Name);
            }
            else
            {
                SetTitle(default(RishString));
            }
        }

        private void BuildingNicknameState_OnInsert(EventContext context, BuildingNicknameState row)
        {
            if (row.EntityId == Props.entityId)
            {
                SetupTitle(row);
            }
        }

        private void BuildingNicknameState_OnUpdate(EventContext dbEvent, BuildingNicknameState oldValue, BuildingNicknameState newValue)
        {
            if (newValue.EntityId == Props.entityId)
            {
                SetupTitle(newValue);
            }
        }

        private void ClaimState_OnUpdate(EventContext dbEvent, ClaimState oldValue, ClaimState newValue)
        {
            if (!BuildingState.TryGet(Props.entityId, out var buildingState) ||
                buildingState.ClaimEntityId != newValue.EntityId) return;
            UpdateCanEditTitle();
        }

        private void ClaimMemberState_OnInsert(EventContext context, ClaimMemberState row)
        {
            if (row.PlayerEntityId == Player.LocalEntityId)
            {
                UpdateCanEditTitle();
            }
        }

        private void ClaimMemberState_OnUpdate(EventContext context, ClaimMemberState oldRow, ClaimMemberState newRow)
        {
            if (newRow.PlayerEntityId == Player.LocalEntityId)
            {
                UpdateCanEditTitle();
            }
        }

        private void ClaimMemberState_OnDelete(EventContext context, ClaimMemberState row)
        {
            if (row.PlayerEntityId == Player.LocalEntityId)
            {
                UpdateCanEditTitle();
            }
        }

        private void UpdateCanEditTitle()
        {
            if (!BuildingState.TryGet(Props.entityId, out var buildingState)) return;
            SetCanEditTitle(ClaimState.CanInteractWithBuilding(buildingState, ClaimPermission.Build));
        }


        private void OnTitleEdited(string title) => RequestManager.Shared.NicknameBuilding(Props.entityId, title);
    }

    [RishValueType]
    public struct SignModalProps
    {
        public ulong entityId;
    }

    [RishValueType]
    public struct SignModalState
    {
        public RishString title;
        public bool canEditTitle;
    }
}