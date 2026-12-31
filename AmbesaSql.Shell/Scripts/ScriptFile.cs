namespace AmbesaSql.Shell.Scripts;

/// <summary>The script of a file, of -f or \i, in UTF-8; null, with the cause written, when it cannot be read.</summary>
internal static class ScriptFile
{
    public static string? Read(string path, Terminal terminal)
    {
        string? script = null;
        if(path.Length == 0)
        {
            terminal.Error.WriteLine("Which file? Give its path.");
        }
        else
        {
            try
            {
                script = File.ReadAllText(path);
            }
            catch(Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                terminal.Error.WriteLine($"The file {path} cannot be read: {unreadable.Message}");
            }
        }
        return script;
    }
}
