using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using Npgsql;

namespace MaiqueBarber.Api.Data;

internal static class DatabaseTlsProbe
{
    // Diagnostic handshake only: no PostgreSQL startup message or credentials are sent.
    public static async Task LogAsync(string? connection, ILogger logger)
    {
        if (string.IsNullOrEmpty(connection)) return;
        try
        {
            var options = new NpgsqlConnectionStringBuilder(connection);
            if (options.Host is not { } host || !host.EndsWith(".pooler.supabase.com", StringComparison.OrdinalIgnoreCase))
                return;

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var client = new TcpClient();
            await client.ConnectAsync(host, options.Port, timeout.Token);
            using var stream = client.GetStream();
            await stream.WriteAsync(new byte[] { 0, 0, 0, 8, 4, 210, 22, 47 }, timeout.Token);
            var reply = new byte[1];
            await stream.ReadExactlyAsync(reply, timeout.Token);
            if (reply[0] != (byte)'S') return;

            var caPath = options.RootCertificate ?? Environment.GetEnvironmentVariable("PGSSLROOTCERT");
            var caPresent = File.Exists(caPath);
            using var tls = new SslStream(stream, leaveInnerStreamOpen: true, (_, peer, chain, policyErrors) =>
            {
                var statuses = chain is null ? "none" : string.Join(",", chain.ChainStatus.Select(s => s.Status));
                var caStatus = "unavailable";
                if (caPresent && peer is not null)
                {
                    using var certificate = new X509Certificate2(peer);
                    using var customChain = new X509Chain();
                    customChain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
                    customChain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                    customChain.ChainPolicy.DisableCertificateDownloads = true;
                    customChain.ChainPolicy.CustomTrustStore.ImportFromPemFile(caPath!);
                    if (chain is not null)
                        foreach (var element in chain.ChainElements.Cast<X509ChainElement>().Skip(1))
                            customChain.ChainPolicy.ExtraStore.Add(element.Certificate);
                    caStatus = customChain.Build(certificate)
                        ? "ok"
                        : string.Join(",", customChain.ChainStatus.Select(s => s.Status));
                }
                logger.LogWarning("Database TLS probe: policy={Policy}; systemChain={SystemChain}; suppliedCa={Ca}; suppliedChain={CustomChain}; peerSubject={Subject}; peerIssuer={Issuer}",
                    policyErrors, statuses, caPresent, caStatus, peer?.Subject, peer?.Issuer);
                return false;
            });
            try { await tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = host }, timeout.Token); }
            catch (AuthenticationException) { /* The diagnostic callback always closes the connection. */ }
        }
        catch (Exception ex)
        {
            logger.LogWarning("Database TLS probe did not complete: {ErrorType}", ex.GetType().Name);
        }
    }
}
