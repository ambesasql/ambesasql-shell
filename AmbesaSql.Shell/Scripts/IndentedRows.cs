using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace AmbesaSql.Shell.Scripts;

/// <summary>
/// The rows of a statement as the console writes them: their JSON indented with two spaces, the array of objects as the
/// engine gives it, with the related records and the arrays inside each row, and the texts without escaping what needs no escape (Àngels, not \u00C0ngels).
/// </summary>
public static class IndentedRows
{
    private static readonly JsonWriterOptions Indented = new JsonWriterOptions
    {
        Indented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static IReadOnlyList<string> Lines(string rowsJson)
    {
        using JsonDocument document = JsonDocument.Parse(rowsJson);
        using MemoryStream written = new MemoryStream();
        using(Utf8JsonWriter writer = new Utf8JsonWriter(written, Indented))
        {
            document.RootElement.WriteTo(writer);
        }
        return Encoding.UTF8.GetString(written.ToArray()).Split('\n');
    }

    public static int Count(string rowsJson)
    {
        using JsonDocument document = JsonDocument.Parse(rowsJson);
        return document.RootElement.GetArrayLength();
    }
}
