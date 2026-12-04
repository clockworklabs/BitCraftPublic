using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class DigSiteModal
    {
        public partial class Controls : RishElement<DigSiteControlsProps, DigSiteControlsState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;
                SpacetimeService.conn.Db.StaminaState.OnUpdate += StaminaState_OnUpdate;
                SpacetimeService.conn.Db.PlayerActionState.OnUpdate += PlayerActionState_OnUpdate;
                GeneralTransactionHandler.OnTransactionErrorEvent += GeneralTransactionHandler_OnTransactionErrorEvent;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryState_OnUpdate;
                SpacetimeService.conn.Db.StaminaState.OnUpdate -= StaminaState_OnUpdate;
                SpacetimeService.conn.Db.PlayerActionState.OnUpdate -= PlayerActionState_OnUpdate;
                GeneralTransactionHandler.OnTransactionErrorEvent -= GeneralTransactionHandler_OnTransactionErrorEvent;
            }

            void IPropsListener.PropsDidChange()
            {
                if (Props.heightDifferenceCurrent == 0 ||
                    //<0 is cancelled or init
                    Props.progress < 0)
                {
                    SetIsDigging(false);
                }
                else
                {
                    SetIsDigging(Player.Local.BaseActionState.ActionType == PlayerActionType.Terraform);
                }

                SetupToolRequirement();
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                return VStack.Create(
                    gap: 3,
                    className: new ClassName
                    {
                        "flex-grow-1",
                        "align-items-center",
                        "py-4"
                    },
                    children: new Children
                    {
                        ProgressInfo.Create(
                            elevation: Props.elevation,
                            finalDigElevation: Props.finalDigElevation,
                            completedEffort: Props.completedEffort,
                            totalEffort: Props.totalEffort),
                        RTL.Create(
                            className: "flex-grow-1",
                            size: RTL.Size.S400,
                            details: RTLDetails.Simple()),
                        VStack.Create(
                            gap: 2,
                            className: new ClassName
                            {
                                "dig-site-controls",
                                "align-items-center",
                                "align-self-stretch"
                            },
                            children: new Children
                            {
                                SmallTile.Create(
                                    disabled: !State.meetsToolRequirement || State.isDigging,
                                    selected: Props.heightDifferenceCurrent > 0,
                                    icon: BasicIcons.ChevronUp,
                                    action: OnUpButtonClicked),
                                LargeButton.Create(
                                    className: "align-self-stretch",
                                    label: State.isDigging ? "Stop" : "Dig",
                                    disabled: !State.meetsToolRequirement || Props.heightDifferenceCurrent == 0,
                                    action: OnDigButtonClicked
                                ),
                                SmallTile.Create(
                                    disabled: !State.meetsToolRequirement || State.isDigging || Props.finalDigElevation <= 1,
                                    selected: Props.heightDifferenceCurrent < 0,
                                    icon: BasicIcons.ChevronDown,
                                    action: OnDownButtonClicked),
                            }),
                        RTL.Create(
                            className: "flex-grow-1",
                            size: RTL.Size.S400,
                            details: RTLDetails.Simple()),
                        ToolRequirement.Create(
                            type: State.requiredToolType,
                            tier: State.requiredToolTier,
                            meetsRequirement: State.meetsToolRequirement)
                    });
            }

            private void OnUpButtonClicked()
            {
                Props.digDirectionChangedAction?.Invoke(DigDirection.Up);
            }

            private void OnDigButtonClicked()
            {
                Props.digAction?.Invoke(State.isDigging);

                if (!State.isDigging)
                {
                    SetIsDigging(true);
                }
            }

            private void OnDownButtonClicked()
            {
                Props.digDirectionChangedAction?.Invoke(DigDirection.Down);
            }

            private void SetupToolRequirement()
            {
                var toolRequirement = TerraformRecipeDesc.GetRecipeByDistance(Props.heightDifferenceOriginal).ToolRequirement;

                SetToolRequirement(toolRequirement.Level, toolRequirement.ToolType);

                SetupMeetsToolRequirement();
            }

            private void SetToolRequirement(int tier, int type)
            {
                SetRequiredToolTier(tier);
                SetRequiredToolType(type);
            }

            private void SetupMeetsToolRequirement() => SetMeetsToolRequirement(
                RecipeUtils.MeetsToolRequirement(State.requiredToolType, State.requiredToolTier, Player.Local.State));


            private void InventoryState_OnUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId != Player.LocalEntityId)
                {
                    return;
                }

                SetupMeetsToolRequirement();
            }

            private void StaminaState_OnUpdate(EventContext dbEvent, StaminaState oldValue, StaminaState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId || !State.isDigging)
                {
                    return;
                }

                var terraformRecipeDesc = TerraformRecipeDesc.GetRecipeByDistance(Props.heightDifferenceOriginal);
                if (newValue.Stamina < terraformRecipeDesc.StaminaPerAction)
                {
                    SetIsDigging(false);
                }
            }

            private void PlayerActionState_OnUpdate(EventContext dbEvent, PlayerActionState oldValue, PlayerActionState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId || !State.isDigging)
                {
                    return;
                }

                if (newValue.LastActionResult != PlayerActionResult.Success ||
                    newValue.ActionType != PlayerActionType.Terraform)
                {
                    SetIsDigging(false);
                }
            }


            private void GeneralTransactionHandler_OnTransactionErrorEvent(string title, string description) =>
                SetIsDigging(false);

        }

        [RishValueType]
        public struct DigSiteControlsProps
        {
            public ulong buildingId;
            public short elevation;
            public short originalElevation;
            public int finalDigElevation;
            public int completedEffort;
            public int totalEffort;
            public int progress;

            [IgnoreComparison]
            public Action<DigDirection> digDirectionChangedAction;

            [IgnoreComparison]
            public Action<bool> digAction;

            public short heightDifferenceOriginal => (short)(finalDigElevation - originalElevation);
            public short heightDifferenceCurrent => (short)(finalDigElevation - elevation);
        }

        [RishValueType]
        public struct DigSiteControlsState
        {
            public int requiredToolTier;
            public int requiredToolType;
            public bool meetsToolRequirement;
            public bool isDigging;
        }
    }
}