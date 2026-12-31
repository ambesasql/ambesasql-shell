using System.Data.Common;
using System.Globalization;

namespace AmbesaSql.Shell.Connections;

/// <summary>
/// The connection string of the client from the parameters and, when the input is the console, from questions:
/// without any parameter of the connection it asks the server, the port, the database and the user; with some, only the user if it is missing.
/// With --admin it asks nothing but the password, by the admin entry of the server, localhost unless -h says another, as dominus unless -U gives
/// the name the admin was given.
/// The password is always asked without showing it, or is the first line of a redirected input. Null, with the problem written, when it cannot be formed.
/// </summary>
internal static class ConnectionQuestions
{
    public const string DEFAULT_HOST = "localhost";
    public const int DEFAULT_PORT = 7151;
    public const string APPLICATION_NAME = "ambesasql/1.0";
    public const string ADMIN_ENTRY_KEY = "Admin Entry";
    private const string FACTORY_ADMIN_USER = "dominus";

    private static readonly string[] UserKeys = ["Username", "User ID"];

    /// <summary>The question for the password by the admin entry, with the name of the admin it enters as.</summary>
    public static string AdminPasswordQuestionOf(DbConnectionStringBuilder connection) =>
        $"Password of {connection[UserKeys.First(connection.ContainsKey)]}";

    public static DbConnectionStringBuilder? Ask(Parameters arguments, Terminal terminal)
    {
        DbConnectionStringBuilder connection = arguments.ConnectionString is string given
            ? new DbConnectionStringBuilder { ConnectionString = given }
            : FromParameters(arguments, terminal);
        if(arguments.Admin)
            MarkTheAdminEntry(connection);
        if(!UserKeys.Any(connection.ContainsKey) && terminal.InputIsConsole)
            connection["Username"] = terminal.Ask("User");
        DbConnectionStringBuilder? formed = null;
        string password = UserKeys.Any(connection.ContainsKey) ? terminal.ReadPassword(arguments.Admin ? AdminPasswordQuestionOf(connection) : "Password") : string.Empty;
        if(!UserKeys.Any(connection.ContainsKey))
        {
            terminal.Error.WriteLine("No user: with the input redirected ambesasql asks nothing, so give it with -U or Username in --connection.");
        }
        else if(password.Length == 0)
        {
            terminal.Error.WriteLine("No password: type it when it is asked, or, with the input redirected, give it as its first line.");
        }
        else
        {
            connection["Password"] = password;
            if(!connection.ContainsKey("Application Name"))
                connection["Application Name"] = APPLICATION_NAME;
            formed = connection;
        }
        return formed;
    }

    private static void MarkTheAdminEntry(DbConnectionStringBuilder connection)
    {
        connection[ADMIN_ENTRY_KEY] = "true";
        if(!UserKeys.Any(connection.ContainsKey))
            connection["Username"] = FACTORY_ADMIN_USER;
    }

    private static DbConnectionStringBuilder FromParameters(Parameters arguments, Terminal terminal)
    {
        DbConnectionStringBuilder connection = new DbConnectionStringBuilder();
        if(!arguments.HasConnectionParameters && !arguments.Admin && terminal.InputIsConsole)
        {
            connection["Host"] = terminal.Ask("Server", DEFAULT_HOST);
            connection["Port"] = terminal.Ask("Port", DEFAULT_PORT.ToString(CultureInfo.InvariantCulture));
            string database = terminal.Ask("Database (empty for none)");
            if(database.Length > 0)
                connection["Database"] = database;
        }
        else
        {
            connection["Host"] = arguments.Host ?? DEFAULT_HOST;
            connection["Port"] = (arguments.Port ?? DEFAULT_PORT).ToString(CultureInfo.InvariantCulture);
            if(arguments.Database is string database)
                connection["Database"] = database;
        }
        if(arguments.Username is string user)
            connection["Username"] = user;
        return connection;
    }
}
