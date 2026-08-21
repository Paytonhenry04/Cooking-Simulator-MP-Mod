namespace CookingSimMP.Networking
{
    internal enum MessageType : byte
    {
        Handshake = 0,
        Chat = 1,
        PlayerTransform = 2,
        // Reserved for later milestones: ObjectOwnershipRequest,
        // ObjectTransformUpdate, GameStateSync, etc.
    }
}
