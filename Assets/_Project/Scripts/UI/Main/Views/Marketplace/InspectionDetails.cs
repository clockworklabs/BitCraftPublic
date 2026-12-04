using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceModal
    {
        public partial class InspectionDetails : RishElement<ListingDetailsProps, ListingDetailsState>, IPropsListener<ListingDetailsProps>
        {
            void IPropsListener<ListingDetailsProps>.PropsDidChange(ListingDetailsProps? prev)
            {
                if (prev.HasValue)
                {
                    var prevValue = prev.Value;
                    if (prevValue.itemId == Props.itemId && prevValue.itemType == Props.itemType) return;
                }

                SetupInfo();
            }
            void IPropsListener<ListingDetailsProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var rtl = Image.Create(
                    className: new ClassName
                    {
                        "marketplace-rtl",
                        "themed",
                        "tint-sand--50"
                    },
                    spriteAddress: "UI/marketplace-details-divider");

                Children quantity;
                if (Props.quantity.Count <= 1)
                {
                    quantity = Props.quantity;
                }
                else
                {
                    var width = Length.Percent(100f / Props.quantity.Count(e => e.IsValid));
                    quantity = new Children();
                    foreach (var element in Props.quantity)
                    {
                        if (!element.IsValid) continue;
                        quantity.Add(Div.Create(
                            className: "flex-grow-1",
                            style: new Style
                            {
                                flexBasis = width
                            },
                            children: element));
                    }
                }

                return ComplexContainer.Create(
                    content: VStack.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "m-5"
                        },
                        gap: 5,
                        children: new Children
                        {
                            State.info,
                            rtl,
                            HStack.Create(gap: 2, children: quantity),
                            rtl,
                            HStack.Create(gap: 1, children: Props.buttons),
                            Props.extraElement
                        }));
            }

            private void SetupInfo()
            {
                using (ManagedContext.New())
                {
                    string name, tag, description;
                    Element frame;
                    Tier tier;
                    Rarity rarity;
                    switch (Props.itemType)
                    {
                        case ItemType.Item:
                            var item = ItemDesc.Get(Props.itemId);
                            name = item.Name;
                            tag = item.Tag;
                            description = item.Description;
                            frame = ItemConcept.Create(id: Props.itemId);
                            tier = item.Tier;
                            rarity = item.Rarity;
                            break;
                        case ItemType.Cargo:
                            var cargo = CargoDesc.Get(Props.itemId);
                            name = cargo.Name;
                            tag = cargo.Tag;
                            description = cargo.Description;
                            frame = CargoConcept.Create(id: Props.itemId);
                            tier = cargo.Tier;
                            rarity = cargo.Rarity;
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }

                    SetInfo(VStack.Create(
                        className: new ClassName { "flex-grow-1", "align-items-center", "text-center" },
                        gap: 3,
                        children: new Children
                        {
                            H5.Create(className: $"text-{tier}", text: TierFormat.LongName(tier)),
                            frame,
                            H3.Create(text: name),
                            H6.Create(className: $"text-{rarity}", text: RarityFormat.Default(rarity)),
                            P.Create(className: "alpha-60", text: tag.Replace("/", " / ")),
                            P.Create(text: description)
                        }));
                }
            }
        }

        [RishValueType]
        public struct ListingDetailsProps
        {
            public int itemId;
            public ItemType itemType;
            public Children quantity;
            public Element extraElement;
            public Children buttons;
        }

        [RishValueType]
        public struct ListingDetailsState
        {
            public Element info;
        }
    }
}