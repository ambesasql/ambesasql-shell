using System.Data.Common;

namespace AmbesaSql.Shell.Hosting;

/// <summary>
/// What ambesasql does with its command line: the parameters and the script first, so a wrong one stops it before
/// connecting; then the connection, asking only when the input is the console; and then the script of -c, -f or the redirected input, with the exit
/// code of <see cref="ExitCodes"/>, or the interactive mode.
/// </summary>
public static class Startup
{
    public static async Task<int> RunAsync(string[] arguments, Terminal terminal)
    {
        Parameters parameters = ParametersParser.Parse(arguments);
        int exitCode = ExitCodes.COULD_NOT_START;
        if(parameters.Problem is string problem)
            terminal.Error.WriteLine($"{problem} ambesasql --help lists the parameters.");
        else if(parameters.Help)
            exitCode = Written(terminal, Help.USAGE);
        else if(parameters.Version)
            exitCode = Written(terminal, Help.Version);
        else
        {
            string? script = parameters.FilePath is string path ? ScriptFile.Read(path, terminal) : parameters.Command;
            bool scriptMissing = parameters.FilePath is not null && script is null;
            DbConnectionStringBuilder? connection = scriptMissing ? null : ConnectionQuestions.Ask(parameters, terminal);
            if(connection is not null && !terminal.InputIsConsole && !parameters.HasScript)
                script = terminal.ReadToEnd();
            Session? session = connection is null ? null : await Connector.ConnectAsync(connection, terminal);
            if(session is not null)
                exitCode = script is null ? await new InteractiveLoop(session, terminal, parameters.Table).RunAsync() : await RunScriptAsync(session, script, terminal, parameters.Table);
        }
        return exitCode;
    }

    private static async Task<int> RunScriptAsync(Session session, string script, Terminal terminal, bool asTable)
    {
        int exitCode;
        try
        {
            exitCode = await ScriptRunner.RunAsync(session, script, terminal, asTable) ? ExitCodes.SUCCEEDED : ExitCodes.STATEMENT_FAILED;
        }
        catch(AmbesaSqlException failed)
        {
            Connector.WriteFailure(failed, terminal);
            exitCode = ExitCodes.COULD_NOT_START;
        }
        finally
        {
            await session.DisposeAsync();
        }
        return exitCode;
    }

    private static int Written(Terminal terminal, string text)
    {
        terminal.Output.WriteLine(text);
        return ExitCodes.SUCCEEDED;
    }
}
