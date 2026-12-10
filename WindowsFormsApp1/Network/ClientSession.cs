using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace WindowsFormsApp1.Network
{
    /// <summary>One connected client (a reception desk or a doctor's room).</summary>
    internal sealed class ClientSession
    {
        private readonly TcpClient _tcp;

        // Several tasks may send to the same client at the same time (its own reply + a broadcast).
        // Two WriteAsync calls running together would mix their bytes and corrupt the stream,
        // so only one write is allowed at a time per client.
        private readonly SemaphoreSlim _writeLock = new SemaphoreSlim(1, 1);

        private volatile string _name = "(unknown)";

        public ClientSession(int id, TcpClient tcp)
        {
            Id = id;
            _tcp = tcp;
            Stream = tcp.GetStream();
            EndPoint = Convert.ToString(tcp.Client.RemoteEndPoint);
            ConnectedAt = DateTime.Now;
        }

        public int Id { get; }
        public NetworkStream Stream { get; }
        public string EndPoint { get; }
        public DateTime ConnectedAt { get; }
        public Task HandlerTask { get; set; }

        public string Name
        {
            get { return _name; }
            set { _name = value; }
        }

        public async Task SendAsync(string message, CancellationToken token)
        {
            await _writeLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                await MessageFraming.WriteMessageAsync(Stream, message, token).ConfigureAwait(false);
            }
            finally
            {
                _writeLock.Release();
            }
        }

        /// <summary>Closes the socket. A pending ReadAsync then ends with an exception.</summary>
        public void Close()
        {
            _tcp.Close();
        }

        public override string ToString()
        {
            return "#" + Id + "  " + Name + "   (" + EndPoint + ", since " + ConnectedAt.ToString("HH:mm:ss") + ")";
        }
    }
}
