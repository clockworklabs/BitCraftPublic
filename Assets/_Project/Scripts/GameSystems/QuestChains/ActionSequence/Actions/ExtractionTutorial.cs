using System;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using Sappy;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public partial class ExtractionTutorial : AtomicAction
    {
        [SerializeField]
        private int resourceId;

        [SerializeField]
        private int targetAmount = 2;

        [SerializeField]
        private Controls buttonToLearn;

        [SerializeField, InlineProperty]
        private OnboardingRichTextbox initialDialogue;

        [SerializeField, InlineProperty]
        private OnboardingRichTextbox cantFindDialogue;

        [SerializeField, InlineProperty]
        private OnboardingRichTextbox wrongWayDialogue;

        public override string Description =>
            "Makes Wisp fly over to a particular resource, and instructs the player to extract that resource. This action waits until the player has extracted the required number of items.";

        private PlayerActionController PlayerAction => PlayerActionController.Shared;

        private bool FirstTextShown { get; set; }
        private bool CompletedPickup { get; set; }
        private bool Ended { get; set; }
        private SmallHexTile? LastCoordinates { get; set; }
        private bool CompanionSet { get; set; }
        private float NotFoundTextTimestamp { get; set; } = float.MinValue;
        private ulong _resourceEntityId;

        public override void Execute()
        {
            if (buttonToLearn == Controls.ShiftRightClick)
            {
                PlayerAction.AllowRightClickExtract = false;
            }

            SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;
            Player.Local.PlayerMoved.Add(Sappy.OnPlayerMove);
            SpacetimeService.conn.Db.ResourceState.OnDelete += ResourceDepositsTable_OnDelete;
            ExtractHandler.OnExtractEnded += OnExtractEnded;

            Ended = false;
            CompletedPickup = false;

            Companion.FollowPlayer();
            OnPlayerMove(Player.Local.SmallHexTileCoordinates);
        }

        public override void Tick() { }

        public override void SkipState()
        {
            Companion.Hide();
            DialogueContext.Cancel((ulong)Chain.id);
            PlayerAction.AllowRightClickExtract = true;
        }

        public override void Cleanup()
        {
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdated;
            Player.Local.PlayerMoved.Remove(Sappy.OnPlayerMove);
            SpacetimeService.conn.Db.ResourceState.OnDelete -= ResourceDepositsTable_OnDelete;
            ExtractHandler.OnExtractEnded -= OnExtractEnded;

            PlayerAction.AllowRightClickExtract = true;
        }

        private void OnInventoryUpdated(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            if (newValue.OwnerEntityId == Player.Local.State.EntityId)
            {
                OnInventoryChange();
            }
        }

        private void OnExtractEnded()
        {
            if (!CompletedPickup || Ended)
            {
                return;
            }

            Ended = true;
            Done();
        }

        private void ResourceDepositsTable_OnDelete(EventContext dbEvent, ResourceState deletedValue)
        {
            if (deletedValue.EntityId == _resourceEntityId)
            {
                LastCoordinates = null;
                OnPlayerMove(Player.Local.SmallHexTileCoordinates);
            }
        }

        [SapTarget]
        private void OnPlayerMove()
        {
            OnPlayerMove(Player.Local.SmallHexTileCoordinates);
        }

        private void OnPlayerMove(SmallHexTile coordinates)
        {
            if (CompletedPickup)
            {
                OnExtractEnded();
                return;
            }

            if (!LastCoordinates.HasValue)
            {
                CompanionSet = SpawnOnTopOfResource(resourceId, 30);
                if (!CompanionSet || !Companion.GetTargetCoordinates(out var companionCoordinates))
                {
                    if (Time.time - NotFoundTextTimestamp > 10)
                    {
                        NotFoundTextTimestamp = Time.time;
                        Companion.SetMessage(cantFindDialogue.GetParsedText());
                    }

                    return;
                }

                ShowFirstText();

                PlayerAction.ActionsAllowed = true;

                LastCoordinates = coordinates;
            }
            else
            {
                var distance = coordinates.DistanceTo(LastCoordinates.Value);
                if (distance <= 10)
                {
                    return;
                }

                CompanionSet = SpawnOnTopOfResource(resourceId, 30);
                if (!CompanionSet || !Companion.GetTargetCoordinates(out var companionCoordinates))
                {
                    Companion.SetMessage(wrongWayDialogue.GetParsedText());
                    return;
                }

                ShowFirstText();

                PlayerAction.ActionsAllowed = true;

                LastCoordinates = coordinates;
            }
        }

        private void OnInventoryChange()
        {
            var inventory = Player.Local.Inventory;
            if (inventory.IsEmpty)
            {
                return;
            }

            var recipe = ExtractionRecipeDesc.GetRecipeFromResource(resourceId);
            if (recipe == null)
            {
                return;
            }

            var itemCount = inventory.Pockets.Aggregate(0, (count, pocket) =>
                count + (recipe.CanGetItem(pocket?.Contents?.ItemId ?? -1) ? pocket.Contents.Quantity : 0));

            if (itemCount < targetAmount)
            {
                return;
            }

            RequestManager.Shared.DelayedPlayerCancel();
            UIState.HideCallToAction(0);
            CompletedPickup = true;
            Companion.DisableGlow();
            Done();
        }

        private bool SpawnOnTopOfResource(int resourceId, int maxRadius)
        {
            _resourceEntityId = 0;
            if (Dimensions.IsChangingDimensions)
            {
                return false; //Edge case. Otherwise pathfinding in FindNearbyResource will throw exceptions
            }

            if (!FindNearbyResource(resourceId, maxRadius, out var resourceCoordinates, out ulong resourceEntityId))
            {
                return false;
            }

            if (!ClaimState.CanInteractWithTile(resourceCoordinates,
                    ClaimPermission.Usage))
            {
                return false;
            }

            if (!SetCompanionPosition(resourceCoordinates))
            {
                return false;
            }

            _resourceEntityId = resourceEntityId;
            return true;
        }

        private static bool SetCompanionPosition(SmallHexTile coordinates) => Companion.MoveTo(coordinates, false, true, true);

        private bool FindNearbyResource(int resourceId, int maxRadius, out SmallHexTile coordinates,
            out ulong resourceEntityId)
        {
            var playerCoord = Player.Local.SmallHexTileCoordinates;
            var resources = SpacetimeService.conn.Db.ResourceState
                .Iter()
                .Select(item => (entityId: item.EntityId, component: item,
                    location: ResourceState.GetLocation(item.EntityId).Value,
                    health: ResourceHealthState.GetHealth(item.EntityId)))
                .Where(deposit => deposit.health > 0f && deposit.component.ResourceId == resourceId &&
                                  deposit.location.DistanceTo(playerCoord) < maxRadius)
                .OrderBy(resource => resource.location.DistanceTo(playerCoord));

            foreach (var resource in resources)
            {
                var path = WorldPathFinder.ShortestPathToNeighbor(Player.Local.FloatCoordinates, resource.location);
                if (path.FoundPathToTarget)
                {
                    coordinates = resource.location;
                    resourceEntityId = resource.entityId;
                    return true;
                }
            }

            coordinates = new SmallHexTile();
            resourceEntityId = 0;
            return false;
        }

        private void ShowFirstText()
        {
            if (FirstTextShown)
            {
                ShowWorldSpaceTutorial();
                Companion.SetMessage(initialDialogue.GetParsedText());
                return;
            }

            FirstTextShown = true;

            ShowDialogue(initialDialogue.GetParsedText(), ShowWorldSpaceTutorial);
        }

        private void ShowWorldSpaceTutorial()
        {
            if (!Companion.GetTargetCoordinates(out var coordinates))
            {
                return;
            }

            UIState.ShowCallToAction(0, coordinates, buttonToLearn);
        }

        private void ShowDialogue(string text, Action closeAction = null)
        {
            DialogueContext.Enqueue(new DialogueProps
            {
                id = (ulong)Chain.id,
                speaker = DialogueSource.Wisp,
                speakerName = "Wisp",
                text = text,
                dismissAction = closeAction
            });
        }
    }
}