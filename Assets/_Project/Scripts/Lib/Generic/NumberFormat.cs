public class NumberFormat
{
    public static string ToDisplay(int number)
    {
        var display = "";
        if (number <= 0)
        {
            display = "";
        }
        else if (number < 100_000)
        {
            // 1 - 99999
            display = number.ToString();
        }
        else if (number < 10_000_000)
        {
            // 100K - 9999K
            var truncated = number / 1_000;
            display = truncated + "K";
        }
        else
        {
            // 10M - 9999M
            var truncated = number / 1_000_000;
            display = truncated + "M";
        }

        return display;
    }
}