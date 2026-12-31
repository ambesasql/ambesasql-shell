using System.Text;

namespace AmbesaSql.Shell.Hosting;

/// <summary>
/// ambesasql on the real console: a redirected input is read as UTF-8, whatever the code page of the console, and Ctrl+C cancels the script that runs
/// or, when none does, ends the console as always.
/// </summary>
internal static class Program
{
    public static async Task<int> Main(string[] arguments)
    {
        UseUtf8Output();
        TextReader input = Console.IsInputRedirected ? new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false)) : Console.In;
        Terminal terminal = new Terminal(input, Console.Out, Console.Error, !Console.IsInputRedirected, HiddenLine.Read);
        Console.CancelKeyPress += (sender, pressed) => pressed.Cancel = terminal.CancelRunningScript();
        int exitCode = await Startup.RunAsync(arguments, terminal);
        return exitCode;
    }

    private static void UseUtf8Output()
    {
        try
        {
            Console.OutputEncoding = new UTF8Encoding(false);
        }
        catch(IOException)
        {
            Console.Out.Flush();
        }
    }
}
