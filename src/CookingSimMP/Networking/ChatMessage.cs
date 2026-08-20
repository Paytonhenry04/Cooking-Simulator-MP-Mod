using System.IO;

namespace CookingSimMP.Networking
{
    internal static class ChatMessage
    {
        internal static byte[] Encode(string text)
        {
            return MessageSerializer.Write(MessageType.Chat, w => w.Write(text));
        }

        internal static string Decode(BinaryReader payloadReader)
        {
            return payloadReader.ReadString();
        }
    }
}
