using UnityEngine;

namespace FriendSloppy.Game
{
    /// <summary>
    /// Menu-scene side of the network entry points: uGUI buttons / input fields call these methods.
    /// Forwards to <see cref="NetworkBootstrap"/>, which lives on the (persistent) NetworkManager object.
    /// UnityEvents cannot pass a ulong, so the Steam lobby id comes in as text.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Tooltip("Optional. Falls back to NetworkBootstrap.Instance.")]
        [SerializeField] private NetworkBootstrap bootstrap;

        private NetworkBootstrap Bootstrap
        {
            get
            {
                if (bootstrap == null) bootstrap = NetworkBootstrap.Instance;
                if (bootstrap == null) Debug.LogError("[MainMenu] No NetworkBootstrap found. Is the Network object in the Menu scene?");
                return bootstrap;
            }
        }

        public void HostLan() => Bootstrap?.HostLan();

        /// <summary>Bind to InputField.onEndEdit (dynamic string) or a button with a fixed argument.</summary>
        public void JoinLan(string ip) => Bootstrap?.JoinLan(ip);

        public void HostSteam() => Bootstrap?.HostSteam();

        /// <summary>Lobby id typed by the user (decimal SteamID64 of the lobby).</summary>
        public void JoinSteamFromText(string lobbyId)
        {
            if (ulong.TryParse(lobbyId?.Trim(), out ulong id)) Bootstrap?.JoinSteam(id);
            else Debug.LogWarning($"[MainMenu] '{lobbyId}' is not a valid lobby id.");
        }

        public void InviteFriends() => Bootstrap?.InviteFriends();

        public void Leave() => Bootstrap?.Leave();

        public void QuitApplication() => Application.Quit();
    }
}
