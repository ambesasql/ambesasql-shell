using System.Globalization;

namespace AmbesaSql.Shell.CommandLine;

/// <summary>
/// Reads the parameters of psql, short and long, --connection, -t/--table, which writes the rows in a table instead of their indented JSON, and
/// --admin, which enters by the admin entry of the server: each one once and with its value; --connection without
/// -h, -p, -d nor -U, -c without -f, --admin without -d nor -U, and the connection string as <see cref="ConnectionStringProblems"/> says.
/// </summary>
public static class ParametersParser
{
    private const string HOST = "--host";
    private const string PORT = "--port";
    private const string DATABASE = "--database";
    private const string USERNAME = "--username";
    private const string COMMAND = "--command";
    private const string FILE = "--file";
    private const string CONNECTION = "--connection";
    private const string TABLE = "--table";
    private const string TABLE_SHORT = "-t";
    private const string ADMIN = "--admin";

    private static readonly Dictionary<string, string> LongNameOf = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["-h"] = HOST, [HOST] = HOST, ["-p"] = PORT, [PORT] = PORT, ["-d"] = DATABASE, [DATABASE] = DATABASE, ["-U"] = USERNAME, [USERNAME] = USERNAME,
        ["-c"] = COMMAND, [COMMAND] = COMMAND, ["-f"] = FILE, [FILE] = FILE, [CONNECTION] = CONNECTION
    };

    public static Parameters Parse(IReadOnlyList<string> arguments)
    {
        Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
        bool help = false;
        bool version = false;
        bool table = false;
        bool admin = false;
        string? problem = null;
        int index = 0;
        while(index < arguments.Count && problem is null)
        {
            string argument = arguments[index];
            if(argument == "--help")
                help = true;
            else if(argument == "--version")
                version = true;
            else if((argument is TABLE_SHORT or TABLE && table) || (argument == ADMIN && admin))
                problem = $"The parameter {argument} is given twice.";
            else if(argument is TABLE_SHORT or TABLE)
                table = true;
            else if(argument == ADMIN)
                admin = true;
            else if(!LongNameOf.TryGetValue(argument, out string? name))
                problem = $"Unknown parameter {argument}.";
            else if(values.ContainsKey(name))
                problem = $"The parameter {argument} is given twice.";
            else if(index + 1 >= arguments.Count)
                problem = $"The parameter {argument} needs its value.";
            else
            {
                values[name] = arguments[index + 1];
                index++;
            }
            index++;
        }
        int? port = values.TryGetValue(PORT, out string? portText) ? PortOf(portText) : null;
        problem ??= CombinationProblem(values, admin) ?? (values.ContainsKey(PORT) && port is null ? $"The port {portText} is not a number from 1 to 65535." : null);
        return new Parameters
        {
            Host = values.GetValueOrDefault(HOST), Port = port, Database = values.GetValueOrDefault(DATABASE), Username = values.GetValueOrDefault(USERNAME),
            Command = values.GetValueOrDefault(COMMAND), FilePath = values.GetValueOrDefault(FILE), ConnectionString = values.GetValueOrDefault(CONNECTION),
            Table = table, Admin = admin, Help = help, Version = version, Problem = problem
        };
    }

    private static string? CombinationProblem(Dictionary<string, string> values, bool admin)
    {
        string? problem = null;
        if(values.ContainsKey(COMMAND) && values.ContainsKey(FILE))
            problem = "-c and -f do not go together: give the script one way.";
        else if(admin && values.ContainsKey(DATABASE))
            problem = "--admin does not go with -d: the admin entry has no database.";
        else if(values.TryGetValue(CONNECTION, out string? connection))
            problem = new[] { HOST, PORT, DATABASE, USERNAME }.Any(values.ContainsKey)
                ? "--connection does not go with -h, -p, -d nor -U: put them in the connection string (Host, Port, Database, Username)."
                : ConnectionStringProblems.Of(connection, admin);
        return problem;
    }

    private static int? PortOf(string text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int port) && port is >= 1 and <= 65535 ? port : null;
}
