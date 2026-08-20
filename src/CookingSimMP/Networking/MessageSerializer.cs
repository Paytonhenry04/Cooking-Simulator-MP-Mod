using System;
using System.IO;

namespace CookingSimMP.Networking
{
    internal static class MessageSerializer
    {
        internal static byte[] Write(MessageType type, Action<BinaryWriter> writePayload)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write((byte)type);
                writePayload?.Invoke(writer);
                writer.Flush();
                return stream.ToArray();
            }
        }

        internal static MessageType ReadType(byte[] data, out BinaryReader payloadReader)
        {
            var stream = new MemoryStream(data);
            var reader = new BinaryReader(stream);
            var type = (MessageType)reader.ReadByte();
            payloadReader = reader;
            return type;
        }
    }
}
