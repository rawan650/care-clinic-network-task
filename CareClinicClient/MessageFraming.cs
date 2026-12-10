using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CareClinicClient
{
    /// <summary>
    /// Message framing for the TCP byte stream.
    /// TCP has no "messages", only a stream of bytes, so every message is sent as:
    ///     [4-byte length (big-endian)] [UTF-8 payload]
    /// The receiver first reads the 4 bytes, then reads exactly that many bytes.
    /// NOTE: the same file exists in the WindowsFormsApp1 project (Network folder) - keep both copies identical.
    /// </summary>
    internal static class MessageFraming
    {
        public const int MaxMessageBytes = 1024 * 1024;   // 1 MB protection against bad data

        public static async Task WriteMessageAsync(NetworkStream stream, string message, CancellationToken token)
        {
            byte[] payload = Encoding.UTF8.GetBytes(message ?? "");
            byte[] header = BitConverter.GetBytes(IPAddress.HostToNetworkOrder(payload.Length));

            byte[] frame = new byte[header.Length + payload.Length];
            Buffer.BlockCopy(header, 0, frame, 0, header.Length);
            Buffer.BlockCopy(payload, 0, frame, header.Length, payload.Length);

            await stream.WriteAsync(frame, 0, frame.Length, token).ConfigureAwait(false);
            await stream.FlushAsync(token).ConfigureAwait(false);
        }

        /// <summary>Returns the next message, or null when the other side closed the connection cleanly.</summary>
        public static async Task<string> ReadMessageAsync(NetworkStream stream, CancellationToken token)
        {
            byte[] header = new byte[4];
            if (!await ReadExactAsync(stream, header, header.Length, token).ConfigureAwait(false))
                return null;   // remote side closed between two messages -> normal disconnect

            int length = IPAddress.NetworkToHostOrder(BitConverter.ToInt32(header, 0));
            if (length < 0 || length > MaxMessageBytes)
                throw new InvalidDataException("Invalid message length: " + length);

            byte[] payload = new byte[length];
            if (length > 0 && !await ReadExactAsync(stream, payload, length, token).ConfigureAwait(false))
                throw new IOException("The connection was closed in the middle of a message.");

            return Encoding.UTF8.GetString(payload);
        }

        // ReadAsync may return fewer bytes than asked, so we loop until we have them all.
        private static async Task<bool> ReadExactAsync(NetworkStream stream, byte[] buffer, int count, CancellationToken token)
        {
            int offset = 0;
            while (offset < count)
            {
                token.ThrowIfCancellationRequested();
                int read = await stream.ReadAsync(buffer, offset, count - offset, token).ConfigureAwait(false);
                if (read == 0)
                {
                    if (offset == 0) return false;
                    throw new IOException("The connection was closed in the middle of a message.");
                }
                offset += read;
            }
            return true;
        }
    }

    /// <summary>
    /// The application protocol: a message is a list of fields separated by '|'.
    /// '\' and '|' inside a field are escaped, so any text (Arabic names too) is safe.
    /// </summary>
    internal static class Protocol
    {
        // Client -> Server
        public const string Hello = "HELLO";      // HELLO|clientName
        public const string Book = "BOOK";        // BOOK|patient|yyyy-MM-dd|HH:mm|procedure
        public const string Today = "TODAY";      // TODAY
        public const string Status = "STATUS";    // STATUS|appointmentId|Scheduled/Done/Cancelled
        public const string Call = "CALL";        // CALL|patient   (doctor calls the next patient)
        public const string Note = "NOTE";        // NOTE|text      (message to all desks)

        // Server -> Client
        public const string Welcome = "WELCOME";  // WELCOME|serverName|clientId
        public const string Ok = "OK";            // OK|command|text
        public const string Error = "ERR";        // ERR|command|text
        public const string Notify = "NOTIFY";    // NOTIFY|text    (broadcast)
        public const string Schedule = "SCHEDULE";// SCHEDULE|count|id|time|patient|procedure|status|...
        public const string Bye = "BYE";          // BYE|reason     (server shutting down)

        public const int ScheduleFieldsPerRow = 5;

        public static string Build(params string[] fields)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < fields.Length; i++)
            {
                if (i > 0) sb.Append('|');
                string f = fields[i] ?? "";
                sb.Append(f.Replace("\\", "\\\\").Replace("|", "\\p"));
            }
            return sb.ToString();
        }

        public static string[] Parse(string message)
        {
            List<string> fields = new List<string>();
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < message.Length; i++)
            {
                char c = message[i];
                if (c == '\\' && i + 1 < message.Length)
                {
                    char next = message[++i];
                    sb.Append(next == 'p' ? '|' : next);
                }
                else if (c == '|')
                {
                    fields.Add(sb.ToString());
                    sb.Clear();
                }
                else
                {
                    sb.Append(c);
                }
            }
            fields.Add(sb.ToString());
            return fields.ToArray();
        }
    }
}
