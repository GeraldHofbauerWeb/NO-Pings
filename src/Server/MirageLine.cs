using System;
using Mirage;
using Mirage.Serialization;

namespace NOPings.Server
{
    /// <summary>
    /// NO-Pings' one Mirage message: a NOP1 line (Core.PingWire), the same text the Steam path carries. Mirage's weaver
    /// never saw this type, so its serializer is registered by hand: Writer&lt;T&gt;.Write and Reader&lt;T&gt;.Read
    /// have public setters (0.35 Mirage), and MessagePacker.RegisterMessage&lt;T&gt;() records the id
    /// (StableHash(FullName) &amp; 0xFFFF) and throws if another message already has it.
    /// </summary>
    public struct NOPingsLine
    {
        public string Line;
    }

    internal static class MirageLine
    {
        private static bool registered, failed;

        /// <summary>Registers the serializer once; false if Mirage refused (an id clash), then the server path stays off.</summary>
        internal static bool EnsureRegistered()
        {
            if (registered) return true;
            if (failed) return false;
            try
            {
                Writer<NOPingsLine>.Write = (writer, value) => writer.WriteString(value.Line ?? "");
                Reader<NOPingsLine>.Read = reader => new NOPingsLine { Line = reader.ReadString() };
                MessagePacker.RegisterMessage<NOPingsLine>();
                registered = true;
                Plugin.Log.LogInfo("Server path: Mirage message NOPingsLine registered (id " + MessagePacker.GetId<NOPingsLine>() + ").");
                return true;
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Log.LogError("Server path off: Mirage did not take the NO-Pings message (" + e.Message + ").");
                return false;
            }
        }

        internal static void Send(INetworkPlayer to, string line)
        {
            if (to == null || string.IsNullOrEmpty(line) || line.Length > Core.PingWire.MaxBytes) return;
            to.Send(new NOPingsLine { Line = line }, Channel.Reliable);
        }

        internal static void Send(NetworkClient client, string line)
        {
            if (client == null || string.IsNullOrEmpty(line) || line.Length > Core.PingWire.MaxBytes) return;
            client.Send(new NOPingsLine { Line = line }, Channel.Reliable);
        }
    }
}
