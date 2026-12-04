using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;

namespace BitCraft.UI.Randy.Editor
{
    public static class USSColorGenerator
    {
        private static readonly string[] RegularColors =
        {
            "foam", "cloud", "sea", "azure", "indigo",
            "white", "paper", "sand", "gold", "butter",
            "jasmine", "lavender", "royal", "raisin", "wine",
            "pink", "red", "maroon",
            "mustard", "yellow", "mud",
            "lime", "green", "mint",
            "silver", "fog", "ash", "shadow", "black"
        };
        private static readonly string[] TierColors =
        {
            "untiered", "tier-1", "tier-2", "tier-3", "tier-4", "tier-5", "tier-6", "tier-7", "tier-8", "tier-9", "tier-10"
        };
        private static readonly string[] RarityColors =
        {
            "basic", "common", "uncommon", "rare", "epic", "legendary", "mythic"
        };
        private static readonly string[] ChatColors =
        {
            "local", "region", "global", "lfg", "trade", "whisper", "channel", "channel-2", "channel-3", "channel-4", "channel-5", "system",
            "local-hud", "region-hud", "global-hud", "lfg-hud", "trade-hud", "whisper-hud", "channel-hud", "channel-2-hud", "channel-3-hud", "channel-4-hud", "channel-5-hud", "system-hud"
        };
        private static readonly string[] ProfessionColors =
        {
            "carpentry", "farming", "fishing", "foraging", "forestry", "hunting", "leatherworking", "masonry", "mining", "scholar", "smithing", "tailoring"
        };

        private static readonly string[] AllColors = RegularColors.Concat(TierColors).Concat(RarityColors).Concat(ChatColors).Concat(ProfessionColors).ToArray();

        private static readonly int[] Alphas =
        {
            0, 5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 55, 60, 65, 70, 75, 80, 85, 90, 95, 100
        };

        private static readonly (string, string)[] TranslationsTable =
        {
            ("paper", "raisin"),
            ("azure", "paper"),
            ("sea", "white"),
            ("sand", "royal"),
            ("indigo", "sand"),
            ("wine", "white"),
            ("white", "wine"),
            ("gold", "lavender"),
        };

        private static void Generate(TextWriter builder, string prefix, params string[] properties)
        {
            var variable = $"--{prefix}-value";

            foreach (var color in AllColors)
            {
                foreach (var alpha in Alphas)
                {
                    builder.WriteLine($"{GetSelectors(prefix, color, alpha)} {{");
                    builder.WriteLine($"    {variable}: var({GetColorVariable(color, alpha)});");
                    builder.WriteLine("}");
                }
            }

            builder.WriteLine();

            foreach (var (a, b) in TranslationsTable)
            {
                foreach (var alpha in Alphas)
                {
                    builder.WriteLine($"{GetSelectors($"dark-mode .themed.{prefix}", a, alpha)} {{");
                    builder.WriteLine($"    {variable}: var({GetColorVariable(b, alpha)});");
                    builder.WriteLine("}");
                }
            }

            builder.WriteLine();

            foreach (var color in RegularColors)
            {
                foreach (var alpha in Alphas)
                {
                    builder.WriteLine($"{GetSelectors($"dark-mode .themed.dm-{prefix}", color, alpha)} {{");
                    builder.WriteLine($"    {variable}: var({GetColorVariable(color, alpha)});");
                    builder.WriteLine("}");
                }
            }

            builder.WriteLine();

            for (int i = 0, n = AllColors.Length; i < n; i++)
            {
                if (i > 0)
                {
                    builder.WriteLine(",");
                }
                var color = AllColors[i];
                builder.Write(GetAllSelectors(prefix, color));
            }
            builder.WriteLine(" {");
            foreach (var property in properties)
            {
                builder.WriteLine($"    {property}: var({variable});");
            }
            builder.WriteLine("}");
        }

        private static string GetAllSelectors(string prefix, string color)
        {
            var builder = new StringBuilder();
            foreach (var alpha in Alphas)
            {
                if (alpha > 0)
                {
                    builder.AppendLine(",");
                }
                builder.Append(GetSelectors(prefix, color, alpha));
            }

            return builder.ToString();
        }
        private static string GetSelectors(string prefix, string color, int alpha) => alpha switch
        {
            0 => $".{prefix}-{color}--0,.{prefix}-{color}--00,.{prefix}-{color}--000",
            5 => $".{prefix}-{color}--05,.{prefix}-{color}--005",
            10 => $".{prefix}-{color}--1,.{prefix}-{color}--10,.{prefix}-{color}--010",
            15 => $".{prefix}-{color}--15,.{prefix}-{color}--015",
            20 => $".{prefix}-{color}--2,.{prefix}-{color}--20,.{prefix}-{color}--020",
            25 => $".{prefix}-{color}--25,.{prefix}-{color}--025",
            30 => $".{prefix}-{color}--3,.{prefix}-{color}--30,.{prefix}-{color}--030",
            35 => $".{prefix}-{color}--35,.{prefix}-{color}--035",
            40 => $".{prefix}-{color}--4,.{prefix}-{color}--40,.{prefix}-{color}--040",
            45 => $".{prefix}-{color}--45,.{prefix}-{color}--045",
            50 => $".{prefix}-{color}--5,.{prefix}-{color}--50,.{prefix}-{color}--050",
            55 => $".{prefix}-{color}--55,.{prefix}-{color}--055",
            60 => $".{prefix}-{color}--6,.{prefix}-{color}--60,.{prefix}-{color}--060",
            65 => $".{prefix}-{color}--65,.{prefix}-{color}--065",
            70 => $".{prefix}-{color}--7,.{prefix}-{color}--70,.{prefix}-{color}--070",
            75 => $".{prefix}-{color}--75,.{prefix}-{color}--075",
            80 => $".{prefix}-{color}--8,.{prefix}-{color}--80,.{prefix}-{color}--080",
            85 => $".{prefix}-{color}--85,.{prefix}-{color}--085",
            90 => $".{prefix}-{color}--9,.{prefix}-{color}--90,.{prefix}-{color}--090",
            95 => $".{prefix}-{color}--95,.{prefix}-{color}--095",
            100 => $".{prefix}-{color}--100,.{prefix}-{color}",
        };
        private static string GetColorVariable(string color, int alpha) => alpha switch
        {
            0 => $"--{color}--000",
            5 => $"--{color}--005",
            10 => $"--{color}--010",
            15 => $"--{color}--015",
            20 => $"--{color}--020",
            25 => $"--{color}--025",
            30 => $"--{color}--030",
            35 => $"--{color}--035",
            40 => $"--{color}--040",
            45 => $"--{color}--045",
            50 => $"--{color}--050",
            55 => $"--{color}--055",
            60 => $"--{color}--060",
            65 => $"--{color}--065",
            70 => $"--{color}--070",
            75 => $"--{color}--075",
            80 => $"--{color}--080",
            85 => $"--{color}--085",
            90 => $"--{color}--090",
            95 => $"--{color}--095",
            100 => $"--{color}--100",
        };

        [MenuItem("BitCraft/Generate Color USS Files")]
        private static void Generate()
        {
            var folderDirectory = "Assets/_Project/Scripts/UI/Styles";
            using (TextWriter sw = File.CreateText(folderDirectory + "/background-color.uss"))
            {
                Generate(sw, "bg", "background-color");
            }
            using (TextWriter sw = File.CreateText(folderDirectory + "/border-color.uss"))
            {
                Generate(sw, "border", "border-color");
            }
            using (TextWriter sw = File.CreateText(folderDirectory + "/color.uss"))
            {
                Generate(sw, "text", "color");
            }
            using (TextWriter sw = File.CreateText(folderDirectory + "/tint-color.uss"))
            {
                Generate(sw, "tint", "-unity-background-image-tint-color", "--props-tint-color");
            }

            AssetDatabase.Refresh();
        }
    }
}