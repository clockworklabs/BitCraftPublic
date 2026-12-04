using System;
using System.Collections.Generic;
using BitCraft.Spacetime;

public class AssetPath
{
    public static List<(string, int)> ParseAssetPath(string path)
    {
        var paths = new List<(string, int)>();
        if (path.Contains("["))
        {
            var tokens = path.Split(new[] { '[', ']' }, 3);
            var nums = tokens[1].Split(',');
            foreach (var numString in nums)
            {
                var num = numString != "" ? Convert.ToInt32(numString) : 0;
                paths.Add((string.Concat(tokens[0], numString, tokens[2]), num));
            }
        }
        else
        {
            paths.Add((path, 0));
        }

        return paths;
    }

    public static string AddressFromItemAndQuantity(ItemDesc item, int quantity)
    {
        var pathsAndCounts = ParseAssetPath(item.IconAssetName);
        for (var i = pathsAndCounts.Count - 1; i >= 0; --i)
        {
            var path = pathsAndCounts[i].Item1;
            var count = pathsAndCounts[i].Item2;
            if (quantity >= count)
            {
                return path;
            }
        }
        return pathsAndCounts[0].Item1;
    }
}