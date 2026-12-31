namespace AmbesaSql.Shell.Scripts;

/// <summary>
/// Whether the session of the interactive mode is disconnected: the client says it as soon as the server closes
/// the connection, and the warning is written then while a line is awaited, with the prompt again, or at the end of the script that is running.
/// A connection error of a send (a silent cut seen only when sending) also disconnects it, saying it is not known whether the server ran it.
/// Only \c leaves it, with another session.
/// </summary>
internal sealed class DisconnectionWatch(Terminal terminal, Func<bool, string> prompt)
{
    private const string WHAT_TO_DO = @"\c reconnects, \q quits.";
    private const string CUT_STATE_PREFIX = "08";

    private readonly Lock Writing = new Lock();
    private Session? Watched;
    private bool Disconnected;
    private bool WarningWritten;
    private bool WaitingForLine;
    private bool Gathering;
    private AmbesaSqlException? ClosingError;

    public bool IsDisconnected
    {
        get
        {
            bool disconnected;
            lock(Writing)
                disconnected = Disconnected;
            return disconnected;
        }
    }

    public void Watch(Session session)
    {
        lock(Writing)
        {
            Watched = session;
            Disconnected = false;
            WarningWritten = false;
            ClosingError = null;
        }
        session.WhenDisconnected(error => OnDisconnected(session, error));
        if(session.IsDisconnected)
            OnDisconnected(session, null);
    }

    public void WritePromptAndWait(bool gathering)
    {
        lock(Writing)
        {
            if(Disconnected && !WarningWritten)
                WriteWarning();
            Gathering = gathering;
            WritePrompt();
            WaitingForLine = true;
        }
    }

    public void LineRead()
    {
        lock(Writing)
            WaitingForLine = false;
    }

    /// <summary>After a script: <paramref name="failed"/> is the error of the connection it ended with, if any.</summary>
    public void AfterScript(Session session, AmbesaSqlException? failed)
    {
        lock(Writing)
        {
            bool cutWhileSending = failed is not null && (session.IsDisconnected || failed.SqlState.StartsWith(CUT_STATE_PREFIX, StringComparison.Ordinal));
            if(cutWhileSending && !WarningWritten)
            {
                Disconnected = true;
                WarningWritten = true;
                terminal.Error.WriteLine($"Disconnected from the server, which may or may not have run what was sent. {WHAT_TO_DO}");
            }
        }
    }

    private void OnDisconnected(Session session, AmbesaSqlException? error)
    {
        lock(Writing)
        {
            if(ReferenceEquals(session, Watched) && !Disconnected)
            {
                Disconnected = true;
                ClosingError = error;
                if(WaitingForLine)
                {
                    terminal.Output.WriteLine();
                    WriteWarning();
                    WritePrompt();
                }
            }
        }
    }

    private void WritePrompt() => terminal.Output.Write(prompt(Disconnected) + (Gathering ? "-> " : "=> "));

    private void WriteWarning()
    {
        WarningWritten = true;
        terminal.Error.WriteLine(ClosingError is null ? $"Disconnected from the server. {WHAT_TO_DO}"
            : $"Disconnected from the server: {ClosingError.Message} ({ClosingError.SqlState}). {WHAT_TO_DO}");
    }
}
