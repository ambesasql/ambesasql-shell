using System.Data.Common;

namespace AmbesaSql.Shell.Connections;

/// <summary>
/// Opens the session of the console. A certificate nobody vouches for shows its fingerprint and, when the input is the
/// console and the user trusts it, is pinned with Certificate Fingerprint and tried again; any other error of the connection is written with its
/// SQLSTATE, without trying again, as psql does. Null when it did not connect.
/// </summary>
internal static class Connector
{
    private const string FINGERPRINT_KEY = "Certificate Fingerprint";

    public static async Task<Session?> ConnectAsync(DbConnectionStringBuilder connection, Terminal terminal)
    {
        Session? session = null;
        try
        {
            session = await Session.OpenAsync(connection);
        }
        catch(UntrustedCertificateException untrusted) when (untrusted.Fingerprint is string fingerprint && terminal.InputIsConsole)
        {
            terminal.Output.WriteLine($"The certificate of the server is not trusted by this system. Its SHA-256 fingerprint: {fingerprint}");
            terminal.Output.WriteLine("Check it is the one of the server: setup, its installer and its log show it (in Docker, docker logs).");
            if(terminal.AskYesNo("Trust it for this session?"))
            {
                connection[FINGERPRINT_KEY] = fingerprint;
                terminal.Output.WriteLine($"Not to be asked again, give it in --connection \"...;{FINGERPRINT_KEY}={fingerprint}\".");
                session = await ConnectAsync(connection, terminal);
            }
            else
            {
                WriteFailure(untrusted, terminal);
            }
        }
        catch(UntrustedCertificateException untrusted)
        {
            WriteFailure(untrusted, terminal);
            terminal.Error.WriteLine($"If it is the certificate of the server, pin it: --connection \"Host=...;Username=...;{FINGERPRINT_KEY}={untrusted.Fingerprint}\".");
        }
        catch(AmbesaSqlException failed)
        {
            WriteFailure(failed, terminal);
        }
        return session;
    }

    public static void WriteFailure(AmbesaSqlException failed, Terminal terminal) =>
        terminal.Error.WriteLine($"ERROR {failed.SqlState}: {failed.Message}");
}
