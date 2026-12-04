using BitCraft.Spacetime;
using System.Text;
using UnityEngine;

namespace BitCraft
{
    [DefaultExecutionOrder(-100)]
    public class BuildingEntity : MonoBehaviour, IWorldSpaceTooltipProvider
    {
        public ulong EntityId;
        public SmallHexTile Location;
        public BuildingState State => BuildingState.Get(EntityId);

        private void LateUpdate()
        {
            // Keep platform decks and supported buildings aligned after terrain/static-data updates as well as spawning.
            if (!FloatingPlatforms.HasAny)
            {
                return;
            }
            if (FloatingPlatforms.TryGetDeckHeight(transform.position, out var deckY))
            {
                var position = transform.position;
                position.y = deckY;
                transform.position = position;
            }
        }

        private bool HasTooltip;
        private bool ShouldTooltipUpdateText;



        public int WorldSpaceTooltip_Priority => 20;

        public Vector3 WorldSpaceTooltip_Position => transform.position;
        public bool WorldSpaceTooltip_CanBeGrouped => false;
        public bool WorldSpaceTooltip_IsYourObject => false;

        public string WorldSpaceTooltip_GetText()
        {
            return "";
            /*
            var state = BuildingState.Get(EntityId);
            var nickname = BuildingNicknameState.Get(EntityId);

            var nameText = nickname?.CensoredNickname;
            if (string.IsNullOrEmpty(nameText))
            {
                if (BuildingDesc.TryGet(state.BuildingDescriptionId, out var desc))
                {
                    if (desc.HasCategory(BuildingCategory.Crafting))
                    {
                        var sb = new StringBuilder();

                        sb.Append(desc.Name);

                        //PASSIVE CRAFT
                        if (WorldSpaceCraftingTooltips.GetPassiveCraftingTooltipData(EntityId,
                                out var passiveCraftTooltipData))
                        {
                            var passiveCraftCount = passiveCraftTooltipData.Count;
                            var colorHTML = ColorUtility.ToHtmlStringRGBA(WorldSpaceTooltipManager.Instance.ColorYours);
                            sb.Append($"<color=#{colorHTML}>");
                            sb.Append(
                                $"\n{(passiveCraftCount == 1 ? "1 Completed Order" : $"{passiveCraftCount} Completed Orders")}");
                            sb.Append("</color>");
                        }

                        //ACTIVE CRAFT
                        if (WorldSpaceCraftingTooltips.GetActiveCraftingTooltipData(EntityId,
                                out var activeCraftTooltipData))
                        {
                            var activeCraftUnlockAtms = activeCraftTooltipData.UnlocksAtMs;
                            var time = Mathf.Max((int)((activeCraftUnlockAtms - ServerTime.CurrentTime) / 1000), 0);

                            var colorHTML = ColorUtility.ToHtmlStringRGBA(WorldSpaceTooltipManager.Instance.ColorYours);
                            sb.Append($"<color=#{colorHTML}>");
                            if (time > 0)
                            {
                                // Only show seconds remaining for crafting lock if it goes below locktime - 5s
                                // to avoid updating this value constantly while a player is crafting
                                if (time <= (ParametersDescV2.Values.CraftingLockDurationSecs - 5))
                                {
                                    sb.Append($"\nActive Project - {time} sec");
                                }
                                else
                                {
                                    sb.Append("\nActive Project - locked");
                                }
                            }

                            var activeCraftCompletedCount = activeCraftTooltipData.CompletedCount;
                            if (activeCraftCompletedCount > 0)
                            {
                                sb.Append($"{(sb.Length > 0 ? "\n" : "")}{activeCraftCompletedCount} Completed Project{(activeCraftCompletedCount > 1 ? "s" : "")}");
                            }

                            var activeCraftInactiveCount = activeCraftTooltipData.InactiveCount;
                            if (activeCraftInactiveCount > 0)
                            {
                                sb.Append($"{(sb.Length > 0 ? "\n" : "")}{activeCraftInactiveCount} Inactive Project{(activeCraftInactiveCount > 1 ? "s" : "")}");
                            }
                            sb.Append("</color>");
                        }

                        nameText = sb.ToString();
                    }
                }
            }

            return nameText;//*/
        }

        private void Start()
        {
            //OnEnable will get called before EntityId is set, so it can't check tooltip state.
            //This hack makes sure tooltips update once ENtityId is set
            OnEnable();
        }

        private void OnEnable()
        {
            if (EntityId != 0 &&
                !string.IsNullOrEmpty(WorldSpaceTooltip_GetText()))
            {
                WorldSpaceTooltipManager.OnTooltipProviderSpawned(this);
                HasTooltip = true;
            }
        }

        private void OnDisable()
        {
            if (HasTooltip)
            {
                WorldSpaceTooltipManager.OnTooltipProviderDestroyed(this);
                HasTooltip = false;
            }
        }

        public bool WorldSpaceTooltip_ShouldUpdateText()
        {
            if (WorldSpaceCraftingTooltips.GetActiveCraftingTooltipData(EntityId, out _))
            {
                if (WorldSpaceTooltipManager.UpdateFlag1Sec)
                {
                    return true;
                }
            }
            var val = ShouldTooltipUpdateText;
            ShouldTooltipUpdateText = false;
            return val;
        }


        //Currently only triggered when nickname changes, but that check can be removed (in VEM)
        public void OnBuildingNicknameStateUpdate(BuildingNicknameState oldState, BuildingNicknameState newState)
        {
            bool oldNickname = !string.IsNullOrEmpty(oldState?.Nickname);
            bool newNickname = !string.IsNullOrEmpty(newState?.Nickname);
            if (!oldNickname & newNickname)
            {
                WorldSpaceTooltipManager.OnTooltipProviderSpawned(this);
                HasTooltip = true;
            }
            else if (oldNickname & !newNickname)
            {
                WorldSpaceTooltipManager.OnTooltipProviderDestroyed(this);
                HasTooltip = false;
            }
            else if (oldNickname & newNickname & oldState?.Nickname != newState?.Nickname)
            {
                ShouldTooltipUpdateText = true;
            }
        }


        public void RefreshTooltip()
        {
            ShouldTooltipUpdateText = true;
        }
    }
}
