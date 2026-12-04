using System;
using System.Linq;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class BlacklistPlayerOverlay : RishElement<BlacklistPlayerOverlayProps, BlacklistPlayerOverlayState>, IMountingListener, IPropsListener<BlacklistPlayerOverlayProps>
        {
            private bool mounted;
            private int searchVersion;
            private int lifecycleVersion;

            void IMountingListener.ElementDidMount()
            {
                mounted = true;
                ++lifecycleVersion;
            }

            void IMountingListener.ElementWillUnmount()
            {
                mounted = false;
                ++lifecycleVersion;
                ++searchVersion;
            }

            void IPropsListener<BlacklistPlayerOverlayProps>.PropsWillChange() { }

            void IPropsListener<BlacklistPlayerOverlayProps>.PropsDidChange(BlacklistPlayerOverlayProps? previous)
            {
                if (previous.HasValue && previous.Value.empireEntityId == Props.empireEntityId) return;
                ++lifecycleVersion;
                ++searchVersion;
                SetSearchText(string.Empty);
                SetPlayerEntityId(0);
                SetError(string.Empty);
            }

            protected override Element Render() => VStack.Create(
                className: "empire-modal-overlays",
                gap: 3,
                children: new Children
                {
                    H4.Create(className: "text-center", text: "Block player"),
                    P.Create(className: "text-center", text: "Search for a player by name"),
                    PlayerSearch.Create(searchText: State.searchText, playerEntityId: State.playerEntityId, searchAction: Search),
                    !State.error.IsEmpty ? P.Create(className: "text-red", text: State.error, skipI18N: true) : Element.Null,
                    HStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "flex-basis-50",
                                label: "Block",
                                disabled: State.playerEntityId == 0,
                                action: ConfirmAdd),
                            SmallButton.Create(
                                className: "flex-basis-50",
                                label: "Cancel",
                                type: SmallButton.Type.Secondary,
                                action: Close)
                        })
                });

            private async void Search(string text)
            {
                var version = ++searchVersion;
                SetSearchText(text);
                SetPlayerEntityId(0);
                SetError(string.Empty);
                if (string.IsNullOrWhiteSpace(text)) return;
                try
                {
                    var escaped = text.Trim().ToLowerInvariant().Replace("'", "''");
                    var results = await SpacetimeService.global.Db.PlayerLowercaseUsernameState.RemoteQuery($"WHERE username_lowercase = '{escaped}'");
                    if (mounted && version == searchVersion)
                        SetPlayerEntityId(results.FirstOrDefault()?.EntityId ?? 0);
                }
                catch (Exception exception)
                {
                    if (mounted && version == searchVersion) SetError(exception.Message);
                }
            }

            private void ConfirmAdd()
            {
                if (State.playerEntityId == 0) return;
                var playerId = State.playerEntityId;
                var empireId = Props.empireEntityId;
                var version = lifecycleVersion;
                using (ManagedContext.New())
                {
                    UIState.ShowTakeover(new SimpleTakeover
                    {
                        title = "Block this player?",
                        message = "They will immediately lose citizenship if they belong to this empire and cannot rejoin until removed from the blocklist",
                        submitText = "Block",
                        critical = true,
                        showCancel = true,
                        submitAction = () =>
                        {
                            if (!mounted || version != lifecycleVersion) return;
                            SpacetimeService.global.Reducers.EmpireBlacklistAdd(empireId, playerId);
                            Close();
                        }
                    });
                }
            }

            private void Close()
            {
                mounted = false;
                ++lifecycleVersion;
                ++searchVersion;
                Props.closeAction?.Invoke();
            }
        }

        [RishValueType]
        public struct BlacklistPlayerOverlayProps
        {
            public ulong empireEntityId;
            [IgnoreComparison] public Action closeAction;
        }

        [RishValueType]
        public struct BlacklistPlayerOverlayState
        {
            public RishString searchText;
            public ulong playerEntityId;
            public RishString error;
        }
    }
}