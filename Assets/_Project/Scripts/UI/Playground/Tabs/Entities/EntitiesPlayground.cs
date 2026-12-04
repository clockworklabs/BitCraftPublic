using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

using Random = UnityEngine.Random;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab EntitiesTab => new Tab { title = "Entities", needsStaticData = true, modalContent = EntitiesPlayground.Create() };

        public partial class EntitiesPlayground : RishElement<NoProps, EntitiesPlaygroundState>
        {
            protected override Element Render()
            {
                return Div.Create(className: "flex-grow-1", children: new Children
                {
                    VStack.Create(gap: 5, children: new Children
                    {
                        ItemsGroup.Create(State),
                        CargosGroup.Create(State),
                        CollectiblesGroup.Create(State),
                        CreaturesGroup.Create(State),
                        BuildingsGroup.Create(State),
                        ResourcesGroup.Create(State),
                    }),
                    Div.Create(className: "flex-grow-1"),
                    HStack.Create(className: "align-items-center", gap: 3, children: new Children
                    {
                        SmallButton.Create(label: "New", context: !State.isNew ? UIContext.HUD : UIContext.Modal,
                            action: ToggleNew),
                        SmallButton.Create(label: "Durability",
                            context: !State.durability.HasValue ? UIContext.HUD : UIContext.Modal,
                            action: ToggleDurability),
                        SmallButton.Create(label: "Broken", context: !State.broken ? UIContext.HUD : UIContext.Modal,
                            action: ToggleBroken),
                        SmallButton.Create(label: "Sufficient",
                            context: (State.badges & EntityBadges.Sufficient) == 0 ? UIContext.HUD : UIContext.Modal,
                            action: ToggleSufficient),
                        SmallButton.Create(label: "Insufficient",
                            context: (State.badges & EntityBadges.Insufficient) == 0 ? UIContext.HUD : UIContext.Modal,
                            action: ToggleInsufficient),
                        SmallButton.Create(label: "Unacquired",
                            context: (State.badges & EntityBadges.Unacquired) == 0 ? UIContext.HUD : UIContext.Modal,
                            action: ToggleUnacquired),
                        SmallButton.Create(label: "Disabled",
                            context: !State.disabled ? UIContext.HUD : UIContext.Modal, action: ToggleDisabled),
                        SmallButton.Create(label: "Selectable",
                            context: !State.selectable ? UIContext.HUD : UIContext.Modal, action: ToggleSelectable),
                    })
                });
            }

            private void ToggleNew() => SetIsNew(!State.isNew);

            private void ToggleDurability() => SetDurability(State.durability.HasValue ? null : 1);

            private void ToggleBroken() => SetBroken(!State.broken);

            private void ToggleSufficient()
            {
                var badges = State.badges;
                badges ^= EntityBadges.Sufficient;
                badges &= ~EntityBadges.Insufficient;
                SetBadges(badges);
            }

            private void ToggleInsufficient()
            {
                var badges = State.badges;
                badges ^= EntityBadges.Insufficient;
                badges &= ~EntityBadges.Sufficient;
                SetBadges(badges);
            }

            private void ToggleUnacquired()
            {
                var badges = State.badges;
                badges ^= EntityBadges.Unacquired;
                SetBadges(badges);
            }

            private void ToggleDisabled() => SetDisabled(!State.disabled);

            private void ToggleSelectable() => SetSelectable(!State.selectable);

            private partial class ItemsGroup : RishElement<EntitiesPlaygroundState>
            {
                protected override Element Render()
                {
                    var elements = new Children
                    {
                        ItemInstance.Create()
                    };
                    foreach (var item in ItemDesc.Enumerator)
                    {
                        if (item == null || string.IsNullOrWhiteSpace(item.GetSpriteAddress()))
                        {
                            continue;
                        }

                        var i = elements.Count - 1;

                        var remainder = i % 9;
                        var quantity = remainder switch
                        {
                            0 => 0,
                            1 => 9,
                            2 => 99,
                            3 => 999,
                            4 => 99999,
                            5 => 999999,
                            6 => 9999999,
                            7 => 99999999,
                            8 => 999999999,
                            _ => throw new ArgumentOutOfRangeException()
                        };
                        elements.Add(quantity == 0
                            ? ItemConcept.Create(
                                id: item.Id,
                                isNew: Props.isNew,
                                badges: (ItemBadges)Props.badges,
                                selectable: false)
                            : ItemInstance.Create(
                                id: item.Id,
                                quantity: quantity,
                                durability: Props.broken ? 0 : Props.durability,
                                isNew: Props.isNew,
                                badges: (ItemBadges)Props.badges,
                                disabled: Props.disabled,
                                selectable: Props.selectable));
                    }

                    return Group.Create(
                        title: "Items",
                        height: 128,
                        elements: elements);
                }
            }


            private partial class CargosGroup : RishElement<EntitiesPlaygroundState>
            {
                protected override Element Render()
                {
                    var elements = new Children { CargoInstance.Create() };
                    foreach (var cargo in CargoDesc.Enumerator)
                    {
                        if (cargo == null || string.IsNullOrWhiteSpace(cargo.IconAssetName))
                        {
                            continue;
                        }

                        var i = elements.Count - 1;

                        var remainder = i % 10;
                        elements.Add(remainder == 0
                            ? CargoConcept.Create(
                                id: cargo.Id,
                                isNew: Props.isNew,
                                badges: (CargoBadges)Props.badges,
                                selectable: false)
                            : CargoInstance.Create(
                                id: cargo.Id,
                                quantity: remainder,
                                isNew: Props.isNew,
                                badges: (CargoBadges)Props.badges,
                                disabled: Props.disabled,
                                selectable: Props.selectable));
                    }

                    return Group.Create(title: "Cargo", height: 128, elements: elements);
                }
            }

            private partial class CollectiblesGroup : RishElement<EntitiesPlaygroundState>
            {
                protected override Element Render()
                {
                    var elements = new Children
                    {
                        CollectibleInstance.Create()
                    };
                    foreach (var collectible in CollectibleDesc.Enumerator)
                    {
                        if (collectible == null || string.IsNullOrWhiteSpace(collectible.IconAssetName))
                        {
                            continue;
                        }

                        var i = elements.Count - 1;

                        var remainder = i % 10;
                        elements.Add(remainder == 0
                            ? CollectibleConcept.Create(
                                id: collectible.Id,
                                isNew: Props.isNew,
                                selectable: false)
                            : CollectibleInstance.Create(
                                id: collectible.Id,
                                quantity: remainder,
                                isNew: Props.isNew,
                                disabled: Props.disabled,
                                selectable: Props.selectable));
                    }

                    return Group.Create(
                        title: "Collectibles",
                        height: 154,
                        elements: elements);
                }
            }

            private partial class CreaturesGroup : RishElement<EntitiesPlaygroundState>
            {
                protected override Element Render()
                {
                    var elements = new Children();
                    /*
                    foreach (var creature in EnemyDesc.Enumerator)
                    {
                        var cargo = CargoDesc.Get(creature.CargoId);
                        if (cargo == null || string.IsNullOrWhiteSpace(cargo.IconAssetName))
                        {
                            continue;
                        }

                        elements.Add(CreatureConcept.Create(
                            id: creature.CargoId,
                            isNew: Props.isNew,
                            selectable: Props.selectable));
                    }
                    */

                    return Group.Create(
                        title: "Creatures",
                        height: 154,
                        elements: elements);
                }
            }

            private partial class BuildingsGroup : RishElement<EntitiesPlaygroundState>
            {
                protected override Element Render()
                {
                    var elements = new Children();
                    foreach (var building in BuildingDesc.Enumerator)
                    {
                        if (building == null || string.IsNullOrWhiteSpace(building.IconAssetName))
                        {
                            continue;
                        }

                        elements.Add(BuildingConcept.Create(
                            id: building.Id,
                            isNew: Props.isNew,
                            selectable: Props.selectable));
                    }

                    return Group.Create(
                        title: "Buildings",
                        height: 154,
                        elements: elements);
                }
            }

            private partial class ResourcesGroup : RishElement<EntitiesPlaygroundState>
            {
                protected override Element Render()
                {
                    var elements = new Children();
                    foreach (var resource in ResourceDesc.Enumerator)
                    {
                        if (resource == null || string.IsNullOrWhiteSpace(resource.IconAssetName))
                        {
                            continue;
                        }

                        elements.Add(ResourceConcept.Create(
                            id: resource.Id,
                            isNew: Props.isNew,
                            selectable: Props.selectable));
                    }

                    return Group.Create(
                        title: "Resources",
                        height: 154,
                        elements: elements);
                }
            }
        }

        [RishValueType]
        public struct EntitiesPlaygroundState
        {
            public bool isNew;
            public int? durability;
            public int? maxDurability;
            public bool broken;
            public EntityBadges badges;
            public bool disabled;
            public bool selectable;
        }
    }
}