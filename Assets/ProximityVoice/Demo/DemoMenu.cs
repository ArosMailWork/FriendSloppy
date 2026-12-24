// Demo only: host / join buttons, push-to-talk on V and the distance to the other players.
using Mirror;
using ProximityVoice.Icons;
using UnityEngine;

namespace ProximityVoice.Demo
{
    public class DemoMenu : MonoBehaviour
    {
        private const string VoiceKey = "v";

        private string _address = "localhost";

        private void Start()
        {
            VoiceChatManager.Instance.Settings.inputMode = VoiceInputMode.PushToTalk;
            VoiceChatManager.Instance.ApplyInputSettings();
            VoiceHudIcon.KeyLabel = () => VoiceKey.ToUpperInvariant();
        }

        // Push-to-talk is this one line: tell the module whether your voice key is held.
        private void Update() => VoiceChatManager.Instance.PushToTalkHeld = DemoPlayer.Held(VoiceKey);

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10f, 10f, 260f, 300f), GUI.skin.box);
            if (!NetworkClient.active && !NetworkServer.active)
            {
                _address = GUILayout.TextField(_address);
                if (GUILayout.Button("Host")) NetworkManager.singleton.StartHost();
                if (GUILayout.Button("Join"))
                {
                    NetworkManager.singleton.networkAddress = _address;
                    NetworkManager.singleton.StartClient();
                }
            }
            else
            {
                GUILayout.Label("W/S walk, A/D turn, hold V to talk");
                ShowDistances();
                if (GUILayout.Button("Stop")) NetworkManager.singleton.StopHost();
            }
            GUILayout.EndArea();
        }

        private static void ShowDistances()
        {
            NetworkIdentity me = NetworkClient.localPlayer;
            if (me == null)
            {
                GUILayout.Label("Connecting...");
                return;
            }

            DemoPlayer[] players = FindObjectsByType<DemoPlayer>(FindObjectsSortMode.None);
            if (players.Length < 2) GUILayout.Label("Waiting for another player...");
            foreach (DemoPlayer other in players)
                if (other.netIdentity != me)
                    GUILayout.Label($"Other player: {Vector3.Distance(me.transform.position, other.transform.position):0.0} m");
        }
    }
}
