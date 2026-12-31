namespace AmbesaSql.Shell.Hosting;

/// <summary>The exit codes of ambesasql: a script or the CI tell an SQL that fails from a server that is not there.</summary>
internal static class ExitCodes
{
    public const int SUCCEEDED = 0;
    public const int STATEMENT_FAILED = 1;
    public const int COULD_NOT_START = 2;
}
