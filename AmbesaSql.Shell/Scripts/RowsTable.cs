using System.Text.Json;

namespace AmbesaSql.Shell.Scripts;

/// <summary>
/// The rows of a statement as the console writes them: the columns in the order they appear, separated by " | " and as wide as their longest value;
/// a text as it is, NULL empty, a number or a boolean as its JSON, an object or an array as its compact JSON, and line breaks as spaces.
/// </summary>
public static class RowsTable
{
    private const string SEPARATOR = " | ";

    public static IReadOnlyList<string> Lines(string rowsJson)
    {
        using JsonDocument document = JsonDocument.Parse(rowsJson);
        List<JsonElement> rows = document.RootElement.EnumerateArray().Where(row => row.ValueKind == JsonValueKind.Object).ToList();
        List<string> columns = new List<string>();
        foreach(JsonElement row in rows)
        {
            foreach(JsonProperty column in row.EnumerateObject())
            {
                if(!columns.Contains(column.Name))
                    columns.Add(column.Name);
            }
        }
        List<string[]> cells = rows.Select(row => columns.Select(column => row.TryGetProperty(column, out JsonElement value) ? CellOf(value) : string.Empty).ToArray()).ToList();
        int[] widths = columns.Select((column, position) => Math.Max(column.Length, cells.Select(row => row[position].Length).DefaultIfEmpty(0).Max())).ToArray();
        List<string> lines = new List<string>();
        if(rows.Count > 0)
        {
            lines.Add(LineOf(columns.ToArray(), widths));
            lines.Add(string.Join("-+-", widths.Select(width => new string('-', width))));
            lines.AddRange(cells.Select(row => LineOf(row, widths)));
        }
        return lines;
    }

    private static string LineOf(string[] values, int[] widths) =>
        string.Join(SEPARATOR, values.Select((value, position) => value.PadRight(widths[position]))).TrimEnd();

    private static string CellOf(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null => string.Empty,
        JsonValueKind.String => value.GetString()!.ReplaceLineEndings(" "),
        _ => value.GetRawText().ReplaceLineEndings(" ")
    };
}
