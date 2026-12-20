using System;
using System.Linq;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ClaimModalView
    {
        public partial class StartEmpireOverlay : RishElement<StartEmpireOverlayProps, StartEmpireOverlayState>, IMountingListener, IPropsListener
        {
            private CountdownId SearchCountdown { get; set; }
            private Global.SubscriptionHandle subscription;

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;
                SubscribeToPreviousName();
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryState_OnUpdate;
                if (subscription != null && subscription.IsActive)
                {
                    subscription.Unsubscribe();
                }
                SearchCountdown.Stop();
            }

            private void SubscribeToPreviousName()
            {
                if (subscription != null && subscription.IsActive)
                {
                    subscription.Unsubscribe();
                }

                // Note: OnSubscribed() won't be called if this subscription returns no row.
                subscription = SpacetimeService.global.SubscriptionBuilder().OnError(OnSubscriptionError).OnApplied(OnSubscribed).Subscribe(new[]
                {
                    $"SELECT * FROM previous_empire_name",
                });

            }

            private void OnSubscriptionError(Global.ErrorContext context, Exception exception)
            {
                Log.Info(exception);
            }

            private void OnSubscribed(Global.SubscriptionEventContext context)
            {
                var previousName = context.Db.PreviousEmpireName.Iter().FirstOrDefault();
                if (previousName != null)
                {
                    SetEmpireName(previousName.EmpireName);
                }
                subscription.Unsubscribe();
            }


            protected override Element Render() => Form.Create(
                content: VStack.Create(
                    className: new ClassName
                        {
                            "empire-overlay",
                            "text-center"
                        },
                        gap: 3,
                        children: new Children
                        {
                            H4.Create(text: "Create an Empire"),
                            P.Create(text: $"Your Claim will become the Capital of your Empire. This will consume {{0}}.|~{ItemDesc.EmpireCurrencyName}"),
                            TextInput.Create(
                                value: State.empireName,
                                displayValue: "Empire Name",
                                displayValueIsPlaceholder: true,
                                autoFocus: true,
                                onChange: SetEmpireName,
                                invalid: State.empireName.IsEmpty || State.empireNameTaken,
                                updateOnEveryKeystroke: true),
                            State.empireNameTaken
                                ? P.Create(className: "text-red", text: "Empire name is already taken.")
                                : Element.Null,
                            EmpireCurrencyRequirement.Create(count: State.dustCount, required: ParametersDesc.Values.EmpireShardCost),
                            VStack.Create(
                                gap: 2,
                                children: new Children
                                {
                                    SmallButton.Create(
                                        action: FormEmpire,
                                        submitsForm: true,
                                        label: "Create Empire",
                                        disabled: State.empireName.IsEmpty || State.empireNameTaken || State.dustCount < ParametersDesc.Values.EmpireShardCost),
                                    SmallButton.Create(action: CancelEmpireFormation, label: "Cancel", type: SmallButton.Type.Secondary)
                                })
                        }));


            private void SetEmpireName(string v)
            {
                SetEmpireName((RishString)v);

                SearchCountdown.Stop();
                SearchCountdown = DoMotion.Countdown(0.5f, SearchEmpireName);
            }

            public void PropsDidChange()
            {
                SetupDustCount();
            }

            public void PropsWillChange()
            {
            }

            private void FormEmpire()
            {
                var icons = SpacetimeService.conn.Db.EmpireIconDesc.Iter().Where(x => !x.IsShape).ToArray();
                var shapes = SpacetimeService.conn.Db.EmpireIconDesc.Iter().Where(x => x.IsShape).ToArray();
                var primaryColors = SpacetimeService.conn.Db.EmpireColorDesc.Iter().Where(x => x.Color2Argb == null).ToArray();
                var secondaryColors = SpacetimeService.conn.Db.EmpireColorDesc.Iter().Where(x => x.Color2Argb != null).ToArray();
                var iconId = icons.ElementAtOrDefault(UnityEngine.Random.Range(0, icons.Length))?.Id ?? 0;
                var shapeId = shapes.ElementAtOrDefault(UnityEngine.Random.Range(0, shapes.Length))?.Id ?? 0;
                var color1Id = primaryColors.ElementAtOrDefault(UnityEngine.Random.Range(0, primaryColors.Length))?.Id ?? 0;
                var color2Id = secondaryColors.ElementAtOrDefault(UnityEngine.Random.Range(0, secondaryColors.Length))?.Id ?? 0;

                RequestManager.Shared.EmpireForm(Props.buildingEntityId, State.empireName, iconId, shapeId, color1Id, color2Id);

                Props.closeAction?.Invoke();
            }

            private void CancelEmpireFormation() => Props.closeAction?.Invoke();

            private void SearchEmpireName()
            {
                var nameToSearch = State.empireName.ToLowerInvariant();
                var nameTaken = Global.EmpireState.Enumerator.Any(state => state.Name.ToLowerInvariant() == nameToSearch);

                SetEmpireNameTaken(nameTaken);
            }

            private void InventoryState_OnUpdate(EventContext context, InventoryState oldRow, InventoryState newRow)
            {
                var inventories = InventoryState.GetNearbyPlayerInventories(Player.Local, BuildingState.Get(Props.buildingEntityId)).ToArray();
                if (inventories.All(x => x.EntityId != newRow.EntityId))
                {
                    return;
                }
                SetupDustCount();
            }

            private void SetupDustCount()
            {
                var inventories = InventoryState.GetNearbyPlayerInventories(Player.Local, BuildingState.Get(Props.buildingEntityId)).ToArray();
                var total = inventories.Sum(inv => inv.ItemCount(ItemDesc.EmpireCurrencyId, ItemType.Item));
                SetDustCount(total);
            }
        }

        [RishValueType]
        public struct StartEmpireOverlayProps
        {
            public ulong buildingEntityId;

            [IgnoreComparison]
            public Action closeAction;
        }

        [RishValueType]
        public struct StartEmpireOverlayState
        {
            public int dustCount;
            public RishString empireName;
            public bool empireNameTaken;
        }
    }
}