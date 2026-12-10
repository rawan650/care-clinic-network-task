using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace CareClinicClient
{
    /// <summary>
    /// TCP client used by a reception desk or a doctor's room.
    /// Keeps ONE connection open, receives messages in a continuous async loop
    /// and raises events (on a worker thread) for every message and for the disconnection.
    /// </summary>
    internal sealed class ClinicClient
    {
        private readonly object _stateLock = new object();   // protects the fields below

        private TcpClient _tcp;
        private NetworkStream _stream;
        private CancellationTokenSource _cts;
        private SemaphoreSlim _writeLock;     // one write at a time on the stream
        private Task _receiveTask;

        public event Action<string[]> MessageReceived;   // raised on a worker thread
        public event Action<string> Disconnected;        // raised on a worker thread

        public bool IsConnected
        {
            get { lock (_stateLock) return _tcp != null; }
        }

        // =====================================================================
        // Connect
        // =====================================================================

        public async Task ConnectAsync(string host, int port, string clientName, int timeoutMs)
        {
            if (IsConnected) throw new InvalidOperationException("Already connected.");

            TcpClient tcp = new TcpClient();
            try
            {
                Task connectTask = tcp.ConnectAsync(host, port);
                Task finished = await Task.WhenAny(connectTask, Task.Delay(timeoutMs));
                if (finished != connectTask)
                {
                    // Observe the late result so it is not reported as an unobserved exception.
                    _ = connectTask.ContinueWith(t => { var ignored = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
                    throw new TimeoutException("The server did not answer within " + (timeoutMs / 1000) + " seconds.");
                }
                await connectTask;   // rethrows SocketException (server not running, wrong address...)
            }
            catch
            {
                tcp.Close();
                throw;
            }

            CancellationTokenSource cts = new CancellationTokenSource();
            lock (_stateLock)
            {
                _tcp = tcp;
                _stream = tcp.GetStream();
                _cts = cts;
                _writeLock = new SemaphoreSlim(1, 1);
                _receiveTask = ReceiveLoopAsync(tcp, _stream, cts.Token);
            }

            await SendAsync(Protocol.Build(Protocol.Hello, clientName));
        }

        // =====================================================================
        // Continuous receive loop
        // =====================================================================

        private async Task ReceiveLoopAsync(TcpClient tcp, NetworkStream stream, CancellationToken token)
        {
            string reason = "Disconnected.";
            bool serverSaidBye = false;
            using (token.Register(tcp.Close))   // Disconnect() -> close the socket -> ReadAsync ends
            {
                try
                {
                    while (true)
                    {
                        string message = await MessageFraming.ReadMessageAsync(stream, token).ConfigureAwait(false);
                        if (message == null)
                        {
                            if (!serverSaidBye) reason = "The server closed the connection.";
                            break;
                        }

                        string[] fields = Protocol.Parse(message);
                        if (fields[0] == Protocol.Bye)
                        {
                            serverSaidBye = true;
                            reason = "Server: " + (fields.Length > 1 ? fields[1] : "goodbye");
                        }

                        Action<string[]> handler = MessageReceived;
                        if (handler != null) handler(fields);
                    }
                }
                catch (OperationCanceledException)
                {
                    reason = "Disconnected by user.";
                }
                catch (ObjectDisposedException)
                {
                    reason = token.IsCancellationRequested ? "Disconnected by user." : "Connection closed.";
                }
                catch (IOException ex)
                {
                    if (token.IsCancellationRequested) reason = "Disconnected by user.";
                    else if (!serverSaidBye) reason = "Connection lost: " + ex.Message;
                }
                catch (SocketException ex)
                {
                    reason = "Network error: " + ex.Message;
                }
                catch (InvalidDataException ex)
                {
                    reason = "Protocol error: " + ex.Message;
                }
                finally
                {
                    CleanUp(tcp);
                    Action<string> handler = Disconnected;
                    if (handler != null) handler(reason);
                }
            }
        }

        // =====================================================================
        // Send
        // =====================================================================

        public async Task SendAsync(string message)
        {
            NetworkStream stream;
            SemaphoreSlim writeLock;
            CancellationToken token;
            lock (_stateLock)
            {
                if (_tcp == null) throw new InvalidOperationException("Not connected to the server.");
                stream = _stream;
                writeLock = _writeLock;
                token = _cts.Token;
            }

            await writeLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                await MessageFraming.WriteMessageAsync(stream, message, token).ConfigureAwait(false);
            }
            finally
            {
                writeLock.Release();
            }
        }

        // =====================================================================
        // Disconnect
        // =====================================================================

        public async Task DisconnectAsync()
        {
            CancellationTokenSource cts;
            Task receiveTask;
            lock (_stateLock)
            {
                cts = _cts;
                receiveTask = _receiveTask;
            }
            if (cts == null) return;

            cts.Cancel();                  // closes the socket through token.Register (never disposed, so always safe)
            if (receiveTask != null)
                await Task.WhenAny(receiveTask, Task.Delay(2000));   // wait for the loop to finish
        }

        // Runs once per connection, from the receive loop's finally block.
        // The CancellationTokenSource is not disposed on purpose: another thread may still
        // call Cancel() on it (DisconnectAsync) and it holds no timer, so nothing leaks.
        private void CleanUp(TcpClient tcp)
        {
            lock (_stateLock)
            {
                if (_tcp != tcp) return;   // already replaced by a newer connection
                _tcp = null;
                _stream = null;
                _cts = null;
                _receiveTask = null;
                _writeLock = null;
            }
            tcp.Close();
        }
    }
}
