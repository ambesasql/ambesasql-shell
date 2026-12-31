namespace AmbesaSql.Shell.CommandLine;

/// <summary>What the command line of ambesasql gives, or the <see cref="Problem"/> that stops it before connecting.</summary>
public sealed class Parameters
{
    public string? Host { get; init; }

    public int? Port { get; init; }

    public string? Database { get; init; }

    public string? Username { get; init; }

    public string? Command { get; init; }

    public string? FilePath { get; init; }

    public string? ConnectionString { get; init; }

    /// <summary>The rows of the script in a table instead of their indented JSON.</summary>
    public bool Table { get; init; }

    /// <summary>Whether it enters by the admin entry of the server, as its admin without a database.</summary>
    public bool Admin { get; init; }

    public bool Help { get; init; }

    public bool Version { get; init; }

    public string? Problem { get; init; }

    public bool HasConnectionParameters => Host is not null || Port is not null || Database is not null || Username is not null || ConnectionString is not null;

    public bool HasScript => Command is not null || FilePath is not null;
}
