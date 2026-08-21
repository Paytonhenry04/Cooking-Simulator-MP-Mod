using System.IO;
using UnityEngine;

namespace CookingSimMP.Networking
{
    internal readonly struct PlayerTransformPayload
    {
        internal readonly Vector3 HeadPosition;
        internal readonly Quaternion HeadRotation;
        internal readonly Vector3 HandPosition;
        internal readonly Quaternion HandRotation;
        internal readonly Vector3 BodyPosition;
        internal readonly float BodyYaw;

        internal PlayerTransformPayload(Vector3 headPosition, Quaternion headRotation,
            Vector3 handPosition, Quaternion handRotation, Vector3 bodyPosition, float bodyYaw)
        {
            HeadPosition = headPosition;
            HeadRotation = headRotation;
            HandPosition = handPosition;
            HandRotation = handRotation;
            BodyPosition = bodyPosition;
            BodyYaw = bodyYaw;
        }
    }

    internal static class PlayerTransformMessage
    {
        internal static byte[] Encode(PlayerTransformPayload payload)
        {
            return MessageSerializer.Write(MessageType.PlayerTransform, w =>
            {
                w.Write(payload.HeadPosition);
                w.Write(payload.HeadRotation);
                w.Write(payload.HandPosition);
                w.Write(payload.HandRotation);
                w.Write(payload.BodyPosition);
                w.Write(payload.BodyYaw);
            });
        }

        internal static PlayerTransformPayload Decode(BinaryReader r)
        {
            return new PlayerTransformPayload(
                r.ReadVector3(), r.ReadQuaternion(),
                r.ReadVector3(), r.ReadQuaternion(),
                r.ReadVector3(), r.ReadSingle());
        }
    }
}
