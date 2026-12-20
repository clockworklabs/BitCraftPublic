using System;
using System.Collections.Generic;
using System.Globalization;
using Motion;
using RishUI;
using RishUI.Events;
using RishUI.MemoryManagement;
using Roots;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public partial class ListingTile : RishElement<ListingTileProps, ListingTileState>, IMountingListener/*, IPropsListener*/
        {
            private SpringAnimationId<float> PopAnimation { get; set; }

            private List<VisualElement> VisualAncestors { get; } = new();
            private VisualElement ScreenContainer => VisualAncestors.Count > 0 ? VisualAncestors[^1] : null;

            public ListingTile()
            {
                RegisterCallback<VisualChangeEvent>(OnVisualChange);
            }

            void IMountingListener.ElementDidMount()
            {
                var ancestor = GetFirstAncestorOfType<VisualElement>();
                do
                {
                    ancestor.RegisterCallback(Sappy.OnVisualChange.Callback);
                    VisualAncestors.Add(ancestor);
                    ancestor = ancestor.parent;
                } while (!ancestor.ClassListContains("hexite-exchange-screen"));
            }
            void IMountingListener.ElementWillUnmount()
            {
                foreach (var ancestor in VisualAncestors)
                {
                    ancestor.UnregisterCallback(Sappy.OnVisualChange.Callback);
                }
                VisualAncestors.Clear();
                PopAnimation.Stop();
            }

            // void IPropsListener.PropsDidChange()
            // {
            //     var random = new Random(Props.info.id);
            //     using (ManagedContext.New())
            //     {
            //         var vertexColors = new RishList<Color>();
            //         for(var i = 0; i < 16; i++) 
            //         {
            //             vertexColors.Add(new Color32((byte)random.Next(0, 192), (byte)random.Next(0, 192), (byte)random.Next(0, 192), 0) + new Color(0.25f, 0.25f, 0.25f, 1));
            //         }
            //         SetVertexColors(vertexColors);
            //     }
            // }
            // void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (!State.visible)
                {
                    return Div.Create(attributes: Props.attributes + "hexite-exchange-listing");
                }

                var priceInShards = Props.info.type is not ListingType.HexiteShards;

                var maxTiltAngle = Mathf.Lerp(4, 1.5f, Mathf.Clamp01(Mathf.InverseLerp(624, 1200, State.width)));

                var rarity = Props.rarity ?? Props.info.price switch
                {
                    >= 20000 => Rarity.Mythic(),
                    >= 5000 => Rarity.Legendary(),
                    >= 2000 => Rarity.Epic(),
                    >= 1500 => Rarity.Rare(),
                    >= 1000 => Rarity.Uncommon(),
                    _ => Rarity.Common(),
                };

                var quantityPromotion = Props.info.baseQuantity < Props.info.quantity;
                var pricePromotion = Props.info.basePrice > Props.info.price;

                var promotionBadge = quantityPromotion || pricePromotion
                    ? PromotionBadge.Create(
                        className: new ClassName { "position-absolute", "ml-3" },
                        color: quantityPromotion ? PromotionBadge.Color.Green : PromotionBadge.Color.Yellow,
                        icon: quantityPromotion ? BasicIcons.Star : BasicIcons.Tag,
                        value: quantityPromotion
                            ? $"+{{0}}%|~{Props.info.BonusPercentage}"
                            : $"{{0}}%|~{Mathf.CeilToInt((Props.info.price / Props.info.basePrice - 1) * 100)}")
                    : Element.Null;

                return Lighting.Create(  // TODO: Should we show quantity somewhere?
                    ambientColor: new Color(1, 1, 1, Mathf.Lerp(1, 0.65f, State.t)),
                    lights: new DirectionalLight
                    {
                        direction = new Vector3(1.2f, -1f, 1f),
                        color = new Color(1f, 1f, 0.95f, State.t * 0.75f)
                    },
                    content: LookAt.Create(
                        maxTiltAngle: maxTiltAngle,
                        onAngles: SappyState.SetAngles,
                        onPivot: Sappy.SetPivot,
                        onHover: Sappy.OnHover,
                        content: InteractableComplexContainer.Create(
                            attributes: Props.attributes + "hexite-exchange-listing",
                            borderDetails: 2,
                            disabled: Props.isDisabled,
                            action: Sappy.DoAction,
                            contentBehindBorder: Div.Create(
                                className: "absolute-fill",
                                children: new Children
                                {
                                    Sprite.Create(
                                        className: new ClassName
                                        {
                                            "hexite-exchange-prestige-pattern",
                                            "position-absolute",
                                            $"tint-{rarity}"
                                        },
                                        style: new Style
                                        {
                                            opacity = Mathf.Lerp(0.5f, 1f, State.t)
                                        },
                                        address: "UI/store-tile-prestige-pattern"),
                                    VStack.Create(
                                        className: new ClassName
                                        {
                                            "absolute-fill",
                                            "align-items-end",
                                            "text-right",
                                            "justify-content-end",
                                            "p-5",
                                            "pointer-ignore"
                                        },
                                        gap: 3,
                                        children: new Children
                                        {
                                            Props.info.quantity > 1
                                                ? new Children
                                                {
                                                    quantityPromotion && Props.info.type is not ListingType.HexiteShards
                                                        ? Div.Create(
                                                            children: new Children
                                                            {
                                                                H3.Create(className: "alpha-30", text: $"{Props.info.baseQuantity}"),
                                                                Strikethrough.Create(className: "tint-azure--50")
                                                            })
                                                        : Element.Null,
                                                    H3.Create(text: $"{Props.info.quantity}")
                                                }
                                                : Element.Null,
                                            H4.Create(text: Props.info.name, zPosition: State.t * -30),
                                            Sprite.Create(
                                                className: new ClassName
                                                {
                                                    "hexite-exchange-tile-small-rtl",
                                                    "themed",
                                                    "tint-wine--10",
                                                    "mr-n5"
                                                },
                                                address: "UI/store-tile-small-rtl"),
                                            pricePromotion
                                                ? CreatePrice(Props.info.basePrice, priceInShards, true)
                                                : Element.Null,
                                            Square.Create(
                                                className: new ClassName
                                                {
                                                    "test",
                                                    "p-3",
                                                    "themed",
                                                    "tint-white--20",
                                                    "dm-tint-white--20",
                                                    "text-gold",
                                                    "dm-text-sand",
                                                },
                                                radius: 1,
                                                unaffectedByLighting: true,
                                                children: CreatePrice(Props.info.price, priceInShards, false))
                                        })
                                }),
                            content: Div.Create(
                                className: "absolute-fill",
                                children: new Children
                                {
                                    promotionBadge,
                                    // State.t > 0 ? promotionBadge : Element.Null, // TODO: Revisit this idea
                                    // TODO: Leaving Badge? Do we have this information?
                                    Div.Create(
                                        className: new ClassName
                                        {
                                            "hexite-exchange-listing-img-container",
                                            "flex-grow-1",
                                            "pt-2",
                                            "px-2"
                                        },
                                        children: Div.Create(
                                            className: new ClassName
                                            {
                                                "flex-grow-1",
                                                "align-items-center",
                                                "justify-content-center",
                                            },
                                            children: new Children
                                            {
                                                State.t > 0
                                                    ? PerspectiveSprite.Create(
                                                        key: 2,
                                                        className: new ClassName {
                                                            "position-absolute",
                                                            "tint-wine"
                                                        },
                                                        unaffectedByLighting: true,
                                                        style: new Style { opacity = State.t * 0.35f },
                                                        angles: State.angles * State.t * (Props.info.type is ListingType.HexiteShards ? 2f : 1.2f),
                                                        address: $"{Props.info.spriteAddress}-drop-shadow",
                                                        scaleMode: ScaleMode.ScaleToFit,
                                                        pivot: State.pivot)
                                                    : Element.Null,
                                                PerspectiveSprite.Create(
                                                    key: 1,
                                                    className: "position-absolute",
                                                    angles: State.angles * State.t * (Props.info.type is ListingType.HexiteShards ? 3.5f : 1.5f),
                                                    address: Props.info.spriteAddress, // TODO: How do we differentiate hexite shards?
                                                    // vertexColors: State.vertexColors, // TODO?
                                                    shineAddress: $"{Props.info.spriteAddress}-shine",
                                                    shadowAddress: $"{Props.info.spriteAddress}-shadow",
                                                    scaleMode: ScaleMode.ScaleToFit,
                                                    pivot: State.pivot,
                                                    zPosition: State.t * (Props.info.type is ListingType.HexiteShards ? -160 : -90))
                                            })),
                                    // State.t > 0 ? Element.Null : promotionBadge // TODO: Revisit this idea
                                }))));
            }

            [RequiresManagedContext]
            private static Element CreatePrice(float price, bool priceInShards, bool strikethrough) => HStack.Create(
                className: new ClassName
                {
                    "themed",
                    strikethrough
                        ? "text-wine--50"
                        : new ClassName
                        {
                            "text-gold",
                            "dm-text-sand"
                        }
                },
                gap: 2,
                children: new Children
                {
                    priceInShards
                        ? Icon.Create(size: 3, symbol: BasicIcons.HexiteShard)
                        : Element.Null,
                    H4.Create(text: priceInShards
                        ? price.ToString(CultureInfo.InvariantCulture)
                        : $"{{0}} USD|~{price:F2}"),
                    strikethrough
                        ? Strikethrough.Create(
                            className: new ClassName
                            {
                                "themed",
                                "tint-wine--50"
                            })
                        : Element.Null,
                });

            [SapTarget]
            private void DoAction() => Action(Props.info);

            [SapTarget]
            private void OnHover(bool value) => AnimatePop(value ? 1 : 0);

            [SapTarget]
            // This is needed because, for some reason, the listings' pivot in the Premium Items screen change pivot, basically, every frame
            private void SetPivot(Vector2 value)
            {
                var deltaSq = State.pivot.HasValue ? Vector2.SqrMagnitude(value - State.pivot.Value) : float.MaxValue;
                if (State.t <= 0 && deltaSq < 10000) return;
                SetPivot((Vector2?)value);
            }

            private void AnimatePop(float target)
            {
                PopAnimation.GetVelocity(out var initialVelocity);
                PopAnimation.Stop();
                PopAnimation = DoMotion.Spring(Sappy.GetT, SappyState.SetT, target).SetInitialVelocity(initialVelocity);
            }

            [SapTarget]
            private float GetT() => State.t;

            [SapTarget(typeof(EventCallback<VisualChangeEvent>))]
            private void OnVisualChange(VisualChangeEvent evt)
            {
                if (ScreenContainer == null) return;
                var layout = WorldLayout;
                SetWidth(layout.width);
                var rectInScreenCoordinates = ScreenContainer.WorldToLocal(WorldLayout);
                var yMin = rectInScreenCoordinates.yMin;
                var yMax = rectInScreenCoordinates.yMax;
                SetVisible(yMax > 0 && yMin < ScreenContainer.contentRect.height);
            }
        }

        [RishValueType]
        public struct ListingTileProps
        {
            [Expand]
            public VisualAttributes attributes;

            public bool isDisabled;
            public ListingInfo info;

            public Rarity? rarity;

            public Action<ListingInfo> action;
        }

        [RishValueType]
        public struct ListingTileState
        {
            public bool visible;
            public float t;
            public Vector2 angles;
            public Vector2? pivot;
            // public RishList<Color> vertexColors;
            public float width;
        }
    }
}