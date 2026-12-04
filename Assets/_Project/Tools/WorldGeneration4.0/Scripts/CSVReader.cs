using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text;

public class CSVReader
{
    static string SPLIT_RE = @",(?=(?:[^""]*""[^""]*"")*(?![^""]*""))";
    static char[] TRIM_CHARS = { '\"' };

    // Taken from this link, removed assumed parsing to ints and floats since to may inccorectly parse
    //https://bravenewmethod.com/2014/09/13/lightweight-csv-reader-for-unity/
    public static List<Dictionary<string, string>> ReadFile(string path) => ReadFile(path, out _);
    public static List<Dictionary<string, string>> ReadFile(string path, out string[] header) => ReadLines(File.ReadAllLines(path), out header);
    public static List<Dictionary<string, string>> Read(string text) => Read(text, out _);
    public static List<Dictionary<string, string>> Read(string text, out string[] header) => ReadLines(text.Split('\n'), out header);
    private static List<Dictionary<string, string>> ReadLines(string[] lines, out string[] header)
    {
        if (lines.Length <= 0)
        {
            header = null;
            return null;
        }

        var list = new List<Dictionary<string, string>>();
        header = Regex.Split(lines[0], SPLIT_RE);
        MakeHeadersUnique(header);

        if (lines.Length <= 1) return list;

        for (var i = 1; i < lines.Length; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var parsed = ParseCsvLine(lines[i], header);
            list.Add(parsed);
        }

        return list;
    }

    private static Dictionary<string, string> ParseCsvLine(string line, string[] headers)
    {
        int startIndex = 0;
        bool isInQuotedValue = false;
        Dictionary<string, string> r = new Dictionary<string, string>(headers.Length);
        int l = line.Length;
        int headerIndex = 0;
        for (int i = 0; i < l; i++)
        {
            char c = line[i];
            if (c == '"')
            {
                isInQuotedValue = !isInQuotedValue;
            }
            else if (c == ',' && !isInQuotedValue)
            {
                var header = headers[headerIndex];
                if (!r.ContainsKey(header))
                {
                    string val = line.Substring(startIndex, i - startIndex);
                    val = val.TrimStart(TRIM_CHARS).TrimEnd(TRIM_CHARS);//.Replace("\\", "");
                    r.Add(header, val);
                }

                startIndex = i + 1;
                headerIndex++;
            }
        }

        if (startIndex < l)
        {
            var header = headers[headerIndex];
            if (!r.ContainsKey(header))
            {
                string val = line.Substring(startIndex, l - startIndex);
                val = val.TrimStart(TRIM_CHARS).TrimEnd(TRIM_CHARS);//.Replace("\\", "");
                r.Add(header, val);
            }
        }

        // Happens if the last entry in a row is blank, we just need to add the last key
        if (r.Keys.Count == headers.Length - 1)
        {
            r.Add(headers[^1], null);
        }

        return r;
    }

    /// <summary>
    /// If any two headers have the same name, all clashing headers will be suffixed with a number starting from zero.
    /// For example [Name, Var, Name, Name] becomes [Name0, Var, Name1, Name2]
    /// </summary>
    public static void MakeHeadersUnique(string[] headers)
    {
        var clashes = headers.GroupBy(h => h).Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();
        if (clashes.Count == 0)
        {
            return;
        }

        var indices = new int[clashes.Count];
        for (var i = 0; i < headers.Length; i++)
        {
            var header = headers[i];
            var clashIndex = clashes.IndexOf(header);
            if (clashIndex > -1)
            {
                headers[i] += indices[clashIndex];
                indices[clashIndex]++;
            }
        }
    }

    //wrote the writer myself, open to suggestions (-Carter)
    public static string Write(string[] header, List<Dictionary<string, string>> data)
    {
        var csvBuilder = new StringBuilder();
        var rowBuilder = new StringBuilder();

        //HEADER
        foreach (var columnName in header)
        {
            if (rowBuilder.Length > 0)
            {
                rowBuilder.Append(",");
            }
            rowBuilder.Append(columnName);
        }
        csvBuilder.Append(rowBuilder.ToString());

        //ROWS
        foreach (var row in data)
        {
            rowBuilder.Clear();
            foreach (var columnName in header)
            {
                if (rowBuilder.Length > 0)
                {
                    rowBuilder.Append(",");
                }
                if (row.TryGetValue(columnName, out var cellData) && !string.IsNullOrWhiteSpace(cellData))
                {
                    rowBuilder.Append(cellData.Contains(',') || cellData.Contains('"') /*|| cellData.Contains('\'') || cellData.Contains('{') || cellData.Contains('}')*/ ? $"\"{cellData}\"" : cellData);
                }
            }
            csvBuilder.AppendLine();
            csvBuilder.Append(rowBuilder.ToString());
        }

        return csvBuilder.ToString();
    }

    public static void WriteFile(string path, List<Dictionary<string, string>> contents)
    {
        ReadFile(path, out var header);
        WriteFile(path, header, contents);
    }

    public static void WriteFile(string path, string[] header, List<Dictionary<string, string>> contents)
    {
        var csv = Write(header, contents);

        using var writer = new StreamWriter(path);
        writer.Write(csv);
    }
}