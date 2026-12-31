using System.Diagnostics;
using System.Globalization;

namespace AmbesaSql.Shell.Scripts;

/// <summary>
/// Sends a whole script in one ExecuteAsync and writes what each statement did, in its order: its rows in indented JSON or, when asked, in a table, its message, or its error with
/// its SQLSTATE to the error output, then its conditions (WARNING or NO DATA with their SQLSTATE); and at the end how many ran, how many failed and the time of the script. Ctrl+C cancels it meanwhile.
/// The errors of the connection are not of any statement, so they come out as exceptions.
/// </summary>
internal static class ScriptRunner
{
    /// <summary>True when every statement worked. With <paramref name="asTable"/>, the rows go in a table instead of their indented JSON.</summary>
    public static async Task<bool> RunAsync(Session session, string script, Terminal terminal, bool asTable)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        IReadOnlyList<SqlStatementResult> results;
        try
        {
            results = await session.ExecuteAsync(script, terminal.StartScript());
        }
        finally
        {
            terminal.EndScript();
        }
        elapsed.Stop();
        foreach(SqlStatementResult result in results)
        {
            Write(result, terminal, asTable);
        }
        int failed = results.Count(result => !result.Succeeded);
        terminal.Output.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"{Counted(results.Count, "statement")}, {failed} failed, in {elapsed.Elapsed.TotalSeconds:F2} s"));
        return failed == 0;
    }

    private static void Write(SqlStatementResult result, Terminal terminal, bool asTable)
    {
        if(!result.Succeeded)
        {
            terminal.Error.WriteLine($"ERROR {result.Error?.SqlState} in statement {result.Position}: {result.Message}");
        }
        else if(result.RowsJson is string rows)
        {
            foreach(string line in asTable ? RowsTable.Lines(rows) : IndentedRows.Lines(rows))
            {
                terminal.Output.WriteLine(line);
            }
            terminal.Output.WriteLine($"({Counted(IndentedRows.Count(rows), "row")})");
        }
        else
        {
            terminal.Output.WriteLine(result.Message);
        }
        foreach(SqlStatementCondition condition in result.Conditions)
        {
            terminal.Output.WriteLine($"{(condition.SqlState.StartsWith("01", StringComparison.Ordinal) ? "WARNING" : "NO DATA")} {condition.SqlState}: {condition.Message}");
        }
    }

    private static string Counted(int count, string noun) => count == 1 ? $"1 {noun}" : $"{count} {noun}s";
}
