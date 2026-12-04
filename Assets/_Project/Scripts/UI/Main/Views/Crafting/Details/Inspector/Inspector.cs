using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class Details
        {
            public partial class Inspector : RishElement<CraftingInspectorProps>
            {
                protected override Element Render()
                {
                    if (!CraftingRecipeDesc.TryGet(Props.recipeId, out var recipe))
                    {
                        return Element.Null;
                    }

                    var output = recipe.CraftedItemStacks?[0];
                    if (output is not { ItemId: > 0 })
                    {
                        return Element.Null;
                    }

                    Element frame;
                    string name;
                    if (output.ItemType == ItemType.Item)
                    {
                        frame = ItemConcept.Create(id: output.ItemId);
                        name = ItemDesc.Get(output.ItemId).Name;
                    }
                    else
                    {
                        frame = CargoConcept.Create(id: output.ItemId);
                        name = CargoDesc.Get(output.ItemId).Name;
                    }

                    frame = Div.Create(className: "align-items-center", children: frame);

                    var title = H4.Create(className: new ClassName
                    {
                        "text-middle-center",
                        "flex-grow-1"
                    }, text: name);

                    return VStack.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "align-self-stretch"
                        },
                        gap: 5,
                        children: new Children
                        {
                            frame,
                            title,
                            Requirements.Create(
                                recipeId: Props.recipeId,
                                multiplier: Props.multiplier,
                                existingProgress: Props.existingProgress,
                                skillRequirements: Props.skillRequirements,
                                toolRequirements: Props.toolRequirements,
                                extraRequirements: Props.extraRequirements,
                                materialsSufficed: Props.materialsSufficed,
                                materialsFromDeployable: Props.materialsFromDeployable,
                                playerCount: Props.playerCount,
                                playerLimit: Props.playerLimit,
                                availableSlots: Props.availableSlots),
                            Props.isPublic.HasValue
                                ? HStack.Create(
                                    className: new ClassName
                                    {
                                        "mt-n5",
                                        "align-items-center"
                                    },
                                    gap: 2,
                                    children: new Children
                                    {
                                        BadgeLabel.Create(
                                            badge: SimplifiedIcons.Shakehands,
                                            label: "Accept help"),
                                        FlexibleRTL.Create(className: "flex-grow-1"),
                                        Toggle.Create(on: Props.isPublic.Value, action: SappyProps.SetPublicAction)
                                    })
                                : Element.Null,
                            Props.showMultiplier
                                ? MultiplierSelector.Create(
                                    multiplier: Props.multiplier,
                                    maxMultiplier: Props.maxMultiplier,
                                    onMultiplier: SappyProps.OnMultiplier)
                                : Element.Null,
                            VStack.Create(
                                gap: 3,
                                children: new Children
                                {
                                    Props.secondaryActionLabel.IsEmpty
                                        ? Element.Null
                                        : SmallButton.Create(
                                            action: SappyProps.SecondaryAction,
                                            label: Props.secondaryActionLabel,
                                            type: SmallButton.Type.Secondary),
                                    LargeButton.Create(
                                        action: SappyProps.Action,
                                        type: Props.isActionSecondary
                                            ? LargeButton.Type.Secondary
                                            : LargeButton.Type.Primary,
                                        disabled: !Props.isActionEnabled,
                                        label: Props.actionLabel)
                                })
                        });
                }
            }

            [RishValueType]
            public struct CraftingInspectorProps
            {
                public int recipeId;
                public int existingProgress;

                public RishList<SkillRequirement> skillRequirements;
                public RishList<ToolRequirement> toolRequirements;
                public RishList<ExtraRequirement> extraRequirements;
                public bool materialsSufficed;
                public bool materialsFromDeployable;
                public int playerCount;
                public int? playerLimit;
                public int? availableSlots;
                public int maxMultiplier;
                public int multiplier;
                public bool showMultiplier;

                public RishString actionLabel;
                public bool isActionEnabled;
                public bool isActionSecondary;
                public bool? isPublic;

                public RishString secondaryActionLabel;

                public Action action;
                public Action secondaryAction;
                public Action<int> onMultiplier;
                public Action<bool> setPublicAction;
            }
        }
    }
}