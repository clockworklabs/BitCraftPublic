using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public partial class PremiumItems : RishElement<PremiumItemsProps, PremiumItemsState>, IMountingListener
        {
            private const int FeaturedCount = 2;
            
            private static readonly PremiumItemDesc[] AllPremiumItems = SpacetimeService.conn.Db.PremiumItemDesc.Iter().Where(x => x.IsEnabled).OrderByDescending(x => x.SortingPriority).ThenBy(x => x.Name).ToArray();
            private static readonly HashSet<int> FeaturedIds;
            private static readonly PremiumItemDesc[] FeaturedItems;
            private static readonly HashSet<int> BundlesIds;
            private static readonly PremiumItemDesc[] BundlesItems;
            private static readonly HashSet<int> ClothingIds;
            private static readonly PremiumItemDesc[] ClothingItems;
            private static readonly HashSet<int> PetsIds;
            private static readonly PremiumItemDesc[] PetsItems;
            private static readonly HashSet<int> DecorIds;
            private static readonly PremiumItemDesc[] DecorItems;
            private static readonly HashSet<int> EmotesIds;
            private static readonly PremiumItemDesc[] EmotesItems;
            private static readonly HashSet<int> OtherIds;
            private static readonly PremiumItemDesc[] OtherItems;

            static PremiumItems()
            {
                FeaturedIds = new HashSet<int>();
                FeaturedItems = new PremiumItemDesc[FeaturedCount];
                if (AllPremiumItems.Length > FeaturedCount)
                {
                    for (var i = 0; i < FeaturedCount; i++)
                    {
                        var desc = AllPremiumItems[i];
                        FeaturedIds.Add(desc.Id);
                        FeaturedItems[i] = desc;
                    }
                }

                BundlesIds = new HashSet<int>();
                BundlesItems = AllPremiumItems
                    .Where(x =>
                        x.CollectibleIds.Count > 1 &&
                        x.Name.Contains("bundle", StringComparison.OrdinalIgnoreCase))
                    // .OrderBy(x => !x.Name.Contains("bundle", StringComparison.OrdinalIgnoreCase))
                    .ToArray();
                foreach (var desc in BundlesItems)
                {
                    BundlesIds.Add(desc.Id);
                }

                ClothingIds = new HashSet<int>();
                ClothingItems = AllPremiumItems.Where(x => x.CollectibleIds.All(y =>
                    CollectibleDesc.TryGet(y, out var collectibleDesc) &&
                    collectibleDesc.CollectibleType is CollectibleType.ClothesHead or CollectibleType.ClothesBelt
                        or CollectibleType.FaceAccessory
                        or CollectibleType.FacialHair
                        or CollectibleType.ClothesTorso or CollectibleType.ClothesLegs
                        or CollectibleType.ClothesFeet or CollectibleType.ClothesCape
                        or CollectibleType.ClothesArms)).ToArray();
                foreach (var desc in ClothingItems)
                {
                    ClothingIds.Add(desc.Id);
                }

                PetsIds = new HashSet<int>();
                PetsItems = AllPremiumItems.Where(x => x.CollectibleIds.All(y =>
                    CollectibleDesc.TryGet(y, out var collectibleDesc) &&
                    collectibleDesc.CollectibleType is CollectibleType.Pet)).ToArray();
                foreach (var desc in PetsItems)
                {
                    PetsIds.Add(desc.Id);
                }

                DecorIds = new HashSet<int>();
                DecorItems = AllPremiumItems.Where(x => x.CollectibleIds.All(y =>
                    CollectibleDesc.TryGet(y, out var collectibleDesc) &&
                    collectibleDesc.CollectibleType is CollectibleType.PremiumItem)).ToArray();
                foreach (var desc in DecorItems)
                {
                    DecorIds.Add(desc.Id);
                }

                EmotesIds = new HashSet<int>();
                EmotesItems = AllPremiumItems.Where(x => x.CollectibleIds.All(y =>
                    CollectibleDesc.TryGet(y, out var collectibleDesc) &&
                    collectibleDesc.CollectibleType is CollectibleType.Emote)).ToArray();
                foreach (var desc in EmotesItems)
                {
                    EmotesIds.Add(desc.Id);
                }

                OtherIds = new HashSet<int>();
                OtherItems = AllPremiumItems.Where(x =>
                    !BundlesIds.Contains(x.Id) &&
                    !ClothingIds.Contains(x.Id) &&
                    !PetsIds.Contains(x.Id) &&
                    !DecorIds.Contains(x.Id) &&
                    !EmotesIds.Contains(x.Id)).ToArray();
                foreach (var desc in OtherItems)
                {
                    OtherIds.Add(desc.Id);
                }
            }

            void IMountingListener.ElementDidMount()
            {
                using (ManagedContext.New())
                {
                    var groups = new RishList<ListingsGroup>();

                    if (FeaturedItems.Length > 0)
                    {
                        var size = Length.Percent(100f / FeaturedItems.Length);
                        var listings = new RishList<ListingInfo>();
                        foreach (var entry in FeaturedItems)
                        {
                            listings.Add(entry);
                        }
                        groups.Add(new ListingsGroup
                        {
                            section = PremiumItemsSection.Featured,
                            listings = listings,
                            listingsSize = size
                        });
                    }


                    if (BundlesItems.Length > 0)
                    {
                        var listings = new RishList<ListingInfo>();
                        foreach (var entry in BundlesItems)
                        {
                            listings.Add(entry);
                        }
                        groups.Add(new ListingsGroup
                        {
                            section = PremiumItemsSection.Bundles,
                            listings = listings,
                            listingsSize = 624
                        });
                    }

                    if (ClothingItems.Length > 0)
                    {
                        var clothingListings = new RishList<ListingInfo>();
                        foreach (var entry in ClothingItems)
                        {
                            clothingListings.Add(entry);
                        }
                        groups.Add(new ListingsGroup
                        {
                            section = PremiumItemsSection.Clothing,
                            listings = clothingListings,
                            listingsSize = 624
                        });
                    }

                    if (PetsItems.Length > 0)
                    {
                        var listings = new RishList<ListingInfo>();
                        foreach (var entry in PetsItems)
                        {
                            listings.Add(entry);
                        }
                        groups.Add(new ListingsGroup
                        {
                            section = PremiumItemsSection.Pets,
                            listings = listings,
                            listingsSize = 624
                        });
                    }

                    if (DecorItems.Length > 0)
                    {
                        var listings = new RishList<ListingInfo>();
                        foreach (var entry in DecorItems)
                        {
                            listings.Add(entry);
                        }
                        groups.Add(new ListingsGroup
                        {
                            section = PremiumItemsSection.Decor,
                            listings = listings,
                            listingsSize = 624
                        });
                    }

                    if (EmotesItems.Length > 0)
                    {
                        var listings = new RishList<ListingInfo>();
                        foreach (var entry in EmotesItems)
                        {
                            listings.Add(entry);
                        }
                        groups.Add(new ListingsGroup
                        {
                            section = PremiumItemsSection.Emotes,
                            listings = listings,
                            listingsSize = 624
                        });
                    }

                    if (OtherItems.Length > 0)
                    {
                        var listings = new RishList<ListingInfo>();
                        foreach (var entry in OtherItems)
                        {
                            listings.Add(entry);
                        }
                        groups.Add(new ListingsGroup
                        {
                            section = PremiumItemsSection.Other,
                            listings = listings,
                            listingsSize = 624
                        });
                    }

                    SetGroups(groups);
                }
            }
            void IMountingListener.ElementWillUnmount() { }

            protected override Element Render() => Screen.Create(
                tab: Tab.PremiumItems,
                extraHeader: ComplexContainer.Create(
                    borderDetails: RTLDetails.VerySimple(),
                    content: HStack.Create(
                        className: "m-3",
                        gap: 2,
                        children: new Children
                        {
                            BundlesIds.Count > 0 ? PremiumItemsSectionButton.Create(section: PremiumItemsSection.Bundles, selected: State.filter, action: Sappy.SetFilter) : Element.Null,
                            ClothingIds.Count > 0 ? PremiumItemsSectionButton.Create(section: PremiumItemsSection.Clothing, selected: State.filter, action: Sappy.SetFilter) : Element.Null,
                            PetsIds.Count > 0 ? PremiumItemsSectionButton.Create(section: PremiumItemsSection.Pets, selected: State.filter, action: Sappy.SetFilter) : Element.Null,
                            DecorIds.Count > 0 ? PremiumItemsSectionButton.Create(section: PremiumItemsSection.Decor, selected: State.filter, action: Sappy.SetFilter) : Element.Null,
                            EmotesIds.Count > 0 ? PremiumItemsSectionButton.Create(section: PremiumItemsSection.Emotes, selected: State.filter, action: Sappy.SetFilter) : Element.Null,
                            OtherIds.Count > 0 ? PremiumItemsSectionButton.Create(section: PremiumItemsSection.Other, selected: State.filter, action: Sappy.SetFilter) : Element.Null,
                        })),
                shards: Props.shards,
                content: PremiumItemsContent.Create(groups: State.groups, filter: State.filter, selectionAction: SappyProps.SelectionAction));

            [SapTarget]
            private void SetFilter(PremiumItemsSection value) => SetFilter(State.filter.HasValue && State.filter.Value == value ? null : value);

            public static bool IsFeatured(int id) => FeaturedIds.Contains(id);
            public static bool IsFeatured(PremiumItemDesc desc) => IsFeatured(desc.Id);
            public static bool IsBundle(int id) => BundlesIds.Contains(id);
            public static bool IsBundle(PremiumItemDesc desc) => IsBundle(desc.Id);
            public static bool IsClothing(int id) => ClothingIds.Contains(id);
            public static bool IsClothing(PremiumItemDesc desc) => IsClothing(desc.Id);
            public static bool IsPet(int id) => PetsIds.Contains(id);
            public static bool IsPet(PremiumItemDesc desc) => IsPet(desc.Id);
            public static bool IsDecor(int id) => DecorIds.Contains(id);
            public static bool IsDecor(PremiumItemDesc desc) => IsDecor(desc.Id);
            public static bool IsEmote(int id) => EmotesIds.Contains(id);
            public static bool IsEmote(PremiumItemDesc desc) => IsEmote(desc.Id);
            public static bool IsOther(int id) => OtherIds.Contains(id);
            public static bool IsOther(PremiumItemDesc desc) => IsOther(desc.Id);

            public static PremiumItemsSection GetSection(int id)
            {
                if (IsBundle(id)) return PremiumItemsSection.Bundles;
                if (IsClothing(id)) return PremiumItemsSection.Clothing;
                if (IsPet(id)) return PremiumItemsSection.Pets;
                if (IsDecor(id)) return PremiumItemsSection.Decor;
                if (IsEmote(id)) return PremiumItemsSection.Emotes;

                return PremiumItemsSection.Other;
            }
            public static PremiumItemsSection GetSection(PremiumItemDesc desc) => GetSection(desc.Id);
        }

        [RishValueType]
        public struct PremiumItemsProps
        {
            public uint shards;
            public Action<ListingInfo> selectionAction;
        }

        [RishValueType]
        public struct ListingsGroup
        {
            public PremiumItemsSection section;
            public RishList<ListingInfo> listings;
            public Length listingsSize;
        }

        [RishValueType]
        public struct PremiumItemsState
        {
            public RishList<ListingsGroup> groups;
            public PremiumItemsSection? filter;
        }
    }
}