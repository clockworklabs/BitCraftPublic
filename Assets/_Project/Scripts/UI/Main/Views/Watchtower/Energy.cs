using BitCraft.Spacetime;
using Motion;
using RishUI;
using Roots;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class WatchtowerModal
    {
        public partial class Energy : RishElement<EnergyProps, EnergyState>, IMountingListener, IPropsListener
        {
            private const int SecondsInADay = 60 * 60 * 24;
            private const int HexiteCapsuleId = 2000000;

            private TweenAnimationId<int> DecayCountdown { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireNodeState.OnUpdate += OnEmpireNodeUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += OnEmpirePlayerDataStateInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += OnEmpirePlayerDataStateUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += OnEmpirePlayerDataStateDelete;
                SetupPlayerEmpireEntityId(Global.EmpirePlayerDataState.Get(Player.LocalEntityId));
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireNodeState.OnUpdate -= OnEmpireNodeUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= OnEmpirePlayerDataStateInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= OnEmpirePlayerDataStateUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= OnEmpirePlayerDataStateDelete;
                DecayCountdown.Stop();
            }

            void IPropsListener.PropsDidChange()
            {
                var empireNode = Global.EmpireNodeState.Get(Props.entityId);
                SetUpkeep(empireNode?.Upkeep ?? 0);
                SetEnergy(empireNode?.Energy ?? 0);

                SetupDecayCountdown();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var isMember = Props.empireEntityId == State.playerEmpireEntityId;
                var isUnaligned = State.playerEmpireEntityId <= 0;

                var isEmpty = State.energy <= 0;

                var maxSupplies = ParametersDesc.Values.EmpireNodeMaxEnergy;

                var tick = ParametersDesc.Values.BuildingDecayTickMillis * 0.001f;
                var decayRatePerSecond = State.upkeep / tick;
                var decayRatePerDay = Mathf.RoundToInt(decayRatePerSecond * SecondsInADay);
                var timeLeft = State.secondsLeft;
                var drainLabel = BadgeLabel.Create(badge: BasicIcons.Decrease, label: $"-{{0}} per day|~{decayRatePerDay}");

                return DropContainer.Create(
                    content: VStack.Create(
                        className: "p-5",
                        gap: 3,
                        children: new Children
                        {
                            HStack.Create(
                                className: "align-items-center",
                                gap: 3,
                                children: new Children
                                {
                                    Image.Create(className: "", spriteAddress: "GeneratedIcons/Cargo/HexiteCapsule"),
                                    VStack.Create(
                                        className: "flex-grow-1",
                                        gap: 3,
                                        children: new Children
                                        {
                                            H2.Create(
                                                className: isEmpty
                                                    ? "text-red"
                                                    : new ClassName
                                                    {
                                                        "themed",
                                                        "text-azure"
                                                    },
                                                text: isEmpty
                                                    ? "Empty"
                                                    : $"{State.energy}"),
                                            H5.Create(
                                                className: new ClassName
                                                {
                                                    "themed",
                                                    "text-azure--5"
                                                },
                                                text: isEmpty
                                                    ? "Watchtower Unprotected"
                                                    : $"{{0}} Energy Limit|~{maxSupplies}")
                                        }),
                                    VStack.Create(
                                        className: "align-items-end",
                                        gap: 2,
                                        children: new Children
                                        {
                                            SimpleInfo.Create(title: "Watchtower Energy", text: "Empires maintain their influence by supplying energy to this Watchtower. When energy runs out, Watchtower is vulnerable to any Empire taking it over.", side: Info.TooltipSide.Right),
                                            isMember ? SmallButton.Create(action: AddEnergy, label: "Add Energy") : Element.Null
                                        })
                                }),
                            EffortProgressBar.Create(value: State.energy, total: maxSupplies),
                            isEmpty
                                ? BadgeLabel.Create(
                                    badge: BasicIcons.Exclaim,
                                    label: isMember
                                        ? "Add a <style=highlight>Hexite Capsule</style> to avoid losing influence over this Watchtower."
                                        : isUnaligned
                                            ? "Only citizens of empires can add <style=highlight>Hexite Capsules</style> to a Watchtower."
                                            : "Add a <style=highlight>Hexite Capsule</style> to exert influence over this Watchtower.")
                                : HStack.Create(
                                    className: "justify-content-between",
                                    children: new Children
                                    {
                                        UpkeepTooltip.Create(watchtowerEntityId: Props.entityId, content: drainLabel),
                                        decayRatePerDay > 0
                                            ? BadgeLabel.Create(
                                                badge: BasicIcons.Timer,
                                                label: $"{{0}} left|~{TimeFormat.Long(timeLeft)}")
                                            : Element.Null
                                    })
                        }),
                    canDrop: CanDropHexiteCapsule,
                    onDrop: OnDropHexiteCapsule);
            }

            private void AddEnergy()
            {
                // Add energy from cargo pocket first if available
                if (Player.Local.Inventory.GetCargoPockets().First().Contents?.ItemId == HexiteCapsuleId)
                {
                    LocalPlayerAction.ResupplyEmpireNode(Props.entityId, Player.Local.Inventory.EntityId, Player.Local.Inventory.CargoIndex);
                    return;
                }

                // Add energy from surrounding deployables if available
                var nearbyDeployableInventories = InventoryState.GetNearbyDeployableInventories(Player.Local, BuildingState.Get(Props.entityId));
                foreach (var inv in nearbyDeployableInventories)
                {
                    for (int i = 0; i < inv.Pockets.Count; i++)
                    {
                        if (inv.Pockets[i].Contents?.ItemId == HexiteCapsuleId && inv.Pockets[i].Contents.ItemType == ItemType.Cargo)
                        {
                            LocalPlayerAction.ResupplyEmpireNode(Props.entityId, inv.EntityId, i);
                            return;
                        }
                    }
                }
            }

            private void OnEmpireNodeUpdate(Global.EventContext dbEvent, Global.EmpireNodeState oldValue, Global.EmpireNodeState newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }

                SetUpkeep(newValue.Upkeep);
                SetEnergy(newValue.Energy);

                if (newValue.Upkeep != oldValue.Upkeep || newValue.Energy != oldValue.Energy)
                {
                    SetupDecayCountdown();
                }
            }



            private void OnEmpirePlayerDataStateInsert(Global.EventContext dbEvent, Global.EmpirePlayerDataState insertedValue)
            {
                if (insertedValue.EntityId != Player.LocalEntityId)
                {
                    return;
                }

                SetupPlayerEmpireEntityId(insertedValue);
            }

            private void OnEmpirePlayerDataStateUpdate(Global.EventContext dbEvent, Global.EmpirePlayerDataState oldValue, Global.EmpirePlayerDataState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId || oldValue.EmpireEntityId == newValue.EmpireEntityId)
                {
                    return;
                }

                SetupPlayerEmpireEntityId(newValue);
            }

            private void OnEmpirePlayerDataStateDelete(Global.EventContext dbEvent, Global.EmpirePlayerDataState deletedValue)
            {
                if (deletedValue.EntityId != Player.LocalEntityId)
                {
                    return;
                }

                SetupPlayerEmpireEntityId(null);
            }

            private void SetupPlayerEmpireEntityId(Global.EmpirePlayerDataState empirePlayerData) =>
                SetPlayerEmpireEntityId(empirePlayerData?.EmpireEntityId ?? 0);

            private void SetupDecayCountdown()
            {
                // var ticksLeft = State.suppliesCount / (float) State.upkeep;
                // var secondsPerTick = ParametersDescV2.Values.BuildingDecayTickMillis / 1000;
                // var secondsLeft = Mathf.CeilToInt(ticksLeft * secondsPerTick);

                var secondsLeft = (int)(Global.EmpireNodeState.GetEnergyDuration(State.energy, State.upkeep) / 1000);

                DecayCountdown.Stop();
                SetSecondsLeft(secondsLeft);
                DecayCountdown = DoMotion.Tween(GetSecondsLeft, SetSecondsLeft, 0, secondsLeft, Ease.Linear);
            }

            private int GetSecondsLeft() => State.secondsLeft;

            private static bool CanDropHexiteCapsule(UIPocketKey pocket) => pocket.IsCargo && pocket.GetContentsItemId() == HexiteCapsuleId;

            private void OnDropHexiteCapsule(UIPocketKey pocketKey) => LocalPlayerAction.ResupplyEmpireNode(Props.entityId, pocketKey.inventoryEntityId, pocketKey.index);
        }

        [RishValueType]
        public struct EnergyProps
        {
            public ulong entityId;
            public ulong empireEntityId;
        }

        [RishValueType]
        public struct EnergyState
        {
            public ulong playerEmpireEntityId;

            public int energy;
            public int upkeep;

            public int secondsLeft;
        }
    }
}