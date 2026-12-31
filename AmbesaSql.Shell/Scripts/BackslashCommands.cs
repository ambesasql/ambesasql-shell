using System.Data.Common;

namespace AmbesaSql.Shell.Scripts;

/// <summary>
/// The commands of the console, only what SQL does not do: \end sends, with its rows in a table after --table or -t
/// (an unknown option sends nothing and keeps what was written), \q quits, \c enters another database and
/// maybe as another user, keeping the session before when it cannot (not by the admin entry, which has no database), \i runs a file and \? lists them. Any other is a warning that points to \?.
/// </summary>
internal static class BackslashCommands
{
    private static readonly string[] DatabaseKeys = ["Database", "Initial Catalog"];
    private static readonly string[] UserKeys = ["Username", "User ID"];

    /// <summary>True when the console quits.</summary>
    public static async Task<bool> RunAsync(string line, InteractiveLoop loop)
    {
        string[] words = line.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        string argument = words.Length > 1 ? words[1] : string.Empty;
        Task<bool> command = words[0] switch
        {
            @"\end" when argument.Length == 0 => GoOnAfterAsync(loop.SendGatheredAsync(false)),
            @"\end" when argument is "--table" or "-t" => GoOnAfterAsync(loop.SendGatheredAsync(true)),
            @"\end" => GoOnAfter(loop.Terminal.Error, $"Unknown option {argument} of \\end: \\end sends the rows in JSON, and \\end --table (or -t) in a table."),
            @"\q" => Task.FromResult(true),
            @"\c" when loop.CurrentSession.IsAdminEntry && argument.Length > 0 =>
                GoOnAfter(loop.Terminal.Error, @"\c with a database does not work by the admin entry, which has none: \c alone enters it again; \q, and ambesasql without --admin."),
            @"\c" => GoOnAfterAsync(ReconnectAsync(argument, loop)),
            @"\i" => GoOnAfterAsync(RunFileAsync(argument, loop)),
            @"\?" => GoOnAfter(loop.Terminal.Output, Help.COMMANDS),
            _ => GoOnAfter(loop.Terminal.Error, $"Unknown command {words[0]}: \\? lists the commands.")
        };
        bool quit = await command;
        return quit;
    }

    private static async Task<bool> GoOnAfterAsync(Task work)
    {
        await work;
        return false;
    }

    private static Task<bool> GoOnAfter(TextWriter writer, string text)
    {
        writer.WriteLine(text);
        return Task.FromResult(false);
    }

    /// <summary>\c alone enters again as the same user in the current database, or by the admin entry with --admin.</summary>
    private static async Task ReconnectAsync(string argument, InteractiveLoop loop)
    {
        string[] names = argument.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if(names.Length > 2)
        {
            loop.Terminal.Error.WriteLine(@"Write \c database [user], or \c alone to enter again.");
        }
        else
        {
            DbConnectionStringBuilder connection = new DbConnectionStringBuilder { ConnectionString = loop.CurrentSession.Connection.ConnectionString };
            string? database = names.Length > 0 ? names[0] : loop.CurrentSession.CurrentDatabase;
            if(database is null)
                Remove(connection, DatabaseKeys);
            else
                Replace(connection, DatabaseKeys, database);
            if(names.Length == 2)
                Replace(connection, UserKeys, names[1]);
            connection["Password"] = loop.Terminal.ReadPassword(loop.CurrentSession.IsAdminEntry ? ConnectionQuestions.AdminPasswordQuestionOf(connection) : "Password");
            Session? opened = await Connector.ConnectAsync(connection, loop.Terminal);
            if(opened is not null)
                await loop.SwitchToAsync(opened);
        }
    }

    private static async Task RunFileAsync(string path, InteractiveLoop loop)
    {
        if(loop.IsDisconnected)
        {
            loop.Terminal.Error.WriteLine(@"Disconnected: the file was not run. \c reconnects, \q quits.");
        }
        else
        {
            string? script = ScriptFile.Read(path, loop.Terminal);
            if(script is not null)
                await loop.RunAsync(script, false);
        }
    }

    private static void Remove(DbConnectionStringBuilder connection, string[] keys)
    {
        foreach(string key in keys)
        {
            connection.Remove(key);
        }
    }

    private static void Replace(DbConnectionStringBuilder connection, string[] keys, string value)
    {
        foreach(string key in keys)
        {
            connection.Remove(key);
        }
        connection[keys[0]] = value;
    }
}
