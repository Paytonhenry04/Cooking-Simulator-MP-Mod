namespace CookingSimMP.Networking
{
    internal enum MessageType : byte
    {
        Handshake = 0,
        Chat = 1,
        // Reserved for later milestones: PlayerTransform, ObjectOwnershipRequest,
        // ObjectTransformUpdate, GameStateSync, etc.
    }
}
