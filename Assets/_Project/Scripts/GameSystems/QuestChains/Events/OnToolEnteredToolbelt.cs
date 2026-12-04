using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using JetBrains.Annotations;
using Sirenix.OdinInspector;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnToolEnteredToolbelt : OnboardingEvent
    {
        private enum TriggerCondition
        {
            AnyTool,
            SpecificTool,
            SpecificToolType
        }

        public override string Description =>
            "Triggers when a tool enters the player's toolbelt. Can be any tool, a particular tool from a list, or a tool type.";

        [SerializeField, HideLabel, HorizontalGroup]
        private TriggerCondition condition;

        [SerializeField, HorizontalGroup, ShowIf(nameof(condition), TriggerCondition.SpecificTool)]
        private List<Tool> tools;

        [SerializeField, HorizontalGroup, ShowIf(nameof(condition), TriggerCondition.SpecificToolType)]
        private ToolType toolType;

        [SerializeField, HideIf(nameof(condition), TriggerCondition.SpecificTool)]
        private int minTier;

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;
            CheckItems();
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdated;
        }

        private void OnInventoryUpdated(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            if (newValue.OwnerEntityId != Player.LocalEntityId)
            {
                return;
            }

            // Toolbelt has index 1.
            if (newValue.InventoryIndex != 1)
            {
                return;
            }

            if (dbEvent.Event is Event<Reducer>.Reducer reducer &&
                reducer.ReducerEvent.Reducer is Reducer.PocketSwapContents args)
            {
                var request = args.Request;
                var itemId = newValue.Pockets[request.ToPocket.PocketIndex].Contents?.ItemId ?? -1;
                var validTier = IsValidTier(newValue.Pockets[request.ToPocket.PocketIndex].Contents);

                switch (condition)
                {
                    case TriggerCondition.AnyTool:
                        if (validTier)
                        {
                            TriggerEvent();
                        }
                        break;

                    case TriggerCondition.SpecificTool:
                        if (tools.Any(t => t.item.id == itemId))
                        {
                            TriggerEvent();
                        }
                        break;

                    case TriggerCondition.SpecificToolType:
                        var correctToolType =
                            itemId > 0 && ToolDesc.Get(itemId).Any(desc => desc.ToolType == toolType.id);
                        if (correctToolType && validTier)
                        {
                            TriggerEvent();
                        }
                        break;
                }
            }
        }

        private void CheckItems()
        {
            var toolbelt = Player.Local.Toolbelt;

            switch (condition)
            {
                case TriggerCondition.AnyTool:
                    if (minTier <= 0)
                    {
                        // We only want to trigger any-item-any-tier on an inventory update
                        break;
                    }

                    if (toolbelt.Pockets.Any(pocket => IsValidTier(pocket.Contents)))
                    {
                        TriggerEvent();
                    }

                    break;

                case TriggerCondition.SpecificTool:
                    if (toolbelt.Pockets.Any(pocket => tools.Any(t => t.item.id == (pocket.Contents?.ItemId ?? -1))))
                    {
                        TriggerEvent();
                    }

                    break;

                case TriggerCondition.SpecificToolType:
                    var correct = toolbelt.Pockets
                        .Any(pocket => pocket.Contents != null &&
                                       ToolDesc.Get(pocket.Contents.ItemId).Any(desc => desc.ToolType == toolType.id)
                                       && IsValidTier(pocket.Contents));

                    if (correct)
                    {
                        TriggerEvent();
                    }

                    break;
            }
        }

        private bool IsValidTier(ItemStack itemStack)
        {
            if (itemStack == null || itemStack.ItemType == ItemType.Cargo)
            {
                return false;
            }

            var itemDesc = itemStack.Item;
            if (itemDesc == null)
            {
                return false;
            }

            return itemDesc.Tier >= minTier;
        }
    }
}