using RishUI;
using RishUI.Events;
using System;
using Roots;
using Sappy;
using UnityEngine;
using RootsButton = Roots.AbstractButton;

namespace BitCraft.UI.Randy
{
    /// <summary>
    /// A means of identifying the purpose of a button. This is used by the audio and vfx systems to identify which sound to play.
    /// When in doubt, add a new ButtonType for your button, and the designers can decide whether to give it the same sound as other buttons or not.
    /// The more granular our types, the better.
    /// 
    /// Be sure to give your enum a value in case of enums being deleted or re-ordered, which will ruin the serialization.
    /// </summary>
    public enum ButtonType
    {
        Unassigned = 0,
        VaultEquipmentContainer = 1,
        ExpandableCard = 2,
        Toggle = 3,
        ActiveCraftingSlot = 4,
        SubmitChatMessage = 5,
        CancelDialog = 6,
        AcceptDialog = 7,
        QuantitySliderButtonMinus = 8,
        QuantitySliderButtonPlus = 9,
        CancelAlert = 10,
        AcceptAlert = 11,
        BeginCraft = 12,
        AddMemberToClaim = 13,
        ActivateClaim = 14,
        DoWork = 15,
        AddAllMaterialsToProjectSite = 16,
        Dig = 17,
        CancelPassiveRecipe = 18,
        StartPassiveRecipe = 19,
        PassiveCraftClaimAll = 20,
        CancelTrade = 21,
        EditTradeOffer = 22,
        ReadyTradeOffer = 23,
        ApplySystemSettings = 24,
        QuitGame = 25,
        CancelBarterListing = 26,
        ConfirmBarterListing = 27,
        QuantityWidgetMinus = 28,
        QuantityWidgetPlus = 29,
        ConfirmOutfit = 30,
        BinaryOption1 = 31,
        BinaryOption2 = 32,
        HudWindow = 33,
        CompendiumSkill = 34,
        AllSkills = 35,
        SkillFilterSkill = 36,
        DressingRoomBackground = 37,
        VaultCategory = 38,
        Sort = 39,
        CarouselPrevious = 40,
        CarouselNext = 41,
        Checkbox = 42,
        Teleport = 43,
        OpenMap = 44,
        OpenQuest = 45,
        ViewClaims = 46,
        StartConstruction = 47,
        StartPaving = 48,
        RemovePaving = 49,
        AddTradeItem = 50,
        DressingRoomUndo = 51,
        DressingRoomRedo = 52,
        DressingRoomReset = 53,
        DressingRoomFavorite = 54,
        DressingRoomZoomOut = 55,
        DressingRoomZoomIn = 56,
        ConstructionMenuFilter = 57,
        CharacterSkill = 58,
        RecipeCard = 59,
        CloseWindow = 60,
        ContextMenuOption = 61,
        Pocket = 62,
        PassivePocket = 63,
        TradePocket = 64,
        VaultCollectible = 65,
        SprintButton = 66,
        ActionBar = 67,
        Dropdown = 68,
        EditClaimName = 69,
        CompendiumNavButton = 70,
        DigsiteUpButton = 71,
        DigsiteDownButton = 72,
        PickupItemFromPile = 73,
        PassiveRecipeSlot = 74,
        ToggleListingEditMode = 75,
        TradeListing = 76,
        CreateNewListing = 77,
        TradeItem = 78,
        DeleteListing = 79,
        PriceOption = 80,
        Tab = 81,
        RebindActionButton = 82,
        RebindResetOverrideButton = 83,
        RebindResetAll = 84,
        AddClaimTile = 85,
        RemoveClaimTile = 86,
        LearnTech = 87,
        CheatButton = 88,
        DialogueOption = 89,
        Login = 90,
        QuestStart = 91,
        QuestReward = 92,
        QuestAbandon = 93,
        StoryIntroPage = 94,
    }

    public delegate void RishButtonEvent(ButtonType type, Rect screenSpace);

    /// <summary>
    /// The BitCraft wrapper for Root's AbstractButton class. All buttons in BitCraft are expected to wrap this in some way instead of using AbstractButton directly.
    /// </summary>
    public partial class AbstractButton : RishElement<AbstractButtonProps>
    {
        public enum AllowedButtons { Left, Right, LeftAndRight }

        public static event RishButtonEvent OnAction;
        public static event RishButtonEvent OnSecondaryAction;
        public static event RishButtonEvent OnHovered;
        public static event RishButtonEvent OnHoverEnded;

        public AbstractButton()
        {
            RegisterCallback<HoverStartEvent>(OnHover);
            RegisterCallback<HoverEndEvent>(OnHoverEnd);
        }

        protected override Element Render()
        {
            var actions = new RishList<ButtonAction>();
            if (Props.buttons is AllowedButtons.Left or AllowedButtons.LeftAndRight)
            {
                actions.Add(new ButtonAction
                {
                    button = 0,
                    action = Sappy.DoAction
                });
            }
            if (Props.buttons is AllowedButtons.Right or AllowedButtons.LeftAndRight)
            {
                actions.Add(new ButtonAction
                {
                    button = 1,
                    action = Sappy.DoRightClickAction
                });
            }

            return RootsButton.Create(
                interactable: !Props.isDisabled,
                action: actions,
                // actionOnPointerDown: Props.actionOnPointerDown,
                normal: Props.normal,
                hovered: Props.hovered,
                pressed: Props.pressed,
                disabled: Props.disabled,
                focusable: Props.focusable,
                autoFocus: Props.autoFocus,
                submitsForm: Props.submitsForm);
        }

        [SapTarget]
        private void DoAction()
        {
            Props.action?.Invoke();
            OnAction?.Invoke(Props.type, WorldContentRect);
        }
        [SapTarget]
        private void DoRightClickAction()
        {
            Props.rightClickAction?.Invoke();
            OnSecondaryAction?.Invoke(Props.type, WorldContentRect);
        }

        private void OnHover(HoverStartEvent evt) => OnHovered?.Invoke(Props.type, WorldContentRect);

        private void OnHoverEnd(HoverEndEvent evt) => OnHoverEnded?.Invoke(Props.type, WorldContentRect);
    }

    [RishValueType]
    public struct AbstractButtonProps
    {
        public ButtonType type;
        public bool isDisabled;

        public AbstractButton.AllowedButtons buttons;

        public bool focusable;
        public bool autoFocus;
        public bool submitsForm;
        // public bool actionOnPointerDown;

        public Element normal;
        public Element hovered;
        public Element pressed;
        public Element disabled;

        public Action action;
        public Action rightClickAction;
    }
}