using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.Cheats;
using UnityEngine;

namespace BitCraft
{
    public class CheatList : ScriptableObject
    {
        public enum CheatType
        {
            GrantItem,
            GrantExperience,
            GrantCargo,
            GrantKnowledge,
            DiscoverMap,
            ToggleCollectible
        }

        [Serializable]
        public struct CheatCommand
        {
            public CheatType cheatType;
            public string name;
            public int amount;
        }

        public List<CheatCommand> commands;

        public void Execute(ulong playerId)
        {
            playerId = playerId <= 0 ? Player.LocalEntityId : playerId;
            
            if (playerId <= 0) return;

            foreach (var cheat in commands)
            {
                switch (cheat.cheatType)
                {
                    case CheatType.GrantItem:
                        if (ItemDesc.TryGetByName(cheat.name, out var item))
                        {
                            CheatCommands.GrantItem(playerId, item.Id, cheat.amount);
                        }
                        else
                        {
                            Debug.LogError($"Couldn't find an item with the name '{cheat.name}'");
                        }
                        break;

                    case CheatType.GrantExperience:
                        if (SkillDesc.TryGetByName(cheat.name, out var skill))
                        {
                            CheatCommands.GrantExperience(playerId, skill.Id, cheat.amount);
                        }
                        else
                        {
                            Debug.LogError($"Couldn't find a skill with the name '{cheat.name}'");
                        }
                        break;

                    case CheatType.GrantCargo:
                        if (CargoDesc.TryGetByName(cheat.name, out var cargo))
                        {
                            CheatCommands.GrantCargo(playerId, cargo.Id);
                        }
                        else
                        {
                            Debug.LogError($"Couldn't find cargo with the name '{cheat.name}'");
                        }
                        break;

                    case CheatType.GrantKnowledge:
                        CheatCommands.GrantKnowledge(playerId, true);
                        break;
                    
                    case CheatType.DiscoverMap:
                        CheatCommands.DiscoverMap(playerId);
                        break;
                    
                    case CheatType.ToggleCollectible:
                        if (CollectibleDesc.TryGetByName(cheat.name, out var collectible))
                        {
                            CheatCommands.ToggleCollectible(playerId, collectible.Id);
                        }
                        else
                        {
                            Debug.LogError($"Couldn't find a collectible with the name '{cheat.name}'");
                        }
                        break;
                    
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
        }
    }
}