using UnityEngine;

namespace CookingSimMP.Networking
{
    // Samples the local player's head/hand/body transforms and sends them to the
    // connected peer at a throttled rate. Not sent every frame - see NOTES.md /
    // Milestone 3 for why (unbounded backlog risk if this were ever Reliable, and
    // no visual benefit from sub-frame sampling once the receiver interpolates).
    internal sealed class PlayerSyncManager
    {
        private const float SendIntervalSeconds = 1f / 20f;

        private readonly P2PManager _p2p;
        private float _sendTimer;

        internal PlayerSyncManager(P2PManager p2p)
        {
            _p2p = p2p;
        }

        internal void Update(float deltaTime)
        {
            if (Player.Me == null)
            {
                return;
            }

            _sendTimer += deltaTime;
            if (_sendTimer < SendIntervalSeconds)
            {
                return;
            }
            _sendTimer = 0f;

            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            Transform hand = Player.Me.rightHand;
            Transform body = Player.Me.transform;

            var payload = new PlayerTransformPayload(
                headPosition: cam.transform.position,
                headRotation: cam.transform.rotation,
                handPosition: hand != null ? hand.position : cam.transform.position,
                handRotation: hand != null ? hand.rotation : cam.transform.rotation,
                bodyPosition: body.position,
                bodyYaw: body.eulerAngles.y);

            _p2p.SendPlayerTransform(payload);
        }
    }
}
