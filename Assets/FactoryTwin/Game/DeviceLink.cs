using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FactoryTwin.Simulation;
using UnityEngine;

namespace FactoryTwin
{
    // Socket worker owns the connection. Only immutable complete snapshots cross into the player loop.
    public sealed class DeviceLink : IDisposable
    {
        readonly CancellationTokenSource shutdown = new CancellationTokenSource();
        readonly Task worker;
        Telemetry newest;
        string outgoing;
        int sequence;
        volatile bool connected;

        public bool Connected => connected;
        public int Sent => sequence;

        public DeviceLink() { worker = Task.Run(() => Connect(shutdown.Token)); }

        public Telemetry Read() => Interlocked.Exchange(ref newest, null);

        public bool Request(string action, int value)
        {
            if (!connected) return false;
            var command = new Command { Protocol = Command.Version, Action = action, Sequence = sequence + 1, Value = value };
            if (Interlocked.CompareExchange(ref outgoing, JsonUtility.ToJson(command), null) != null) return false;
            sequence++;
            return true;
        }

        async Task Connect(CancellationToken token)
        {
            var address = new Uri(Command.Endpoint);
            var buffer = new byte[32768];
            while (!token.IsCancellationRequested)
            {
                try
                {
                    using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
                    using (var socket = new ClientWebSocket())
                    {
                        timeout.CancelAfter(2800);
                        socket.Options.Proxy = null;
                        await socket.ConnectAsync(address, timeout.Token).ConfigureAwait(false);
                        while (socket.State == WebSocketState.Open && !token.IsCancellationRequested)
                        {
                            int bytes = 0;
                            WebSocketReceiveResult msg;
                            do
                            {
                                if (bytes == buffer.Length) throw new InvalidDataException();
                                msg = await socket.ReceiveAsync(new ArraySegment<byte>(buffer, bytes, buffer.Length - bytes), timeout.Token).ConfigureAwait(false);
                                if (msg.MessageType != WebSocketMessageType.Text) throw new InvalidDataException();
                                bytes += msg.Count;
                            }
                            while (!msg.EndOfMessage);
                            var packet = JsonUtility.FromJson<Telemetry>(Encoding.UTF8.GetString(buffer, 0, bytes));
                            if (packet == null || !packet.IsValid()) throw new InvalidDataException();
                            timeout.CancelAfter(2300);
                            Interlocked.Exchange(ref newest, packet);
                            connected = true;
                            string request = Interlocked.Exchange(ref outgoing, null);
                            if (request == null) continue;
                            var encoded = new ArraySegment<byte>(Encoding.UTF8.GetBytes(request));
                            await socket.SendAsync(encoded, WebSocketMessageType.Text, true, timeout.Token).ConfigureAwait(false);
                        }
                    }
                }
                catch (Exception ex) when (ex is WebSocketException || ex is IOException || ex is InvalidDataException ||
                                           ex is OperationCanceledException || ex is ArgumentException)
                {
                    // Retain the last valid snapshot. A command is never replayed on a new connection.
                }
                finally
                {
                    connected = false;
                    Interlocked.Exchange(ref outgoing, null);
                }
                try { await Task.Delay(1200, token).ConfigureAwait(false); }
                catch (OperationCanceledException) { break; }
            }
        }

        public void Dispose()
        {
            shutdown.Cancel();
            worker.ContinueWith(task => shutdown.Dispose(), TaskScheduler.Default);
        }
    }
}
