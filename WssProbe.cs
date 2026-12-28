using System;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

partial class Setup {
    // ClientWebSocket in .NET Framework relies on Windows 8+ APIs.
    // Probe the same two HTTPS upgrades without installing or starting RustDesk.
    public static async Task Probe() {
        foreach (var path in new[] { "/ws/id", "/ws/relay" }) await CheckEndpoint(Host,path).ConfigureAwait(false);
    }

    static async Task CheckEndpoint(string target,string path) {
            try {
                using (var tcp = new TcpClient(AddressFamily.InterNetworkV6))
                using (var timeout = new CancellationTokenSource()) {
                    var deadline = Task.Delay(10000, timeout.Token);
                    var check = ProbeEndpoint(tcp, target, path);
                    if (await Task.WhenAny(check, deadline).ConfigureAwait(false) != check) {
                        // Closing the socket interrupts outstanding reads, including TLS.
                        ObserveAfterTimeout(check);
                        throw new TimeoutException(T("Connection timed out.", "Zeitlimit erreicht.",
                            "Время ожидания истекло."));
                    }
                    timeout.Cancel();
                    await check.ConfigureAwait(false);
                }
            } catch (Exception ex) {
                string message = T("WSS failed. Check IPv6, DNS and the certificate.",
                    "WSS fehlgeschlagen. IPv6, DNS und Zertifikat prüfen.",
                    "Ошибка WSS. Проверьте IPv6, DNS и сертификат.");
                throw new Exception(message + Environment.NewLine + "wss://" + Host + path +
                    Environment.NewLine + ex.GetBaseException().Message, ex);
            }
    }

    static void ObserveAfterTimeout(Task work) {
        work.ContinueWith(t => { t.Exception.Handle(e => true); }, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
    }

    static async Task ProbeEndpoint(TcpClient tcp, string target, string path) {
        await tcp.ConnectAsync(target, 443).ConfigureAwait(false);
        using (var tls = new SslStream(tcp.GetStream(), false)) {
            await tls.AuthenticateAsClientAsync(Host, null, SslProtocols.Tls12,
                ServicePointManager.CheckCertificateRevocationList).ConfigureAwait(false);

            var nonce = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(nonce);
            string key = Convert.ToBase64String(nonce);
            byte[] request = Encoding.ASCII.GetBytes("GET " + path + " HTTP/1.1\r\nHost: " + Host +
                "\r\nConnection: Upgrade\r\nUpgrade: websocket\r\nSec-WebSocket-Version: 13\r\n" +
                "Sec-WebSocket-Key: " + key + "\r\n\r\n");
            await tls.WriteAsync(request, 0, request.Length).ConfigureAwait(false);
            if (!await IsWebSocketUpgrade(tls, key).ConfigureAwait(false))
                throw new InvalidDataException(T("Invalid WebSocket handshake.",
                    "Ungültige WebSocket-Antwort.", "Недействительный ответ WebSocket."));
        }
    }

    static async Task<bool> IsWebSocketUpgrade(Stream stream, string key) {
        byte[] response = new byte[16384];
        int used = 0;
        while (used < response.Length) {
            int read = await stream.ReadAsync(response, used, response.Length - used).ConfigureAwait(false);
            if (read == 0) return false;
            int start = Math.Max(0, used - 3);
            used += read;
            for (int i = start; i <= used - 4; i++) {
                if (response[i] == 13 && response[i+1] == 10 && response[i+2] == 13 && response[i+3] == 10)
                    return ValidUpgradeHeaders(Encoding.ASCII.GetString(response, 0, i), key);
            }
        }
        return false;
    }

    static bool ValidUpgradeHeaders(string raw, string key) {
        var lines = raw.Split(new[] { "\r\n" }, StringSplitOptions.None);
        if (!lines[0].StartsWith("HTTP/1.1 101 ", StringComparison.Ordinal)) return false;
        bool upgrade = false, connection = false;
        string accept = null;
        for (int i = 1; i < lines.Length; i++) {
            var line = lines[i];
            int colon = line.IndexOf(':');
            if (colon < 1 || line.IndexOfAny(new[] {'\r','\n','\0'}) >= 0 ||
                line.Substring(0,colon).IndexOfAny(new[] {' ','\t'}) >= 0) return false;
            string name = line.Substring(0,colon).ToLowerInvariant();
            string value = line.Substring(colon + 1).Trim(' ', '\t');
            switch (name) {
                case "upgrade":
                    upgrade |= HasUpgradeToken(value, "websocket");
                    break;
                case "connection":
                    connection |= HasUpgradeToken(value, "upgrade");
                    break;
                case "sec-websocket-accept":
                    if (accept != null) return false;
                    accept = value;
                    break;
                case "sec-websocket-protocol":
                case "sec-websocket-extensions":
                    return false; // Neither was offered.
            }
        }
        if (!connection || !upgrade || accept == null) return false;
        // RFC 6455 section 4.1 mandates this exact handshake response.
        byte[] challenge = Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11");
        using (var sha = SHA1.Create())
            return accept == Convert.ToBase64String(sha.ComputeHash(challenge));
    }

    static bool HasUpgradeToken(string values, string required) {
        foreach (string value in values.Split(','))
            if (value.Trim(' ', '\t').Equals(required, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
}
