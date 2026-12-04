using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class Details : RishElement<CraftingDetailsProps>
        {
            public enum Status { Unstarted, Completed, InProgress, Queued, Paused }

            protected override Element Render()
            {
                if (!CraftingRecipeDesc.TryGet(Props.recipeId, out var recipeDesc)) return Element.Null;

                var inspector = Inspector.Create(
                    recipeId: Props.recipeId,
                    existingProgress: Props.existingProgress,
                    skillRequirements: Props.skillRequirements,
                    toolRequirements: Props.toolRequirements,
                    extraRequirements: Props.extraRequirements,
                    materialsSufficed: Props.materialsSufficed,
                    materialsFromDeployable: Props.materialsFromDeployable,
                    playerCount: Props.playerCount,
                    playerLimit: Props.playerLimit,
                    availableSlots: Props.availableSlots,
                    maxMultiplier: Props.maxMultiplier,
                    multiplier: Props.multiplier,
                    showMultiplier: Props.status == Status.Unstarted,
                    onMultiplier: OnMultiplier,
                    actionLabel: Props.actionLabel,
                    isActionEnabled: Props.isActionEnabled,
                    isActionSecondary: Props.isActionSecondary,
                    isPublic: Props.isPublic,
                    action: SappyProps.Action,
                    secondaryActionLabel: Props.secondaryActionLabel,
                    secondaryAction: SappyProps.SecondaryAction,
                    setPublicAction: SappyProps.SetPublicAction);

                var overview = Overview.Create(
                    entityId: Props.entityId,
                    recipeId: Props.recipeId,
                    multiplier: Props.multiplier,
                    status: Props.status);

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        HStack.Create(
                            className: "align-items-center",
                            gap: 3,
                            children: new Children
                            {
                                SmallButton.Create(action: SappyProps.BackAction, icon: BasicIcons.ChevronLeft),
                                H4.Create(className: "flex-grow-1", text: "Craft Recipe"),
                                Props.status != Status.Unstarted && Props.progress.IsValid
                                    ? HStack.Create(
                                        className: "align-items-center",
                                        gap: 2,
                                        children: new Children
                                        {
                                            H5.Create(text: Props.status switch
                                            {
                                                Status.Completed => "Complete",
                                                Status.InProgress => recipeDesc.IsPassive ? "Processing" : "Crafting",
                                                Status.Paused => recipeDesc.IsPassive ? "Queue" : "Paused"
                                            }),
                                            Div.Create(className: "crafting-progress", children: Props.progress)
                                        })
                                    : Element.Null
                            }),
                        SimpleContainer.Create(
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "p-4"
                            },
                            content: HStack.Create(
                                className: new ClassName {
                                    "flex-grow-1",
                                    "align-items-center"
                                },
                                gap: 5,
                                children: new Children
                                {
                                    inspector,
                                    overview
                                }))
                    });
            }
        }

        public struct SkillRequirement
        {
            public int skillId;
            public int level;
            public float yield;
        }
        public struct ToolRequirement
        {
            public int toolType;
            public int tier;
            public bool sufficed;
        }
        public struct ExtraRequirement
        {
            public RishString icon;
            public RishString label;
            public RishString stat;
        }

        [RishValueType]
        public struct CraftingDetailsProps
        {
            public ulong entityId;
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

            public RishString actionLabel;
            public bool isActionEnabled;
            public bool isActionSecondary;

            public RishString secondaryActionLabel;

            public Details.Status status;
            public Element progress;
            public bool? isPublic;

            public Action action;
            public Action secondaryAction;
            public Action backAction;
            public Action<int> onMultiplier;
            public Action<bool> setPublicAction;
        }
    }
}