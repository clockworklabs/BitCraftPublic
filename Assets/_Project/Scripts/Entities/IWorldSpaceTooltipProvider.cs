using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// Any class that implements this interface also needs to call `WorldSpaceTooltipManager.OnTooltipProviderSpawned` and `OnTooltipProviderDestroyed`
    /// </summary>
    public interface IWorldSpaceTooltipProvider
    {
        int WorldSpaceTooltip_Priority { get; } //Higher priority == more likely to be visible
        Vector3 WorldSpaceTooltip_Position { get; }
        bool WorldSpaceTooltip_CanBeGrouped { get; } //Grouped objects cannot move. Value only checked during initiailization
        bool WorldSpaceTooltip_IsYourObject { get; } //HIghlight player-owned objects. This will also prevent it from being grouped. Value only checked during initialization

        string WorldSpaceTooltip_GetText();
        bool WorldSpaceTooltip_ShouldUpdateText() => false;
    }
}
