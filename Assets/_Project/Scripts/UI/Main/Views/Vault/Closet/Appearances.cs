using System.Collections.Generic;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        private partial class Appearances : RishElement<AppearancesProps, AppearancesState>, IMountingListener, IPropsListener
        {
            public static readonly List<CollectibleType> FilterableTypes = new()
            {
                CollectibleType.BodyColor,
                CollectibleType.Mask,
                CollectibleType.MaskPattern,
                CollectibleType.Hair,
                CollectibleType.HairColor,
                CollectibleType.FacialHair,
                CollectibleType.FaceAccessory,
                CollectibleType.ClothesHead,
                CollectibleType.ClothesCape,
                CollectibleType.ClothesTorso,
                CollectibleType.ClothesBelt,
                CollectibleType.ClothesLegs,
                CollectibleType.ClothesArms,
                CollectibleType.ClothesFeet,
                CollectibleType.DeployableAppearanceOverride,
                CollectibleType.Title,
                CollectibleType.Crown,
            };

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.VaultState.OnUpdate += VaultState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.VaultState.OnUpdate -= VaultState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                LoadAppearances();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => Props.filterType.HasValue && Props.filterType.Value == CollectibleType.Title
                ? TitlesList.Create(titles: State.appearances)
                : CollectiblesGrid.Create(
                    key: Props.filterType.HasValue
                        ? (ulong)Props.filterType.Value
                        : 0,
                    collectibles: State.appearances);

            private void LoadAppearances()
            {
                using (ManagedContext.New())
                {
                    var appearances = new RishList<CollectibleInfo>();

                    for (var i = 0; i < Player.Local.Vault.Collectibles.Count; i++)
                    {
                        var collectible = Player.Local.Vault.Collectibles[i];
                        var collectibleDesc = CollectibleDesc.Get(collectible.Id);

                        if (!FilterableTypes.Contains(collectibleDesc.CollectibleType))
                        {
                            continue;
                        }

                        if (Props.filterType.HasValue && collectibleDesc.CollectibleType != Props.filterType.Value)
                        {
                            continue;
                        }

                        if (!LocalizedSearch.Matches(collectibleDesc.Name, Props.searchText))
                        {
                            continue;
                        }

                        appearances.Add(new CollectibleInfo
                        {
                            index = i,
                            id = collectible.Id,
                            isActivated = collectible.Activated,
                            quantity = collectible.Count
                        });
                    }

                    if (Props.sortType is SortType.Alphabetical or SortType.Rarity)
                    {
                        appearances.Sort(Props.sortType.Value);
                    }
                    else
                    {
                        appearances.Sort((left, right) =>
                        {
                            var leftDesc = CollectibleDesc.Get(left.id);
                            var rightDesc = CollectibleDesc.Get(right.id);
                            var typeComparison = leftDesc.CollectibleType.CompareTo(rightDesc.CollectibleType);
                            if (typeComparison != 0) return typeComparison;

                            var rarityComparison = leftDesc.CollectibleRarity.CompareTo(rightDesc.CollectibleRarity);
                            return rarityComparison != 0
                                ? rarityComparison
                                : string.Compare(leftDesc.Name, rightDesc.Name, System.StringComparison.Ordinal);
                        });
                    }

                    SetAppearances(appearances);
                }
            }

            private void VaultState_OnUpdate(EventContext dbEvent, VaultState oldValue, VaultState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId)
                {
                    return;
                }

                LoadAppearances();
            }
        }

        [RishValueType]
        public struct AppearancesProps
        {
            public RishString searchText;
            public SortType? sortType;
            public CollectibleType? filterType;
        }

        [RishValueType]
        public struct AppearancesState
        {
            public RishList<CollectibleInfo> appearances;
        }
    }
}