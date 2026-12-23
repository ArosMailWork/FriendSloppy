using System.Collections;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Voice
{
    /// <summary>
    /// Put this on the player prefab (next to NetworkIdentity). It is the link between a UniVoice peer id
    /// (= Mirror connection id of the owner) and the player object: the server writes the id into a SyncVar, every
    /// client registers it with <see cref="VoiceChatManager"/>, which then plays that peer's voice from
    /// <see cref="Anchor"/> in 3D. Also owns the synchronised voice effect (FX preset index) and the proximity/global flag.
    /// </summary>
    [RequireComponent(typeof(NetworkIdentity))]
    public class VoicePlayer : NetworkBehaviour
    {
        [Header("3D voice")]
        [Tooltip("Where the voice comes from (mouth/head). Defaults to this transform.")]
        [SerializeField] Transform voiceAnchor;
        [SerializeField] float minDistance = 4f;
        [SerializeField] float maxDistance = 40f;

        [Header("Client requests")]
        [Tooltip("Allow clients to change their own effect through CmdRequestFx.")]
        [SerializeField] bool allowClientFxRequests = true;
        [SerializeField] float clientFxCooldown = 0.5f;

        /// <summary>UniVoice peer id of the owner (Mirror connectionId). Set by the server only; -1 = no owner.</summary>
        [SyncVar(hook = nameof(OnPeerIdChanged))] int voicePeerId = -1;
        [SyncVar] int fxPresetIndex;
        [SyncVar] bool globalVoice;

        int registeredPeerId = -1;
        float lastFxRequest = -999f;
        Coroutine revertRoutine;

        public int PeerId => voicePeerId;
        public int FxPresetIndex => fxPresetIndex;
        public bool IsGlobalVoice => globalVoice;
        public Transform Anchor => voiceAnchor != null ? voiceAnchor : transform;
        public float MinDistance => minDistance;
        public float MaxDistance => maxDistance;

        /// <summary>Local player: is my mic transmitting. Remote player: is their voice currently audible.</summary>
        public bool IsSpeaking
        {
            get
            {
                VoiceChatManager m = VoiceChatManager.Instance;
                if (m == null) return false;
                return isLocalPlayer ? m.IsLocalSpeaking : m.IsPeerSpeaking(voicePeerId);
            }
        }

        // ---- lifecycle -----------------------------------------------------------------------------------------

        public override void OnStartServer()
        {
            // Server-authoritative: the id comes from the connection, never from a client message.
            voicePeerId = connectionToClient != null ? connectionToClient.connectionId : -1;
        }

        public override void OnStartClient() => RegisterWithManager(voicePeerId);

        public override void OnStopClient() => RegisterWithManager(-1);

        void OnDestroy() => RegisterWithManager(-1);

        void OnPeerIdChanged(int oldId, int newId)
        {
            if (isClient) RegisterWithManager(newId);
        }

        void RegisterWithManager(int peerId)
        {
            VoiceChatManager m = VoiceChatManager.Instance;
            if (registeredPeerId >= 0 && m != null) m.UnregisterPlayer(registeredPeerId, this);
            registeredPeerId = -1;
            if (peerId >= 0 && m != null)
            {
                m.RegisterPlayer(peerId, this);
                registeredPeerId = peerId;
            }
        }

        // ---- voice effects ---------------------------------------------------------------------------------------

        /// <summary>Server: set this player's voice effect for everyone. duration &gt; 0 reverts to Default afterwards.</summary>
        [Server]
        public void SetFx(int presetIndex, float duration = 0f)
        {
            if (!VoiceChatManager.Instance.IsValidPresetIndex(presetIndex)) return;
            if (revertRoutine != null) { StopCoroutine(revertRoutine); revertRoutine = null; }
            fxPresetIndex = presetIndex;
            if (duration > 0f && presetIndex != 0) revertRoutine = StartCoroutine(RevertAfter(duration));
        }

        IEnumerator RevertAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            revertRoutine = null;
            fxPresetIndex = 0;
        }

        /// <summary>Server: switch between proximity (3D) and global (2D) voice for this speaker.</summary>
        [Server]
        public void SetGlobalVoice(bool value) => globalVoice = value;

        // requiresAuthority stays true (default): only the owning client of this object can call it.
        [Command]
        void CmdRequestFx(int presetIndex)
        {
            if (!allowClientFxRequests) return;
            if (Time.unscaledTime - lastFxRequest < clientFxCooldown) return;
            if (!VoiceChatManager.Instance.IsValidPresetIndex(presetIndex)) return;
            lastFxRequest = Time.unscaledTime;
            SetFx(presetIndex, VoiceChatManager.Instance.ClientRequestedFxDuration);
        }

        /// <summary>Local player: ask the server to apply an effect to my own voice (validated and rate limited there).</summary>
        public void RequestFx(int presetIndex)
        {
            if (isLocalPlayer) CmdRequestFx(presetIndex);
        }
    }
}
