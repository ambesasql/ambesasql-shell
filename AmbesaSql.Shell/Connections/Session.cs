using System.Data.Common;
using AmbesaSql.Client.Sessions;

namespace AmbesaSql.Shell.Connections;

/// <summary>
/// The one session of the console on the server, opened in the act by OpenAsync, with the connection string that
/// opened it, for \c, and the current database, which starts as the one of the string and changes with a USE that works.
/// </summary>
internal sealed class Session : IAsyncDisposable
{
    private const string USING_DATABASE_MESSAGE_PREFIX = "Using database ";
    private static readonly string[] DatabaseKeys = ["Database", "Initial Catalog"];

    private readonly AmbesaSqlClient Client;
    private readonly IDatabaseSession DatabaseSession;

    private Session(DbConnectionStringBuilder connection, AmbesaSqlClient client, IDatabaseSession session)
    {
        Connection = connection;
        Client = client;
        DatabaseSession = session;
        IsAdminEntry = connection.TryGetValue(ConnectionQuestions.ADMIN_ENTRY_KEY, out object? adminEntry) && string.Equals(adminEntry?.ToString(), "true", StringComparison.OrdinalIgnoreCase);
        CurrentDatabase = DatabaseKeys.Where(connection.ContainsKey).Select(key => connection[key].ToString()).FirstOrDefault();
    }

    public DbConnectionStringBuilder Connection { get; }

    public string? CurrentDatabase { get; private set; }

    /// <summary>Whether it entered by the admin entry of the server, which has no database and only administers.</summary>
    public bool IsAdminEntry { get; }

    public static async Task<Session> OpenAsync(DbConnectionStringBuilder connection)
    {
        AmbesaSqlClient client = new AmbesaSqlClient(connection.ConnectionString);
        Session opened;
        try
        {
            opened = new Session(connection, client, await client.OpenAsync());
        }
        catch
        {
            await client.DisposeAsync();
            throw;
        }
        return opened;
    }

    /// <summary>Whether the server closed its connection, or it was cut.</summary>
    public bool IsDisconnected => ((ISessionDisconnection)DatabaseSession).IsDisconnected;

    /// <summary>Calls <paramref name="disconnected"/>, on a thread of the pool, with the error that closed the connection when the server closes it or it is cut.</summary>
    public void WhenDisconnected(Action<AmbesaSqlException> disconnected) =>
        ((ISessionDisconnection)DatabaseSession).Disconnected += (sender, arguments) => disconnected(arguments.Error);

    public async Task<IReadOnlyList<SqlStatementResult>> ExecuteAsync(string script, CancellationToken cancellation)
    {
        IReadOnlyList<SqlStatementResult> results = await DatabaseSession.ExecuteAsync(script, null, cancellation);
        foreach(SqlStatementResult result in results)
        {
            if(result.Succeeded && result.Kind == SqlStatementKind.UseDatabase && result.Message.StartsWith(USING_DATABASE_MESSAGE_PREFIX, StringComparison.Ordinal))
                CurrentDatabase = result.Message[USING_DATABASE_MESSAGE_PREFIX.Length..];
        }
        return results;
    }

    public async ValueTask DisposeAsync()
    {
        await DatabaseSession.DisposeAsync();
        await Client.DisposeAsync();
    }
}
