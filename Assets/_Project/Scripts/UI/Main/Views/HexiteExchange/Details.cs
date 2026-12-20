using System;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public partial class Details : RishElement<DetailsProps, DetailsState>, IMountingListener, IPropsListener<DetailsProps>
        {
            private float RotationSpeed = 90f;

            private SpringAnimationId<float> PopAnimation { get; set; }
            
            private int PreviewId { get; set; }
            private CharacterPreview Preview { get; set; }

            void IMountingListener.ElementDidMount()
            {
                (PreviewId, Preview) = Previews.GetPreviewForPlayer(Player.LocalEntityId);
            }
            void IMountingListener.ElementWillUnmount()
            {
                Previews.DropInterestForPlayer(PreviewId);
                PopAnimation.Stop();
            }

            void IPropsListener<DetailsProps>.PropsDidChange(DetailsProps? prev)
            {
                if (prev.HasValue && prev.Value.listing.id == Props.listing.id) return;
                
                var premiumItemDesc = Props.listing.type is ListingType.PremiumItem ? SpacetimeService.conn.Db.PremiumItemDesc.Id.Find(Props.listing.id) : null;
                
                SetTag(premiumItemDesc != null ? PremiumItems.GetSection(premiumItemDesc).GetTitle() : "Service");
                SetBundleIds(premiumItemDesc?.CollectibleIds ?? RishList<int>.Null);

                if (State.bundleIds.Count > 0)
                {
                    using(ManagedContext.New())
                    {
                        var selectableIds = new RishList<int>();
                        var selectedIds = new RishList<int>();
                        foreach (var id in State.bundleIds)
                        {
                            var collectibleDesc = CollectibleDesc.Get(id);
                            if (CharacterPreview.CanOverride(collectibleDesc))
                            {
                                selectableIds.Add(id);
                                if (Preview.AddOverride(collectibleDesc, false))
                                {
                                    selectedIds.Add(id);
                                }
                            }
                        }

                        SetSelectableIds(selectableIds);
                        SetSelectedIds(selectedIds);
                    }
                }
                else
                {
                    SetSelectableIds(RishList<int>.Null);
                    SetSelectedIds(RishList<int>.Null);
                }
            }
            void IPropsListener<DetailsProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var quantityPromotion = Props.listing.baseQuantity < Props.listing.quantity;
                var pricePromotion = Props.listing.basePrice > Props.listing.price;

                var showingPreview = State.selectableIds.Count > 0 && State.selectedIds.Count > 0;
                
                return HStack.Create(
                    className: "flex-grow-1",
                    children: new Children
                    {
                        Div.Create(
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "align-items-center"
                            },
                            children: HStack.Create(
                                className: new ClassName
                                {
                                    "hexite-exchange-details-preview",
                                    "flex-grow-1",
                                    "align-items-center",
                                },
                                gap: 3,
                                children: new Children
                                {
                                    showingPreview
                                        ? SmallTile.Create(
                                            downAction: Sappy.StartOrbitingLeft,
                                            upAction: Sappy.StopOrbiting,
                                            icon: BasicIcons.ChevronLeft)
                                        : Element.Null,
                                    Div.Create(
                                        className: new ClassName
                                        {
                                            "flex-grow-1",
                                            "justify-content-center",
                                            "align-items-center",
                                            "align-self-stretch",
                                            showingPreview ? "pointer-none" : null
                                        },
                                        children: new Children
                                        {
                                            Image.Create(
                                                className: new ClassName
                                                {
                                                    "hexite-exchange-details-pattern",
                                                    "position-absolute",
                                                    "themed",
                                                    "tint-white",
                                                    "dm-tint-lavender"
                                                },
                                                spriteAddress: "UI/hexiteexchange-item-details-pattern"),
                                            showingPreview
                                                ? Image.Create(className: "hexite-exchange-details-render", renderTexture: Preview.RenderTexture)
                                                : Lighting.Create(
                                                    ambientColor: new Color(1, 1, 1, Mathf.Lerp(1, 0.65f, State.t)),
                                                    lights: new DirectionalLight
                                                    {
                                                        direction = new Vector3(1.2f, -1f, 1f),
                                                        color = new Color(1f, 1f, 0.95f, State.t * 0.75f)
                                                    },
                                                    content: LookAt.Create(
                                                        maxTiltAngle: 7,
                                                        onAngles: SappyState.SetAngles,
                                                        onPivot: SappyState.SetPivot,
                                                        onHover: Sappy.OnHover,
                                                        content: Div.Create(
                                                            className: new ClassName
                                                            {
                                                                "absolute-fill",
                                                                "justify-content-center",
                                                                "align-items-center"
                                                            },
                                                            children: PerspectiveSprite.Create(
                                                                className: "hexite-exchange-details-image",
                                                                tessellationResolution: 5,
                                                                address: Props.listing.spriteAddress,
                                                                angles: State.angles,
                                                                pivot: State.pivot))))
                                        }),
                                    showingPreview
                                        ? SmallTile.Create(
                                            downAction: Sappy.StartOrbitingRight,
                                            upAction: Sappy.StopOrbiting,
                                            icon: BasicIcons.ChevronRight)
                                        : Element.Null,
                                })),
                        VStack.Create(
                            className: new ClassName
                            {
                                "hexite-exchange-details",
                                "justify-content-center",
                                "py-7"
                            },
                            gap: 5,
                            children: new Children
                            {
                                VStack.Create(
                                    className: "flex-grow-1",
                                    gap: 5,
                                    children: new Children
                                    {
                                        HStack.Create(
                                            gap: 5,
                                            children: new Children
                                            {
                                                quantityPromotion || pricePromotion
                                                    ? PromotionBadge.Create(
                                                        color: quantityPromotion ? PromotionBadge.Color.Green : PromotionBadge.Color.Yellow,
                                                        icon: quantityPromotion ? BasicIcons.Star : BasicIcons.Tag,
                                                        value: quantityPromotion ? $"+{{0}}%|~{Mathf.CeilToInt((Props.listing.quantity / (float)Props.listing.baseQuantity - 1) * 100)}" : $"{{0}}%|~{Mathf.CeilToInt((Props.listing.price / Props.listing.basePrice - 1) * 100)}")
                                                    : Element.Null,
                                                VStack.Create(
                                                    gap: 5,
                                                    children: new Children
                                                    {
                                                        H5.Create(text: State.tag),
                                                        H2.Create(text: Props.listing.name)
                                                    })
                                            }),
                                        Image.Create(
                                            className: new ClassName
                                            {
                                                "hexite-exchange-details-rtl",
                                                "themed",
                                                "tint-wine--10"
                                            },
                                            spriteAddress: "UI/store-detail-rtl"),
                                        P.Create(text: Props.listing.description),
                                        State.bundleIds.Count > 0
                                            ? VStack.Create(
                                                className: "flex-grow-1",
                                                gap: 3,
                                                children: new Children
                                                {
                                                    H5.Create(text: "Bundle includes the following"),
                                                    BundleList.Create(ids: State.bundleIds, selectable: State.selectableIds, selected: State.selectedIds, onSelection: Sappy.Select)
                                                })
                                            : Element.Null
                                    }),
                                VStack.Create(
                                    gap: 5,
                                    children: new Children
                                    {
                                        Square.Create(
                                            className: new ClassName
                                            {
                                                "themed",
                                                "tint-white--05"
                                            },
                                            radius: 2,
                                            children: new Children
                                            {
                                                Square.Create(
                                                    className: new ClassName
                                                    {
                                                        "absolute-fill",
                                                        "themed",
                                                        "tint-gold",
                                                        "dm-tint-sand"
                                                    },
                                                    radius: 2,
                                                    outline: true),
                                                HStack.Create(
                                                    className: new ClassName
                                                    {
                                                        "p-4",
                                                        "justify-content-center"
                                                    },
                                                    gap: 4,
                                                    children: new Children
                                                    {
                                                        // TODO: Original Price,
                                                        pricePromotion
                                                            ? HStack.Create(
                                                                className: new ClassName
                                                                {
                                                                    "themed",
                                                                    "text-wine--50"
                                                                },
                                                                gap: 3,
                                                                children: new Children
                                                                {
                                                                    Icon.Create(size: 3, symbol: BasicIcons.HexiteShard),
                                                                    H4.Create(text: $"{Mathf.CeilToInt(Props.listing.basePrice)}"),
                                                                    Strikethrough.Create(className: new ClassName
                                                                    {
                                                                        "themed",
                                                                        "tint-wine--50"
                                                                    })
                                                                })
                                                            : Element.Null,
                                                        HStack.Create(
                                                            className: new ClassName
                                                            {
                                                                "themed",
                                                                "text-gold",
                                                                "dm-text-sand"
                                                            },
                                                            gap: 3,
                                                            children: new Children
                                                            {
                                                                Icon.Create(size: 3, symbol: BasicIcons.HexiteShard),
                                                                H4.Create(text: $"{Mathf.CeilToInt(Props.listing.price)}"),
                                                            })
                                                    })
                                            }),
                                        // HStack.Create( // TODO
                                        //     children: new Children
                                        //     {
                                        //         LargeButton.Create(className: "flex-basis-50", action: Sappy.OnBuy, label: "Buy"),
                                        //         LargeButton.Create(className: "flex-basis-50", label: "Gift", type: LargeButton.Type.Secondary)
                                        //     }),
                                        LargeButton.Create(action: Sappy.OnBuy, label: "Buy", disabled: Props.shards < Props.listing.price),
                                    })
                            })
                    });
            }

            [SapTarget]
            private void StartOrbitingLeft() => Preview.StartOrbitingLeft(RotationSpeed);
            [SapTarget]
            private void StartOrbitingRight() => Preview.StartOrbitingRight(RotationSpeed);
            [SapTarget]
            private void StopOrbiting() => Preview.StopOrbiting();

            [SapTarget]
            private void OnBuy()
            {
                using (ManagedContext.New())
                {
                    Element content;
                    switch (Props.listing.type)
                    {
                        case ListingType.PremiumItem:
                            content = PremiumItemConfirmationOverlay.Create(listing: Props.listing, confirmAction: Sappy.OnOverlayConfirm, cancelAction: Sappy.HideOverlay);
                            break;
                        case ListingType.PremiumService:
                            var premiumServiceDesc = SpacetimeService.conn.Db.PremiumServiceDesc.Id.Find(Props.listing.id);
                            if (premiumServiceDesc == null)
                            {
                                return;
                            }
                            switch (premiumServiceDesc.ServiceType)
                            {
                                case Spacetime.PremiumServiceType.CharacterRename:
                                    content = CharacterRenameConfirmationOverlay.Create(listing: Props.listing, confirmAction: Sappy.OnOverlayConfirm, cancelAction: Sappy.HideOverlay);
                                    break;
                                default:
                                    return;
                            }
                            break;
                        default:
                            return;
                    }
                    ShowOverlay(new Overlay
                    {
                        borderDetails = RTLDetails.Balanced(),
                        content = content,
                        padding = 5
                    });
                }
            }

            [SapTarget]
            public void Select(int id)
            {
                using(ManagedContext.New())
                {
                    var desc = CollectibleDesc.Get(id);
                    var selectedIds = new RishList<int>();
                    var handled = false;
                    foreach (var otherId in State.selectedIds)
                    {
                        if (otherId == id)
                        {
                            Preview.RemoveOverride(id);
                            handled = true;
                            continue;
                        }
                        
                        var otherDesc = CollectibleDesc.Get(otherId);
                        if (otherDesc.CollectibleType == desc.CollectibleType)
                        {
                            selectedIds.Add(id);
                            Preview.AddOverride(id);
                            handled = true;
                            continue;
                        }
                        
                        selectedIds.Add(otherId);
                    }

                    if (!handled)
                    {
                        selectedIds.Add(id);
                        Preview.AddOverride(id);
                    }
                    
                    SetSelectedIds(selectedIds);
                }
            }

            [SapTarget]
            private void OnHover(bool value) => AnimatePop(value ? 1 : 0);

            private void AnimatePop(float target)
            {
                PopAnimation.GetVelocity(out var initialVelocity);
                PopAnimation.Stop();
                PopAnimation = DoMotion.Spring(Sappy.GetT, SappyState.SetT, target).SetInitialVelocity(initialVelocity);
            }

            [SapTarget]
            private float GetT() => State.t;


            [SapTarget]
            private void OnOverlayConfirm()
            {
                HideOverlay();
                BackAction();
            }
            
            private void ShowOverlay(Overlay overlay)
            {
                var context = GetFirstAncestorOfType<OverlayContext>();
                if(context == null) return;

                HideOverlay(context);
                SetOverlayKey(context.PushOverlay(overlay));
            }

            [SapTarget]
            private void HideOverlay() => HideOverlay(GetFirstAncestorOfType<OverlayContext>());
            private void HideOverlay(OverlayContext context)
            {
                context?.RemoveOverlay(State.overlayKey);
                SetOverlayKey(0);
            }
        }

        [RishValueType]
        public struct DetailsProps
        {
            public uint shards; // TODO
            public ListingInfo listing;

            public Action backAction;
        }

        [RishValueType]
        public struct DetailsState
        {
            public RishString tag;
            public RishList<int> bundleIds;
            public RishList<int> selectableIds;
            public RishList<int> selectedIds;

            public float t;
            public Vector2 angles;
            public Vector2 pivot;
            
            [IgnoreComparison]
            public ulong overlayKey;
        }
    }
}