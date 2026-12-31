using System.Text;

namespace AmbesaSql.Shell.Scripts;

/// <summary>
/// The interactive mode: it gathers the lines typed until \end and sends them in one ExecuteAsync, in a session that
/// goes on between sends, so BEGIN, USE and SET last. The prompt says the current database: database=> on the first line, database-> on the next.
/// A line that starts with \ is a command at any moment; the end of the input quits as \q. The rows go in indented JSON, or in a table with
/// \end --table, or in every send when the console started with -t. Disconnected, nothing is sent until \c.
/// </summary>
internal sealed class InteractiveLoop
{
    private const string NO_DATABASE = "ambesasql";
    private const string ADMIN_ENTRY = "admin";
    private const string DISCONNECTED = "disconnected";

    private readonly StringBuilder Gathered = new StringBuilder();
    private readonly Terminal ConsoleTerminal;
    private readonly bool TableByDefault;
    private readonly DisconnectionWatch Disconnection;

    public InteractiveLoop(Session startSession, Terminal terminal, bool tableByDefault)
    {
        ConsoleTerminal = terminal;
        TableByDefault = tableByDefault;
        CurrentSession = startSession;
        Disconnection = new DisconnectionWatch(terminal, PromptName);
        Disconnection.Watch(startSession);
    }

    public Session CurrentSession { get; private set; }

    public Terminal Terminal => ConsoleTerminal;

    public bool HasGathered => Gathered.Length > 0;

    public bool IsDisconnected => Disconnection.IsDisconnected;

    public async Task<int> RunAsync()
    {
        ConsoleTerminal.Output.WriteLine($"{Help.Version}: write SQL and send it with \\end alone on its line; \\? lists the commands, \\q quits.");
        bool quit = false;
        while(!quit)
        {
            Disconnection.WritePromptAndWait(HasGathered);
            string? line = ConsoleTerminal.ReadLine();
            Disconnection.LineRead();
            if(line is null)
            {
                ConsoleTerminal.Output.WriteLine();
                quit = true;
            }
            else if(line.Trim().StartsWith('\\'))
            {
                quit = await BackslashCommands.RunAsync(line.Trim(), this);
            }
            else
            {
                Gathered.AppendLine(line);
            }
        }
        await CurrentSession.DisposeAsync();
        return ExitCodes.SUCCEEDED;
    }

    /// <summary>The session of a \c that worked, in place of the one before, which is disposed.</summary>
    public async Task SwitchToAsync(Session opened)
    {
        Session previous = CurrentSession;
        CurrentSession = opened;
        Disconnection.Watch(opened);
        await previous.DisposeAsync();
    }

    public async Task SendGatheredAsync(bool asTable)
    {
        string script = Gathered.ToString();
        Gathered.Clear();
        if(IsDisconnected)
            ConsoleTerminal.Error.WriteLine(@"Disconnected: nothing was sent, and what was written is discarded. \c reconnects, \q quits.");
        else if(string.IsNullOrWhiteSpace(script))
            ConsoleTerminal.Output.WriteLine("Nothing to send.");
        else
            await RunAsync(script, asTable);
    }

    /// <summary>Runs a script and goes on after an error of the connection, which is written and leaves the console disconnected: the user can \c or \q.</summary>
    public async Task RunAsync(string script, bool asTable)
    {
        AmbesaSqlException? connectionFailure = null;
        try
        {
            await ScriptRunner.RunAsync(CurrentSession, script, ConsoleTerminal, asTable || TableByDefault);
        }
        catch(AmbesaSqlException failed)
        {
            Connector.WriteFailure(failed, ConsoleTerminal);
            connectionFailure = failed;
        }
        Disconnection.AfterScript(CurrentSession, connectionFailure);
    }

    private string PromptName(bool disconnected)
    {
        string name = CurrentSession.IsAdminEntry ? NO_DATABASE : CurrentSession.CurrentDatabase ?? NO_DATABASE;
        List<string> marks = new List<string>();
        if(CurrentSession.IsAdminEntry)
            marks.Add(ADMIN_ENTRY);
        if(disconnected)
            marks.Add(DISCONNECTED);
        return marks.Count == 0 ? name : $"{name}({string.Join(", ", marks)})";
    }
}
