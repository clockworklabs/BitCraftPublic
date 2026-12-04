using System;
using System.Text.RegularExpressions;
using UnityEngine;

public static class StringUtils
{
    /// <summary>
    /// https://stackoverflow.com/questions/18153998/how-do-i-remove-all-html-tags-from-a-string-without-knowing-which-tags-are-in-it
    /// https://www.notion.so/clockworklabs/Sanitize-player-text-input-776195ca4b304ca386abf5e56a4ffb45?pvs=4
    /// 
    /// Input : <style=h1>Trimming Armor</style>
    /// Output : Trimming Armor
    /// 
    /// Input : <p>Trimming Armor</p>
    /// Output : <p>Trimming Armor</p>
    /// 
    /// Input : <h1 style="background-color:powderblue;">This is a heading</h1>
    /// Output : This is a heading</h1>
    /// </summary>

    // Max Lengths are defined in the ticket 'Sanitize player text input'
    // Link: https://www.notion.so/clockworklabs/Sanitize-player-text-input-776195ca4b304ca386abf5e56a4ffb45
    public const int LENGTH_CHAT = 250;
    public const int LENGTH_USERNAME = 16;
    public const int LENGTH_CLAIM_NAME = 35;
    public const int LENGTH_BUILDNIG_NICKNAME = 35;
    public const string PATTERN_ALPHANUMERIC_SPACE = "[^ a-zA-Z0-9_]+";
    public const string PATTERN_ALLOW_ALL = "";

    public static string SanitizeUserInputs(string input, int maxLength, string pattern = PATTERN_ALPHANUMERIC_SPACE)
    {
        // Basic trim
        input = input.Trim();

        // Strip HTML
        // - https://stackoverflow.com/questions/18153998/how-do-i-remove-all-html-tags-from-a-string-without-knowing-which-tags-are-in-it
        string strippedHTML = Regex.Replace(input, "<.*?style.*?>", string.Empty, RegexOptions.Compiled);

        // Allow alphanumeric only
        // - https://stackoverflow.com/questions/3210393/how-do-i-remove-all-non-alphanumeric-characters-from-a-string-except-dash
        string alphanumeric = string.IsNullOrWhiteSpace(pattern) ? strippedHTML : Regex.Replace(strippedHTML, pattern, "", RegexOptions.Compiled);
        alphanumeric = alphanumeric.Trim();

        // max length
        maxLength = Mathf.Min(alphanumeric.Length, maxLength);

        return alphanumeric.Substring(0, maxLength);
    }
    public static string SplitAtCapitals(string input)
    {
        return string.IsNullOrEmpty(input) ? input : Regex.Replace(input, @"(?<!^)(?=[A-Z])", " ");
    }
}