using System.Collections.Generic;
using Unity.Collections;

namespace BitCraft.UI.Randy
{

    public static partial class UIState
    {
        // I can see using this for asking certain actions to teammates (like "chop down this tree over here")
        private static class WorldSpaceCallToActions
        {
            private static Dictionary<ulong, int> Indices { get; } = new();
            private static List<WorldSpaceCallToAction> List { get; } = new();

            public static int Count => List.Count;
            public static WorldSpaceCallToAction Get(int index) => List[index];

            public static void ShowCallToAction(ulong owner, SmallHexTile hexTile, Controls controls)
            {
                var callToAction = new WorldSpaceCallToAction
                {
                    ownerId = owner,
                    hexTile = hexTile,
                    requestedControls = controls
                };

                if (Indices.TryGetValue(owner, out var index))
                {
                    List[index] = callToAction;
                }
                else
                {
                    Indices[owner] = List.Count;
                    List.Add(callToAction);
                }

                OnCallToActionsStateChange?.Invoke();
            }

            public static void HideCallToAction(ulong owner)
            {
                if (!Indices.TryGetValue(owner, out var index))
                {
                    return;
                }

                Indices.Remove(owner);
                var lastIndex = List.Count - 1;
                var lastOwner = List[lastIndex].ownerId;
                List.RemoveAtSwapBack(index);

                if (index != lastIndex)
                {
                    Indices[lastOwner] = index;
                }

                OnCallToActionsStateChange?.Invoke();
            }
        }
    }

    public enum Controls { LeftClick, MiddleClick, LeftClickInteract, RightClick, ShiftRightClick }

    public struct WorldSpaceCallToAction
    {
        public ulong ownerId;
        public SmallHexTile hexTile;
        public Controls requestedControls;
    }
}