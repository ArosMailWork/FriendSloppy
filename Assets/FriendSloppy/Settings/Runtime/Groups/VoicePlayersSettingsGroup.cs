// Voice tab, "Players" section: one volume slider + mute button per other connected player, added and removed as people join and leave.
// Session only: a peer id is a connection id, not a lasting identity. Delete this file to remove the section.
using System.Collections.Generic;
using System.Linq;
using FriendSloppy.PlayerFeatures;
using FriendSloppy.Voice;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Settings
{
    public static class VoicePlayersSettingsGroup
    {
        private const string Prefix = "voice.player.";
        private const int FirstOrder = 100;      // below every fixed voice row
        private const float PollSeconds = 0.25f; // how fast joins, leaves and names show up

        private static readonly Dictionary<int, string> Shown = new Dictionary<int, string>(); // peer id -> row label
        private static readonly List<int> Gone = new List<int>();
        private static float _nextPoll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Shown.Clear(); _nextPoll = 0f; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Install()
        {
            SettingsRunner.Ensure();
            SettingsRunner.Tick += Poll;
        }

        private static void Poll()
        {
            if (Time.unscaledTime < _nextPoll) return;

            _nextPoll = Time.unscaledTime + PollSeconds;
            VoiceChatManager manager = VoiceChatManager.Current;

            Gone.Clear();
            foreach (int id in Shown.Keys)
                if (manager == null || !IsOther(manager, id)) Gone.Add(id);
            foreach (int id in Gone)
            {
                Shown.Remove(id);
                SettingsService.Unregister(Prefix + id);
            }

            if (manager == null) return;

            foreach (int id in manager.PeerIds)
            {
                if (!IsOther(manager, id)) continue;

                string name = NameOf(manager, id);
                if (Shown.TryGetValue(id, out string shown) && shown == name) continue;

                Shown[id] = name;
                Register(id, name);
            }
        }

        private static bool IsOther(VoiceChatManager manager, int id) =>
            id != manager.LocalPeerId && manager.TryGetPlayer(id, out VoicePlayer player) && player != null && !player.isLocalPlayer;

        private static string NameOf(VoiceChatManager manager, int id)
        {
            manager.TryGetPlayer(id, out VoicePlayer player);
            return PlayerNames.Of(player.GetComponent<NetworkIdentity>()) ?? "Player " + (id + 1);
        }

        private static void Register(int id, string name)
        {
            SettingsService.Register(new SettingDef
            {
                Id = Prefix + id, Category = SettingCategories.Voice, Section = "Players", Label = name, Order = FirstOrder + id,
                Type = SettingType.Slider, Default = 1f, Min = 0f, Max = 2f, Step = 0.05f, Format = SettingDef.Percent,
                SessionOnly = true,
                Load = () => VoiceChatManager.Current != null ? VoiceChatManager.Current.GetPeerVolume(id) : 1f,
                Apply = v => VoiceChatManager.Current?.SetPeerVolume(id, v),
                IsMuted = () => VoiceChatManager.Current != null && VoiceChatManager.Current.IsPeerMuted(id),
                SetMuted = muted =>
                {
                    VoiceChatManager m = VoiceChatManager.Current;
                    if (m != null && m.IsPeerMuted(id) != muted) m.SetPeerMuted(id, muted);
                },
            });
        }
    }
}
