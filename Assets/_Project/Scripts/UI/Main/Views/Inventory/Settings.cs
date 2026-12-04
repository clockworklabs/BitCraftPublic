using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class InventoryModal
    {
        private partial class Settings : RishElement<NoProps, SettingsState>, IPropsListener, IMountingListener
        {
            void IPropsListener.PropsDidChange()
            {
                Setup(SpacetimeService.conn.Db.PlayerSettingsState.EntityId.Find(Player.LocalEntityId));
            }

            void IPropsListener.PropsWillChange()
            {
            }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PlayerSettingsState.OnInsert += PlayerSettingsState_OnInsert;
                SpacetimeService.conn.Db.PlayerSettingsState.OnUpdate += PlayerSettingsState_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PlayerSettingsState.OnInsert -= PlayerSettingsState_OnInsert;
                SpacetimeService.conn.Db.PlayerSettingsState.OnUpdate -= PlayerSettingsState_OnUpdate;
            }

            protected override Element Render() => SimpleContainer.Create(
                className: new ClassName
                {
                    "inventory-settings",
                    "position-absolute"
                },
                context: UIContext.HUD,
                content: VStack.Create(
                    className: "p-3",
                    gap: 2,
                    children: new Children
                    {
                        H5.Create(text: "Inventory Settings"),
                        HStack.Create(
                            className: "align-items-center",
                            gap: 3,
                            children: new Children
                            {
                                P.Create(text: "Auto pick-up items"),
                                FlexibleRTL.Create(className: "flex-grow-1"),
                                Toggle.Create(
                                    State.fillPlayerInventory,
                                    action: OnFillPlayerInventoryToggled)
                            }),
                        HStack.Create(
                            className: "align-items-center",
                            gap: 3,
                            children: new Children
                            {
                                P.Create(text: "Fill deployables first"),
                                FlexibleRTL.Create(className: "flex-grow-1"),
                                Toggle.Create(
                                    State.fillDeployablesFirst,
                                    action: OnFillDeployablesFirstToggled)
                            })
                    }));

            private void Setup(PlayerSettingsState playerSettingsState)
            {
                if (playerSettingsState == null)
                {
                    return;
                }

                SetFillPlayerInventory(playerSettingsState.FillPlayerInventory);
                SetFillDeployablesFirst(playerSettingsState.FillDeployableInventoryFirst);
            }

            private void PlayerSettingsState_OnInsert(EventContext context, PlayerSettingsState row)
            {
                if (row.EntityId == Player.LocalEntityId)
                {
                    Setup(row);
                }
            }

            private void PlayerSettingsState_OnUpdate(EventContext context, PlayerSettingsState oldRow, PlayerSettingsState newRow)
            {
                if (newRow.EntityId == Player.LocalEntityId)
                {
                    Setup(newRow);
                }
            }

            private static void OnFillDeployablesFirstToggled(bool value)
            {
                var settings = GetOrCreatePlayerSettings();
                settings.FillDeployableInventoryFirst = value;
                SpacetimeService.conn.Reducers.PlayerSettingsStateUpdate(settings);
            }

            private static void OnFillPlayerInventoryToggled(bool value)
            {
                var settings = GetOrCreatePlayerSettings();
                settings.FillPlayerInventory = value;
                SpacetimeService.conn.Reducers.PlayerSettingsStateUpdate(settings);
            }

            private static PlayerSettingsState GetOrCreatePlayerSettings()
            {
                var settings = SpacetimeService.conn.Db.PlayerSettingsState.EntityId.Find(Player.LocalEntityId);
                return settings != null ? settings : new PlayerSettingsState
                {
                    EntityId = Player.LocalEntityId,
                    FillPlayerInventory = true
                };
            }
        }

        [RishValueType]
        public struct SettingsState
        {
            public bool fillPlayerInventory;
            public bool fillDeployablesFirst;

            [Default]
            private static SettingsState Default => new() { fillPlayerInventory = true };
        }
    }
}