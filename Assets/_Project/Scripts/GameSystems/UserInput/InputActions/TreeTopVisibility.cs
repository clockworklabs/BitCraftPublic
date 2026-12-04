using System.Collections.Generic;
using UnityEngine;

namespace BitCraft
{
    public static class TreeTopVisibility
    {
        private static readonly HashSet<FadeDitherOpaque> BranchParts = new();
        private static readonly List<FadeDitherOpaque> ResourceParts = new();

        public static ulong ChoppingEntityId { get; private set; }

        public static void SetChoppingTarget(ulong entityId)
        {
            if (ChoppingEntityId == entityId)
            {
                return;
            }

            var previousEntityId = ChoppingEntityId;
            ChoppingEntityId = entityId;
            SetChopping(previousEntityId, false);
            SetChopping(entityId, true);
        }

        private static void SetChopping(ulong entityId, bool chopping)
        {
            var entities = MainSceneController.Shared?.VisibleEntityManager;
            if (entityId == 0 || entities == null || !entities.ResourcesByEntityId.TryGetValue(entityId, out var resource))
            {
                return;
            }

            // Only inspect the affected resource; reuse the list to avoid allocating an array per action change.
            resource.FeatureEntity.GetComponentsInChildren(true, ResourceParts);
            foreach (var part in ResourceParts)
            {
                part.SetChopping(chopping);
            }
            ResourceParts.Clear();
        }

        public static bool IsHidden { get; private set; }

        private const uint HideRadius = 15;


        public static void Register(FadeDitherOpaque treePart)
        {
            if (treePart == null)
            {
                return;
            }

            BranchParts.Add(treePart);
            treePart.SetHiddenByHotkey(ShouldHide(treePart));
        }

        internal static void RefreshHidden()
        {
            if (IsHidden)
            {
                UpdateHidden();
            }
        }

        public static void Unregister(FadeDitherOpaque treePart)
        {
            if (treePart == null)
            {
                return;
            }

            BranchParts.Remove(treePart);
        }

        public static bool Toggle()
        {
            SetHidden(!IsHidden);
            return IsHidden;
        }

        private static void UpdateHidden()
        {
            BranchParts.RemoveWhere(treePart => treePart == null);

            foreach (var treePart in BranchParts)
            {
                treePart.SetHiddenByHotkey(ShouldHide(treePart));
            }
        }

        public static void SetHidden(bool hidden)
        {
            if (IsHidden == hidden)
            {
                return;
            }

            IsHidden = hidden;
            UpdateHidden();
        }

        public static bool ShouldHide(FadeDitherOpaque treePart)
        {
            var player = Player.Local;
            if (!IsHidden || player == null)
            {
                return false;
            }

            var playerPosition = player.SmallHexTileCoordinates;
            return SmallHexTile.FromPosition(treePart.transform.position, playerPosition.Dimension)
                .DistanceTo(playerPosition) <= HideRadius;
        }
    }
}