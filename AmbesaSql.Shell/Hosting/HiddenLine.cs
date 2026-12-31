using System.Text;

namespace AmbesaSql.Shell.Hosting;

/// <summary>A line typed at the console without showing it, for a password, as HiddenConsoleInput of the server.</summary>
internal static class HiddenLine
{
    public static string Read()
    {
        StringBuilder line = new StringBuilder();
        ConsoleKeyInfo key = Console.ReadKey(intercept: true);
        while(key.Key != ConsoleKey.Enter)
        {
            if(key.Key == ConsoleKey.Backspace && line.Length > 0)
                line.Length--;
            else if(!char.IsControl(key.KeyChar))
                line.Append(key.KeyChar);
            key = Console.ReadKey(intercept: true);
        }
        return line.ToString();
    }
}
