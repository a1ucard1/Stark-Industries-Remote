using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

static class ProbeTests {
    sealed class Fragmented : MemoryStream {
        readonly int chunk;
        internal Fragmented(string text, int limit) : base(Encoding.ASCII.GetBytes(text)) { chunk = limit; }
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken token) {
            return Task.FromResult(Read(buffer, offset, Math.Min(chunk,count)));
        }
    }

    internal static void Run(Type setup) {
        const string key = "dGhlIHNhbXBsZSBub25jZQ=="; // RFC 6455 example
        const string proof = "Sec-WebSocket-Accept: s3pPLMBiTxaQ9kYGzzhZRbK+xOo=";
        const string head = "HTTP/1.1 101 Switching Protocols\r\nUpgrade: WebSocket\r\nConnection: keep-alive, Upgrade\r\n";
        const string good = head + proof + "\r\n\r\n";
        var method = setup.GetMethod("IsWebSocketUpgrade", BindingFlags.Static | BindingFlags.NonPublic);
        Action<string,int,bool> check = (text,chunk,expected) => {
            using (var stream = new Fragmented(text, chunk)) {
                var response = (Task<bool>)method.Invoke(null, new object[] {stream,key});
                if (response.GetAwaiter().GetResult() != expected)
                    throw new Exception("Unexpected WebSocket handshake verdict");
                if (stream.Position > 16384) throw new Exception("Exceeded handshake size limit");
            }
        };
        check(good, 1, true);
        check(good + "extra frame", 1024, true);
        check(good.Replace("101", "200"), 256, false);
        check(good.Replace("WebSocket\r\n","websocket2\r\n"), 256, false);
        check(good.Replace("keep-alive, Upgrade","keep-alive"), 256, false);
        check(good.Replace("s3pPL", "s3pPl"), 256, false);
        check(good.Replace(proof, ""), 256, false);
        check(good.Replace(proof, proof + "\r\n" + proof), 256, false);
        check(good.Replace(proof, "Sec-WebSocket-Protocol: any\r\n" + proof), 256, false);
        check(good.Replace(proof, "Sec-WebSocket-Extensions: any\r\n" + proof), 256, false);
        check(good.Substring(0, good.Length-1), 256, false);
        check(head + "X: " + new string('A', 16500) + "\r\n" + proof + "\r\n\r\n", 2048, false);
        Console.WriteLine("WebSocket upgrade validation passed 12 offline tests");
    }
}
