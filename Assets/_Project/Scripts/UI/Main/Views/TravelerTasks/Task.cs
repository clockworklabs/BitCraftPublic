using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class TravelerTasksModal
    {
        public partial class Task : RishElement<TaskProps, TaskState>, IMountingListener, IPropsListener<TaskProps>
        {
            private List<ItemStack> RequiredItems { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.TravelerTaskState.OnUpdate += OnTravelerTaskUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.TravelerTaskState.OnUpdate -= OnTravelerTaskUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;

                RequiredItems = null;
            }

            void IPropsListener<TaskProps>.PropsDidChange(TaskProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                Setup(TravelerTaskState.Get(Props.entityId));
                SetRerollCost(ParametersDesc.Values.TravelerTaskRerollCreditCost);
            }

            void IPropsListener<TaskProps>.PropsWillChange() { }

            protected override Element Render() => SimpleContainer.Create(
                className: "traveler-task",
                showOverflow: true,
                content: Div.Create(
                    children: new Children
                    {
                        MotionDiv.Create(
                            initial: new Initial { opacity = false },
                            animate: new Target { opacity = State.completed ? 0.5f : 1f },
                            children: VStack.Create(
                                className: "p-3",
                                gap: 3,
                                children: new Children
                                {
                                    HStack.Create(
                                        gap: 3,
                                        children: new Children
                                        {
                                            VStack.Create(
                                                className: "flex-grow-1",
                                                gap: 3,
                                                children: new Children
                                                {
                                                    H5.Create(text: State.title),
                                                    P.Create(text: State.description)
                                                }),
                                            VStack.Create(
                                                className: new ClassName
                                                {
                                                    "traveler-task-requests",
                                                    "align-items-end"
                                                },
                                                gap: 3,
                                                children: new Children
                                                {
                                                    H6.Create(className: "alpha-50", text: "Requests"),
                                                    HStack.Create(gap: 1, children: State.requests)
                                                })
                                        }),
                                    HStack.Create(
                                        className: new ClassName
                                        {
                                            "mr-n3",
                                            "overflow-hidden"
                                        },
                                        children: new Children
                                        {
                                            HStack.Create(
                                                className: "flex-grow-1",
                                                gap: 2,
                                                children: new Children
                                                {
                                                    VStack.Create(
                                                        className: "flex-grow-1",
                                                        gap: 1,
                                                        children: State.rewards),
                                                    !State.completed && !State.hasItems
                                                        ? Div.Create(
                                                            className: new ClassName
                                                            {
                                                                "traveler-task-rewards",
                                                                "pr-3"
                                                            },
                                                            children: SmallButton.Create(
                                                                type: SmallButton.Type.Secondary,
                                                                icon: BasicIcons.Reset,
                                                                disabled: Props.credits < State.rerollCost,
                                                                action: Sappy.OnRerollButtonClicked))
                                                        : Element.Null
                                                }),
                                            MotionDiv.Create(
                                                className: "pl-3",
                                                initial: new Initial { maxWidth = false },
                                                animate: new Target { maxWidth = Length.Percent(State is { hasItems: true, completed: false } ? 100 : 0) },
                                                children: SimpleTooltip.Create(
                                                    showTip: true,
                                                    text: Props.withinTravelerProximity ? null : "Need to be close to the traveler to turn in this task.",
                                                    anchor: TooltipAnchor.Bottom,
                                                    error: true,
                                                    content: RightLargeButton.Create(action: Collect, label: "Collect", disabled: !Props.withinTravelerProximity)))
                                        })
                                })),
                        MotionDiv.Create(
                            className: new ClassName
                            {
                                "position-absolute",
                                "left-50",
                                "translate-x",
                                "top-0",
                                "mt-n1"
                            },
                            initial: new Initial { opacity = false },
                            animate: new Target { opacity = State.completed ? 1f : 0f },
                            children: BadgeLabel.Create(
                                badge: SmallBadgeProps.Sufficient,
                                backgroundFill: true,
                                label: "Collected"))
                    }));

            private void Collect() => RequestManager.Shared.PlayerCompleteTask(Props.entityId, Props.travelerEntityId);

            private void OnTravelerTaskUpdate(EventContext ctx, TravelerTaskState oldValue, TravelerTaskState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            private void OnInventoryUpdate(EventContext ctx, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId != Player.LocalEntityId || newValue.InventoryIndex != Player.MainInventoryIndex) return;

                Setup(newValue);
            }

            private void Setup(TravelerTaskState state)
            {
                using (ManagedContext.New())
                {
                    string title, description;
                    Children requests, rewards;
                    if (TravelerTaskDesc.TryGet(state?.TaskId ?? 0, out var desc))
                    {
                        title = "Traveler Task";
                        description = desc.Description;
                        RequiredItems = desc.RequiredItems;
                        requests = new Children();
                        foreach (var request in desc.RequiredItems)
                        {
                            requests.Add(request.ItemType switch
                            {
                                ItemType.Item => ItemInstance.Create(id: request.ItemId, quantity: request.Quantity),
                                ItemType.Cargo => CargoInstance.Create(id: request.ItemId, quantity: request.Quantity)
                            });
                        }

                        rewards = new Children();
                        foreach (var reward in desc.RewardedItems)
                        {
                            rewards.Add(Reward.Create(
                                            spriteAddress: reward.ItemType switch
                                            {
                                                ItemType.Item => ItemDesc.Get(reward.ItemId)?.GetSpriteAddress(reward.Quantity),
                                                ItemType.Cargo => CargoDesc.Get(reward.ItemId)?.IconAssetName
                                            },
                                            amount: reward.Quantity));
                        }

                        if (!ExperienceStackF32.IsNullOrEmpty(desc.RewardedExperience))
                        {
                            var reward = desc.RewardedExperience;
                            rewards.Add(Reward.Create(
                                            icon: SkillDesc.Get(reward.SkillId)?.IconAssetName,
                                            amount: Mathf.CeilToInt(reward.Quantity)));
                        }
                    }
                    else
                    {
                        title = null;
                        description = null;
                        RequiredItems = null;
                        requests = Children.Null;
                        rewards = Children.Null;
                    }

                    SetTitle(title);
                    SetDescription(description);
                    SetRequests(requests);
                    SetRewards(rewards);
                    var completed = state?.Completed ?? true;
                    SetCompleted(completed);

                    if (!completed)
                    {
                        Setup(InventoryState.GetByOwner(Player.LocalEntityId));
                    }
                }
            }

            private void Setup(InventoryState state) => SetHasItems(RequiredItems != null && (state?.Has(RequiredItems) ?? false));

            [SapTarget]
            private void OnRerollButtonClicked()
            {
                using (ManagedContext.New())
                {
                    ShowOverlay(new ModalOverlay
                    {
                        border = RTLDetails.Simple(),
                        content = ConfirmationOverlay.Create(
                            style: new Style { width = 504 },
                            content: VStack.Create(
                                className: "align-items-center",
                                gap: 4,
                                children: new Children
                                {
                                    H4.Create(text: "Reroll"),
                                    RTL.Create(
                                        size: RTL.Size.S400,
                                        details: RTLDetails.Simple()),
                                    Icon.Create(
                                        size: 5,
                                        symbol: SimplifiedIcons.Tutorials),
                                    H5.Create(text: $"-{{0}} {{1}}|~{State.rerollCost}|~{(State.rerollCost == 1 ? "Task" : "Tasks")}"),
                                    P.Create(
                                        className: "text-center",
                                        text: $"Reroll the selected task for the cost of <style=highlight>{{0}} {{1}}</style>? This will replace it with a new random task.|~{State.rerollCost}|~{(State.rerollCost == 1 ? "Task" : "Tasks")}",
                                        enableRichText: true)
                                }),
                            confirmButtonText: "Reroll",
                            confirmAction: Sappy.Reroll,
                            cancelAction: Sappy.HideOverlay
                        )
                    });
                }
            }

            [SapTarget]
            private void Reroll()
            {
                SpacetimeService.conn.Reducers.PlayerRerollTravelerTask(Props.entityId);
                HideOverlay();
            }

            private void ShowOverlay(ModalOverlay overlay) => Props.overlayAction?.Invoke(overlay);

            [SapTarget]
            private void HideOverlay() => ShowOverlay(default);
        }

        [RishValueType]
        public struct TaskProps
        {
            public ulong entityId;
            public ulong travelerEntityId;
            public bool withinTravelerProximity;
            public uint credits;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayAction;
        }

        [RishValueType]
        public struct TaskState
        {
            public RishString title;
            public RishString description;
            public Children requests;
            public Children rewards;

            public bool completed;

            public bool hasItems;
            public int rerollCost;
        }
    }
}