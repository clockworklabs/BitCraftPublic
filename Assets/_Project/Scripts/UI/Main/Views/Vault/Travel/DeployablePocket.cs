using System.Linq;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        private partial class DeployablePocket : RishElement<DeployablePocketProps, DeployablePocketState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PlayerPrefsState.OnUpdate += PlayerPrefsState_OnUpdate;
                SpacetimeService.conn.Db.DeployableCollectibleState.OnUpdate += DeployableCollectibleState_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PlayerPrefsState.OnUpdate -= PlayerPrefsState_OnUpdate;
                SpacetimeService.conn.Db.DeployableCollectibleState.OnUpdate -= DeployableCollectibleState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }


            protected override Element Render() => SimpleContextual.Create(
                content: CollectibleInstance.Create(
                    id: Props.id,
                    quantity: Props.quantity,
                    disabled: Props.isActivated,
                    badges: State.isDefaultDeployable ? EntityBadges.Favorited : EntityBadges.None,
                    selectable: true,
                    buttonType: ButtonType.VaultCollectible,
                    tooltipAnchor: TooltipAnchor.Top,
                    action: OnCollectibleInstanceClicked),
                entries: State.contextualEntries);

            private void InitState()
            {
                using (ManagedContext.New())
                {
                    var contextualEntries = new RishList<ContextualEntry>();
                    var isDefaultDeployable = Props.id == SpacetimeService.conn.Db.PlayerPrefsState.EntityId.Find(Player.LocalEntityId)?.DefaultDeployableCollectibleId;

                    var deployableDescriptionId = SpacetimeService.conn.Db.DeployableDesc.DeployFromCollectibleId.Find(Props.id)?.Id ?? 0;
                    if (Props.isActivated)
                    {
                        var deployState = SpacetimeService.conn.Db.DeployableCollectibleState.Iter().Where(d => d.CollectibleId == Props.id && d.Location != null).FirstOrDefault();
                        if (deployState != null)
                        {
                            var region = SpacetimeService.conn.Db.WorldRegionState.Iter().First();
                            contextualEntries.Add(new ContextualEntry
                            {
                                label = "Recover",
                                action = () => RequestManager.Shared.StoreDeployable(deployState.DeployableEntityId, true)
                            });
                            if (DeployableDesc.TryGet((int)deployableDescriptionId, out var deployable) && deployable.CanAutoFollow)
                            {
                                contextualEntries.Add(new ContextualEntry
                                {
                                    label = $"Toggle Auto-Follow {{0}}|~{(deployState.AutoFollow ? "OFF" : "ON")}",
                                    action = () => SpacetimeService.conn.Reducers.DeployableToggleAutoFollow((int)deployableDescriptionId)
                                });
                            }
                        }
                        else
                        {
                            // This should only happen if there was an error somewhere.
                            // If the deployable is active there should alwyas be a collectible state with a location.
                            // Allow the player to recover it by collectible id so they can use it again.
                            contextualEntries.Add(new ContextualEntry
                            {
                                label = "Recover",
                                action = () => RequestManager.Shared.StoreDeployableByCollectibleId(Props.id)
                            });
                        }

                    }
                    else
                    {
                        var isDisabledInInterior = false;
                        if (Player.Local.FloatCoordinates.Dimension != Dimensions.OVERWORLD)
                        {
                            if (DeployableDesc.TryGet((int)deployableDescriptionId, out var deployable) && !deployable.CanEnterPortals)
                            {
                                isDisabledInInterior = true;
                            }
                            if (!DimensionNetworkState.CanDeployDeployables())
                            {
                                isDisabledInInterior = true;
                            }
                        }


                        contextualEntries.Add(new ContextualEntry
                        {
                            label = "Deploy",
                            disabled = isDisabledInInterior,
                            tooltip = isDisabledInInterior ? "You cannot deploy this here" : string.Empty,
                            action = () => LocalPlayerAction.ToggleCollectible(Props.index)
                        });
                    }

                    contextualEntries.Insert(1, new ContextualEntry
                    {
                        label = "Add to Action Bar",
                        action = () => RequestManager.Shared.AddAbilityToEmptySlot(new AbilityType.DeployableToggle(Props.id))
                    });

                    contextualEntries.Add(new ContextualEntry
                    {
                        label = "Set as default",
                        disabled = isDefaultDeployable,
                        tooltip = "Press Shift + V to deploy",
                        action = () => LocalPlayerAction.SetDefaultDeployable(Props.id)
                    });

                    contextualEntries.Add(new ContextualEntry
                    {
                        label = "Convert to deed",
                        disabled = Props.locked || (Props.isActivated && Props.quantity <= 1),
                        tooltip = Props.locked
                            ? "This deployable can't be converted"
                            : Props.isActivated && Props.quantity <= 1
                                ? "Can't convert a deployable that is deployed"
                                : "Convert to an item deed in your inventory",
                        action = () => LocalPlayerAction.ConvertCollectibleIntoDeed(Props.index)
                    });

                    SetContextualEntries(contextualEntries);
                    SetIsDefaultDeployable(isDefaultDeployable);
                }
            }

            private void PlayerPrefsState_OnUpdate(EventContext dbEvent, PlayerPrefsState oldValue, PlayerPrefsState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId)
                {
                    InitState();
                }
            }

            private void DeployableCollectibleState_OnUpdate(EventContext context, DeployableCollectibleState oldRow, DeployableCollectibleState newRow)
            {
                if (newRow.OwnerEntityId == Player.LocalEntityId)
                {
                    InitState();
                }
            }

            private void OnCollectibleInstanceClicked() => LocalPlayerAction.ToggleCollectible(Props.index);

            private static async Task<DeployableStateV2> GetDeployableState(int deployableDescriptionId)
            {
                var deployableState = SpacetimeService.conn.Db.DeployableStateV2.OwnerId.Filter(Player.LocalEntityId).FirstOrDefault(x => x.DeployableDescriptionId == deployableDescriptionId);
                if (deployableState != null)
                {
                    return deployableState;
                }

                var result = await SpacetimeService.conn.Db.DeployableStateV2.RemoteQuery($"WHERE owner_id = {Player.LocalEntityId} AND deployable_description_id = {deployableDescriptionId}");
                return result.Length > 0 ? result[0] : null;
            }
        }

        [RishValueType]
        public struct DeployablePocketProps
        {
            public int index;
            public int id;
            public int quantity;
            public bool isActivated;
            public bool locked;
        }

        [RishValueType]
        public struct DeployablePocketState
        {
            public RishList<ContextualEntry> contextualEntries;
            public bool isDefaultDeployable;
        }
    }
}