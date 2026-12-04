using System.Text.RegularExpressions;

namespace ApiServer;

public static class EmailUtil
{
    private static readonly Regex EmailRegex = new(@"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static bool IsValid(string email) => EmailRegex.IsMatch(email);
}