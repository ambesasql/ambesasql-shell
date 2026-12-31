namespace AmbesaSql.Shell.Hosting;

/// <summary>
/// Where the console reads and writes: the real console in <see cref="Program"/>, the user of a test in the tests. It asks only when the input is the
/// console; the password is read without showing it, or as the next line of a redirected input. Ctrl+C cancels the script that is running.
/// </summary>
public sealed class Terminal(TextReader input, TextWriter output, TextWriter error, bool inputIsConsole, Func<string?> readHiddenLine)
{
    private CancellationTokenSource? RunningScript;

    public TextWriter Output => output;

    public TextWriter Error => error;

    public bool InputIsConsole => inputIsConsole;

    public string? ReadLine() => input.ReadLine();

    public string ReadToEnd() => input.ReadToEnd();

    public string Ask(string question)
    {
        output.Write($"{question}: ");
        string answer = input.ReadLine() ?? string.Empty;
        return answer.Trim();
    }

    public string Ask(string question, string defaultValue)
    {
        string answer = Ask($"{question} [{defaultValue}]");
        return answer.Length == 0 ? defaultValue : answer;
    }

    public bool AskYesNo(string question)
    {
        string answer = Ask($"{question} (y/N)").ToLowerInvariant();
        return answer is "y" or "yes";
    }

    public string ReadPassword(string question)
    {
        string password;
        if(inputIsConsole)
        {
            output.Write($"{question}: ");
            password = readHiddenLine() ?? string.Empty;
            output.WriteLine();
        }
        else
        {
            password = input.ReadLine() ?? string.Empty;
        }
        return password;
    }

    public CancellationToken StartScript()
    {
        CancellationTokenSource running = new CancellationTokenSource();
        Interlocked.Exchange(ref RunningScript, running)?.Dispose();
        return running.Token;
    }

    public void EndScript() => Interlocked.Exchange(ref RunningScript, null)?.Dispose();

    /// <summary>Cancels the script that is running and says so; false when none is, so Ctrl+C ends the console as always.</summary>
    public bool CancelRunningScript()
    {
        bool cancelled = false;
        CancellationTokenSource? running = Volatile.Read(ref RunningScript);
        if(running is not null)
        {
            try
            {
                running.Cancel();
                cancelled = true;
            }
            catch(ObjectDisposedException)
            {
                cancelled = false;
            }
        }
        return cancelled;
    }
}
