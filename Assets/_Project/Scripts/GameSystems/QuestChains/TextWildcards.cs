using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using BitCraft.Internationalization;
using BitCraft.Spacetime;

namespace BitCraft.Onboarding.New
{
    public static class TextWildcards
    {
        public static Dictionary<string, Func<string, string>> Wildcards;

        public static string TriggeringFood;

        public static void Init()
        {
            Wildcards = new Dictionary<string, Func<string, string>>
            {
                // The local player's username as plain text.
                { "{Username}", _ => GetPlayerName() },
                
                // The local player's username highlighted in color.
                { "{HighlightedUsername}", _ =>  $"<style=highlight>{{0}}</style>|~{GetPlayerName()}" },
                
                // The name of the food that was picked up that triggered the OnFoodPickedUp event.
                { "{TriggeringFood}", _ => TriggeringFood },
                
                // The name of an item with a particular ID.
                { "{ItemName()}", GetItemName },
                
                // The name of a building with a particular ID.
                { "{BuildingName()}", GetBuildingName },
                
                // The name of a cargo with a particular ID.
                { "{CargoName()}", GetCargoName },

                { "{ResourceName()}", GetResourceName },
            };
        }

        public static string Parse(string rawText)
        {
            var matches = Regex.Matches(rawText, @"{([^}]*)}");

            if (matches.Count == 0)
            {
                return rawText;
            }

            List<string> argList = new List<string>(matches.Count);
            var output = new StringBuilder(rawText, rawText.Length + matches.Count * I18N.TEMPLATE_SEPARATOR.Length + 10); // Add 10 just in case
            for (int i = matches.Count - 1; i >= 0; i--) // Iterate backwards because replacing strings in a forwards manner will break the match.Index we use.
            {
                var match = matches[i];
                var token = match.Value;
                var args = GetArgsString(token);

                if (args != null)
                {
                    token = token.Replace(args, "");
                }

                if (Wildcards.TryGetValue(token, out var textFunc))
                {
                    output.Remove(match.Index + 1, match.Length - 2); // Keep '{' and '}'
                    output.Insert(match.Index + 1, i); // Add index
                    argList.Add(textFunc(args));
                }
                else
                {
                    argList.Add(""); // "Template argument" didn't ger replaced, but we still need to add something to preserve indexes
                }
            }

            for (int i = 0; i < argList.Count; i++)
            {
                output.Append(I18N.TEMPLATE_SEPARATOR);
                output.Append(argList[argList.Count - 1 - i]); // Append template args in reverse
            }

            return output.ToString();
        }

        private static string GetPlayerName()
        {
            return I18N.DontLocalize(SpacetimeService.global.Db.PlayerUsernameState.EntityId.Find(Player.LocalEntityId)?.CensoredUsername) ?? "Player";
        }

        private static string GetArgsString(string token)
        {
            int startIndex = token.IndexOf('(');
            if (startIndex == -1)
            {
                return null;
            }

            int endIndex = token.IndexOf(')');
            if (endIndex == -1 || endIndex - 1 < startIndex)
            {
                return null;
            }

            return token.Substring(startIndex + 1, endIndex - startIndex - 1);
        }

        private static string GetItemName(string idString)
        {
            if (!int.TryParse(idString, out var id))
            {
                return $"INVALID_ITEM_ID_{idString}";
            }

            if (!ItemDesc.TryGet(id, out var item))
            {
                return $"NO_ITEM_WITH_ID_{id}";
            }

            return item.Name;
        }

        private static string GetBuildingName(string idString)
        {
            if (!int.TryParse(idString, out var id))
            {
                return $"INVALID_BUILDING_ID_{idString}";
            }

            if (!BuildingDesc.TryGet(id, out var building))
            {
                return $"NO_BUILDING_WITH_ID_{id}";
            }

            return building.Name;
        }

        private static string GetCargoName(string idString)
        {
            if (!int.TryParse(idString, out var id))
            {
                return $"INVALID_CARGO_ID_{idString}";
            }

            if (!CargoDesc.TryGet(id, out var cargo))
            {
                return $"NO_CARGO_WITH_ID_{id}";
            }

            return cargo.Name;
        }


        private static string GetResourceName(string idString)
        {
            if (!int.TryParse(idString, out var id))
            {
                return $"INVALID_RESOURCE_ID_{idString}";
            }

            if (!ResourceDesc.TryGet(id, out var res))
            {
                return $"NO_RESOURCE_WITH_ID_{id}";
            }

            return res.Name;
        }
    }
}