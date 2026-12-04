using System;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        public partial class ConvertItemsTimedAction : RishElement<ConvertItemsTimedActionProps, ConvertItemsTimedActionState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => TimedAction.Create(
                name: State.name,
                action: "Converting",
                iconSpriteAddress: State.iconSpriteAddress,
                iconSize: IconSize.Square,
                startTimeMs: Props.startTimeMs,
                duration: Props.duration,
                toolType: State.toolType);

            private void Setup()
            {
                string name, iconSpriteAddress;
                int toolType;
                Tier tier;
                if (ItemConversionRecipeDesc.TryGet(Props.recipeId, out var itemConversionRecipe))
                {
                    toolType = itemConversionRecipe.RequiredEquipmentId;

                    var input = itemConversionRecipe.InputItems.Count == 1 ? itemConversionRecipe.InputItems[0] : null;
                    var output = itemConversionRecipe.OutputItem;

                    ItemDesc item = null;
                    CargoDesc cargo = null;
                    if (output != null)
                    {
                        switch (output.ItemType)
                        {
                            case ItemType.Item:
                                // TODO: If output is an item list, then don't show
                                if (ItemDesc.TryGet(output.ItemId, out item))
                                {
                                    if (item.ItemListId > 0)
                                    {
                                        item = null;
                                    }
                                }
                                else
                                {
                                    throw new UnityException("Item not found");
                                }

                                break;
                            case ItemType.Cargo:
                                if (!CargoDesc.TryGet(output.ItemId, out cargo))
                                {
                                    throw new UnityException("Cargo not found");
                                }

                                break;
                            default:
                                throw new ArgumentOutOfRangeException();
                        }
                    }

                    if (item == null && cargo == null && input != null)
                    {
                        switch (input.ItemType)
                        {
                            case ItemType.Item:
                                if (ItemDesc.TryGet(input.ItemId, out item))
                                {
                                    if (item.ItemListId > 0)
                                    {
                                        item = null;
                                    }
                                }
                                else
                                {
                                    throw new UnityException("Item not found");
                                }

                                break;
                            case ItemType.Cargo:
                                if (!CargoDesc.TryGet(input.ItemId, out cargo))
                                {
                                    throw new UnityException("Cargo not found");
                                }

                                break;
                            default:
                                throw new ArgumentOutOfRangeException();
                        }
                    }

                    if (item != null)
                    {
                        name = item.Name;
                        iconSpriteAddress = item.GetSpriteAddress();
                        tier = item.Tier;
                    }
                    else if (cargo != null)
                    {
                        name = cargo.Name;
                        iconSpriteAddress = cargo.IconAssetName;
                        tier = cargo.Tier;
                    }
                    else
                    {
                        name = null;
                        iconSpriteAddress = null;
                        tier = default;
                    }
                }
                else
                {
                    throw new UnityException("Item Conversion Recipe not found");
                }

                SetName(name);
                SetIconSpriteAddress(iconSpriteAddress);
                SetTier(tier);
                SetToolType(toolType);
            }
        }

        [RishValueType]
        public struct ConvertItemsTimedActionProps
        {
            public int recipeId;
            public long startTimeMs;
            public float duration;
        }

        [RishValueType]
        public struct ConvertItemsTimedActionState
        {
            public RishString name;
            public Tier tier;
            public RishString iconSpriteAddress;
            public int toolType;
        }
    }
}