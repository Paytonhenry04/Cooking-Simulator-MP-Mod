using UnityEngine;
using CookingSimMP.Networking;

namespace CookingSimMP.Avatars
{
    // Simple VR-puppet-style stand-in for the remote player: floating head, floating
    // hand, and an oval body, built from primitives (no custom assets needed).
    internal sealed class RemoteGhostAvatar
    {
        private const float HeadDiameter = 0.22f;
        private const float HandDiameter = 0.12f;
        private const float BodyRadius = 0.25f;
        private const float BodyHeight = 1.6f;

        private GameObject _root;
        private Transform _head;
        private Transform _hand;
        private Transform _body;

        internal void UpdateFromPayload(PlayerTransformPayload payload)
        {
            EnsureCreated();
            _head.SetPositionAndRotation(payload.HeadPosition, payload.HeadRotation);
            _hand.SetPositionAndRotation(payload.HandPosition, payload.HandRotation);
            _body.SetPositionAndRotation(payload.BodyPosition, Quaternion.Euler(0f, payload.BodyYaw, 0f));
        }

        internal void Destroy()
        {
            if (_root != null)
            {
                Object.Destroy(_root);
                _root = null;
            }
        }

        private void EnsureCreated()
        {
            if (_root != null)
            {
                return;
            }

            _root = new GameObject("CookingSimMP_RemoteGhost");
            _head = CreatePart(PrimitiveType.Sphere, "Head", HeadDiameter);
            _hand = CreatePart(PrimitiveType.Sphere, "Hand", HandDiameter);
            _body = CreatePart(PrimitiveType.Capsule, "Body", 1f);
            _body.localScale = new Vector3(BodyRadius * 2f, BodyHeight / 2f, BodyRadius * 2f);
        }

        private Transform CreatePart(PrimitiveType type, string name, float scale)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(_root.transform, worldPositionStays: false);
            go.transform.localScale = Vector3.one * scale;

            // Pure visual puppet - must never participate in this physics-heavy
            // game's collision/interaction systems.
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Object.Destroy(collider);
            }

            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = new Color(0.2f, 0.85f, 1f, 1f);
            }

            return go.transform;
        }
    }
}
