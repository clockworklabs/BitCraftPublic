#if !BITCRAFT_PRODUCTION
using BitCraft.Cheats;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class UserModerationModal
    {
        private partial class RestoreSupport : RishElement<UserModerationModalState, RestoreSupportState>
        {
            protected override Element Render()
            {
                var rtl = FlexibleRTL.Create(className: "flex-grow-1");

                return VStack.Create(
                    gap: 1,
                    children: new Children
                    {
                        HStack.Create(
                            gap: 1,
                            className: "align-items-center",
                            children: new Children
                            {
                                P.Create(text: "Restore Position"),
                                rtl,
                                Toggle.Create(on: State.restorePosition, action: SetRestorePosition)
                            }),
                        HStack.Create(
                            gap: 1,
                            className: "align-items-center",
                            children: new Children
                            {
                                P.Create(text: "Force Signout"),
                                rtl,
                                Toggle.Create(on: State.forceSignout, action: SetForceSignout)
                            }),
                        HStack.Create(
                            gap: 1,
                            className: "align-items-center",
                            children: new Children
                            {
                                P.Create(text: "Restore All Deployables Positions"),
                                rtl,
                                Toggle.Create(on: State.restoreAllDeployablesPositions, action: SetRestoreAllDeployablesPositions)
                            }),
                        HStack.Create(
                            gap: 1,
                            className: "align-items-center",
                            children: new Children
                            {
                                P.Create(text: "Store Deployables"),
                                rtl,
                                Toggle.Create(on: State.storeDeployables, action: SetStoreDeployables)
                            }),
                        HStack.Create(
                            gap: 1,
                            className: "align-items-center",
                            children: new Children
                            {
                                P.Create(text: "Clear Cargo"),
                                rtl,
                                Toggle.Create(on: State.clearCargo, action: SetClearCargo)
                            }),
                        HStack.Create(
                            gap: 1,
                            className: "align-items-center",
                            children: new Children
                            {
                                P.Create(text: "Clear Items"),
                                rtl,
                                Toggle.Create(on: State.clearItems, action: SetClearItems)
                            }),
                        HStack.Create(
                            gap: 1,
                            className: "align-items-center",
                            children: new Children
                            {
                                P.Create(text: "Clear Toolbelt"),
                                rtl,
                                Toggle.Create(on: State.clearToolbelt, action: SetClearToolbelt)
                            }),
                        SmallButton.Create(
                            label: "Restore",
                            disabled: Props.invalid || State.invalid,
                            irreversible: true,
                            action: Restore)
                    });
            }

            private void Restore() =>
                CheatCommands.RestorePlayerState(
                    Props.username,
                    State.restorePosition,
                    State.forceSignout,
                    State.restoreAllDeployablesPositions,
                    State.storeDeployables,
                    State.clearCargo,
                    State.clearItems,
                    State.clearToolbelt
                );
        }

        [RishValueType]
        public struct RestoreSupportState
        {
            public bool restorePosition;
            public bool forceSignout;
            public bool restoreAllDeployablesPositions;
            public bool storeDeployables;
            public bool clearCargo;
            public bool clearItems;
            public bool clearToolbelt;

            public bool invalid =>
                !forceSignout && !restorePosition && !restoreAllDeployablesPositions &&
                !storeDeployables && !clearCargo && !clearItems && !clearToolbelt;
        }
    }
}
#endif