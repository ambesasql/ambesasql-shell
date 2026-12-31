using System.Data.Common;

namespace AmbesaSql.Shell.CommandLine;

/// <summary>
/// What the connection string of --connection cannot have: never a Password, which other processes and the
/// history would see, and with --admin neither a database, which the admin entry does not have, nor Admin Entry, which --admin puts.
/// The problem never repeats a value of the string.
/// </summary>
internal static class ConnectionStringProblems
{
    private static readonly string[] DatabaseKeys = ["Database", "Initial Catalog"];

    public static string? Of(string connection, bool admin)
    {
        string? problem;
        try
        {
            DbConnectionStringBuilder read = new DbConnectionStringBuilder { ConnectionString = connection };
            if(read.ContainsKey("Password"))
                problem = "The connection string of --connection has a Password: the password never goes in the command line, where other processes and the history see it. "
                    + "Leave it out: ambesasql asks it, or reads it from the first line of the input.";
            else if(admin && DatabaseKeys.Any(read.ContainsKey))
                problem = "--admin enters by the admin entry, which has no database: remove Database from the connection string.";
            else if(admin && read.ContainsKey("Admin Entry"))
                problem = "--admin already enters by the admin entry: remove Admin Entry from the connection string.";
            else
                problem = null;
        }
        catch(ArgumentException)
        {
            problem = "The connection string of --connection cannot be read: write it as Key=value pairs separated by ';'.";
        }
        return problem;
    }
}
