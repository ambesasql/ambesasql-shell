using System.Reflection;

namespace AmbesaSql.Shell.Hosting;

/// <summary>The texts of --help, --version and \?.</summary>
internal static class Help
{
    public const string COMMANDS = """
        Commands, each alone on its line:
          \end                 sends what was written; its rows come in indented JSON
          \end --table         sends it with its rows in a table (also \end -t)
          \q                   quits, without sending what was written (also the end of the input)
          \c database [user]   enters another database, as another user if given, asking the password
          \c                   enters again in the current database, also after a disconnection
          \i file              runs the script of a file
          \?                   lists the commands
        """;

    public const string USAGE = """
        ambesasql: SQL against AmbesaSQL Server from the command line.

        Usage: ambesasql [parameters]

        Without parameters it asks the server, the port, the database and the user. The password is always asked
        without showing it, or is the first line of a redirected input; it never goes in the command line.

          -h, --host <server>        the server (localhost)
          -p, --port <port>          its port (7151)
          -d, --database <name>      the database the session starts with
          -U, --username <user>      the user
          -c, --command <script>     runs the script and ends
          -f, --file <file>          runs the script of the file and ends
              --connection <string>  a connection string of AmbesaSql.Client, without Password, instead of -h, -p, -d and -U;
                                     with Read Only=true in it the session reads and writes nothing
          -t, --table                the rows in a table instead of indented JSON, in the script or in every send
              --admin                enters by the admin entry of the server of this machine, as dominus without a database,
                                     also with every connection taken, to see the sessions and end them
                                     (ALTER SYSTEM KILL ALL SESSIONS); it asks only the password. If the
                                     administrator was renamed, give its name with -U
              --help                 this help
              --version              the version

        With -c, -f, or the script in the redirected input after the password, the exit code is 0 when every
        statement worked, 1 when one failed, and 2 when it could not start (a parameter, a file, the connection).

        """ + COMMANDS;

    public static string Version
    {
        get
        {
            Version version = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0);
            return $"ambesasql {version.ToString(3)}";
        }
    }
}
