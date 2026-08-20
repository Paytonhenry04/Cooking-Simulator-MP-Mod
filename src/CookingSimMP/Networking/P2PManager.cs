using System;
using System.Runtime.InteropServices;
using BepInEx.Logging;
using Steamworks;

namespace CookingSimMP.Networking
{
    // Uses SteamNetworkingSockets rather than SteamNetworkingMessages: the bundled
    // Steamworks.NET build (v20.1.0) only exposes SteamNetworkingMessages' native
    // P/Invoke plumbing through an internal NativeMethods class, unreachable from
    // outside its own assembly. SteamNetworkingSockets has a full public wrapper.
    // See NOTES.md "Milestone 2 - Steam init & P2P API" for the full writeup.
    internal sealed class P2PManager : IDisposable
    {
        private const int SendFlags = Steamworks.Constants.k_nSteamNetworkingSend_Reliable;
        private const int MaxMessagesPerPoll = 16;

        private ManualLogSource _log;
        private HSteamListenSocket _listenSocket = HSteamListenSocket.Invalid;
        private HSteamNetConnection _activeConnection = HSteamNetConnection.Invalid;
        private bool _connected;
        private Callback<SteamNetConnectionStatusChangedCallback_t> _statusCallback;

        internal void Initialize(ManualLogSource log)
        {
            _log = log;
            _listenSocket = SteamNetworkingSockets.CreateListenSocketP2P(0, 0, null);
            _statusCallback = Callback<SteamNetConnectionStatusChangedCallback_t>.Create(OnConnectionStatusChanged);
            _log.LogInfo($"P2PManager initialized, listening (socket={_listenSocket}).");
        }

        internal void Update()
        {
            if (!_connected)
            {
                return;
            }

            var messages = new IntPtr[MaxMessagesPerPoll];
            int count = SteamNetworkingSockets.ReceiveMessagesOnConnection(_activeConnection, messages, MaxMessagesPerPoll);
            for (int i = 0; i < count; i++)
            {
                HandleIncomingMessage(messages[i]);
            }
        }

        internal void SendChat(ulong targetSteamId64, string text)
        {
            if (!_connected)
            {
                ConnectTo(targetSteamId64);
                _log.LogInfo($"Not connected yet - initiating connection to {targetSteamId64}. Try again once connected.");
                return;
            }

            byte[] data = ChatMessage.Encode(text);
            SendRaw(data);
        }

        internal void Shutdown()
        {
            _statusCallback?.Dispose();
            _statusCallback = null;

            if (_activeConnection != HSteamNetConnection.Invalid)
            {
                SteamNetworkingSockets.CloseConnection(_activeConnection, 0, "Shutting down", bEnableLinger: false);
                _activeConnection = HSteamNetConnection.Invalid;
            }

            if (_listenSocket != HSteamListenSocket.Invalid)
            {
                SteamNetworkingSockets.CloseListenSocket(_listenSocket);
                _listenSocket = HSteamListenSocket.Invalid;
            }

            _connected = false;
        }

        public void Dispose()
        {
            Shutdown();
        }

        private void ConnectTo(ulong targetSteamId64)
        {
            var identity = default(SteamNetworkingIdentity);
            identity.SetSteamID64(targetSteamId64);
            _activeConnection = SteamNetworkingSockets.ConnectP2P(ref identity, 0, 0, null);
        }

        private void SendRaw(byte[] data)
        {
            GCHandle handle = GCHandle.Alloc(data, GCHandleType.Pinned);
            try
            {
                EResult result = SteamNetworkingSockets.SendMessageToConnection(
                    _activeConnection, handle.AddrOfPinnedObject(), (uint)data.Length, SendFlags, out _);
                if (result != EResult.k_EResultOK)
                {
                    _log.LogWarning($"SendMessageToConnection failed: {result}");
                }
            }
            finally
            {
                handle.Free();
            }
        }

        private void HandleIncomingMessage(IntPtr messagePtr)
        {
            try
            {
                SteamNetworkingMessage_t message = SteamNetworkingMessage_t.FromIntPtr(messagePtr);
                byte[] data = new byte[message.m_cbSize];
                Marshal.Copy(message.m_pData, data, 0, message.m_cbSize);

                MessageType type = MessageSerializer.ReadType(data, out var reader);
                using (reader)
                {
                    switch (type)
                    {
                        case MessageType.Chat:
                            string text = ChatMessage.Decode(reader);
                            _log.LogInfo($"[Chat] {text}");
                            break;
                        case MessageType.Handshake:
                            _log.LogInfo("[Handshake] received.");
                            break;
                        default:
                            _log.LogWarning($"Unrecognized message type: {type}");
                            break;
                    }
                }
            }
            finally
            {
                SteamNetworkingMessage_t.Release(messagePtr);
            }
        }

        private void OnConnectionStatusChanged(SteamNetConnectionStatusChangedCallback_t data)
        {
            switch (data.m_info.m_eState)
            {
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connecting:
                    if (data.m_info.m_hListenSocket != HSteamListenSocket.Invalid)
                    {
                        EResult accepted = SteamNetworkingSockets.AcceptConnection(data.m_hConn);
                        if (accepted == EResult.k_EResultOK)
                        {
                            _activeConnection = data.m_hConn;
                            _log.LogInfo($"Accepted inbound connection from {data.m_info.m_identityRemote}.");
                        }
                        else
                        {
                            _log.LogWarning($"Failed to accept inbound connection: {accepted}");
                        }
                    }
                    break;

                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected:
                    _activeConnection = data.m_hConn;
                    _connected = true;
                    _log.LogInfo($"Connected to {data.m_info.m_identityRemote}.");
                    break;

                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer:
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally:
                    _log.LogInfo($"Connection closed (state={data.m_info.m_eState}).");
                    SteamNetworkingSockets.CloseConnection(data.m_hConn, 0, null, bEnableLinger: false);
                    if (data.m_hConn == _activeConnection)
                    {
                        _activeConnection = HSteamNetConnection.Invalid;
                        _connected = false;
                    }
                    break;
            }
        }
    }
}
