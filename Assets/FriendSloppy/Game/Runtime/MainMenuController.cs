// Main menu and lobby screen, built at runtime with the settings menu's UiKit + MenuStyle. All actions go to
// NetworkBootstrap (on the Network object); this file only draws its state every frame.
// Extend: add widgets in BuildMain / BuildLobby and set their state in Refresh. Needs MenuStyle, ConfirmDialog, SettingsMenu on the same Canvas.
using FriendSloppy.Input;
using FriendSloppy.Lobby;
using FriendSloppy.UI.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FriendSloppy.Game
{
    [RequireComponent(typeof(MenuStyle), typeof(ConfirmDialog), typeof(SettingsMenu))]
    public class MainMenuController : MonoBehaviour
    {
        private const string Title = "FRIEND SLOPPY";      // shown on the main screen
        private const float CopiedSeconds = 1.5f;           // "Copied!" feedback on the copy button
        private static readonly Color Background = new Color(0.05f, 0.06f, 0.09f, 1f);

        private MenuStyle _style;
        private ConfirmDialog _confirm;
        private SettingsMenu _settings;

        private RectTransform _root, _main, _lobby;
        private TMP_Text _account, _accessHint, _status;
        private Button _publicButton, _friendsButton, _createButton, _joinButton, _pasteButton, _hostLanButton, _joinLanButton;
        private TMP_InputField _codeInput, _ipInput;
        private bool _friendsOnly;

        private TMP_Text _lobbyName, _code, _copyLabel, _codeHint, _waiting;
        private GameObject _codeRow;
        private Button _inviteButton, _startButton, _leaveButton;
        private TMP_Text[] _slots;
        private float _copiedUntil;

        private static NetworkBootstrap Session => NetworkBootstrap.Instance;

        private void Start()
        {
            _style = GetComponent<MenuStyle>();
            _confirm = GetComponent<ConfirmDialog>();
            _settings = GetComponent<SettingsMenu>();

            // Coming back from a game: its input layer and locked cursor must not stick.
            InputEvents.ActiveLayer = InputLayer.Default;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            _root = UiKit.Box(transform, "MainMenu", Background).rectTransform;
            UiKit.Stretch(_root);
            _root.SetAsFirstSibling(); // settings and dialogs draw above
            BuildMain();
            BuildLobby();
            _status = Text(_root, "", 28f, UiKit.TextColor, false);
            UiKit.Place(_status.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-600f, 20f), new Vector2(600f, 100f));

            if (Session == null) Debug.LogError("[MainMenu] No NetworkBootstrap found. Is the Network object in the Menu scene?");
            Refresh();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) OnEscape();
            Refresh();
        }

        // ------------------------------------------------------------------ actions

        private void OnEscape()
        {
            if (_confirm.IsOpen) _confirm.Cancel();
            else if (_settings.IsOpen) { if (!_settings.IsRebinding) _settings.Close(); }
            else if (_lobby.gameObject.activeSelf)
                _confirm.Show("Leave the lobby?", "Leave", "Stay", () => Session.Leave(), null);
        }

        private void OpenSettings()
        {
            _root.gameObject.SetActive(false);
            _settings.Open(() => _root.gameObject.SetActive(true));
        }

        private void Copy()
        {
            GUIUtility.systemCopyBuffer = Session.Lobby.Code;
            _copiedUntil = Time.unscaledTime + CopiedSeconds;
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ state

        private void Refresh()
        {
            if (Session == null || Session.Lobby == null) return;

            SteamLobbyService lobby = Session.Lobby;
            bool steam = lobby.Available;
            bool idle = !Session.IsBusy && !Session.IsRunning;
            bool inLobby = lobby.InLobby;

            _main.gameObject.SetActive(!inLobby);
            _lobby.gameObject.SetActive(inLobby);
            _status.text = NetworkBootstrap.Status;
            _status.color = NetworkBootstrap.StatusIsError ? UiKit.Warning : UiKit.TextColor;

            if (!inLobby)
            {
                _account.text = steam ? "Signed in as <noparse>" + lobby.LocalName + "</noparse>"
                    : "Steam is not running. Start Steam and restart the game to play online. LAN still works.";
                _account.color = steam ? UiKit.Muted : UiKit.Warning;

                UiKit.Tint(_publicButton, _friendsOnly ? UiKit.ButtonColor : UiKit.Accent);
                UiKit.Tint(_friendsButton, _friendsOnly ? UiKit.Accent : UiKit.ButtonColor);
                _accessHint.text = _friendsOnly ? "No join code: invite your friends through Steam."
                    : "Friends join with a 6-character code or a Steam invite.";

                _publicButton.interactable = _friendsButton.interactable = _createButton.interactable = steam && idle;
                _codeInput.interactable = _pasteButton.interactable = _joinButton.interactable = steam && idle;
                _ipInput.interactable = _hostLanButton.interactable = _joinLanButton.interactable = idle;
                return;
            }

            string code = lobby.Code;
            _lobbyName.text = lobby.LobbyName;
            _codeRow.SetActive(code.Length > 0);
            _code.text = code;
            _copyLabel.text = Time.unscaledTime < _copiedUntil ? "Copied!" : "Copy";
            _codeHint.text = code.Length > 0 ? "Send this code to your friends." : "Friends only: invite your friends through Steam.";

            for (int i = 0; i < _slots.Length; i++)
            {
                PlayerInfo player = i < lobby.Members.Count ? lobby.Members[i] : null;
                if (player == null)
                {
                    _slots[i].text = "Empty slot";
                    _slots[i].color = UiKit.Muted;
                    continue;
                }

                string marks = (player.steamId == lobby.HostSteamId ? "   <color=#4C99F2>HOST</color>" : "") +
                               (player.steamId == lobby.LocalSteamId ? "   <color=#A6B3C7>(you)</color>" : "");
                _slots[i].text = "<noparse>" + player.playerName + "</noparse>" + marks;
                _slots[i].color = UiKit.TextColor;
            }

            _inviteButton.interactable = idle;
            _startButton.gameObject.SetActive(lobby.IsHost);
            _startButton.interactable = idle;
            _waiting.gameObject.SetActive(!lobby.IsHost);
            _waiting.text = idle ? "Waiting for the host..." : "Joining the game...";
        }

        // ------------------------------------------------------------------ layout

        private void BuildMain()
        {
            _main = Screen("Main");

            TMP_Text title = Text(_main, Title, 84f, UiKit.TextColor, true);
            Row(title.rectTransform, 40f, 100f, 1200f);
            _account = Text(_main, "", 26f, UiKit.Muted, false);
            Row(_account.rectTransform, 140f, 36f, 1400f);

            RectTransform panel = Panel(_main, "Play", 195f, 800f);
            Heading(panel, "Create a lobby");
            RectTransform access = HorizontalRow(panel, 60f);
            _publicButton = Button(access, "Anyone with the code", 24f, UiKit.ButtonColor, () => _friendsOnly = false, -1f);
            _friendsButton = Button(access, "Friends only", 24f, UiKit.ButtonColor, () => _friendsOnly = true, -1f);
            _accessHint = Text(panel, "", 22f, UiKit.Muted, false);
            UiKit.Size(_accessHint, -1f, 28f);
            _createButton = Button(panel, "Create lobby", 32f, UiKit.Accent, () => Session.CreateLobby(_friendsOnly), -1f);
            UiKit.Size(_createButton, -1f, 72f);

            Heading(panel, "Join a lobby");
            RectTransform join = HorizontalRow(panel, 66f);
            _codeInput = UiKit.MakeInput(join, "Code or lobby id", _style.mediumFont, 28f);
            UiKit.Size(_codeInput, 0f, -1f, 1f);
            _codeInput.characterLimit = 24;
            _codeInput.onSubmit.AddListener(text => Session.Join(text));
            _pasteButton = Button(join, "Paste", 24f, UiKit.ButtonColor, () => _codeInput.text = GUIUtility.systemCopyBuffer.Trim(), 130f);
            _joinButton = Button(join, "Join", 28f, UiKit.Accent, () => Session.Join(_codeInput.text), 150f);

            RectTransform bottom = HorizontalRow(panel, 62f);
            Button(bottom, "Settings", 26f, UiKit.ButtonColor, OpenSettings, -1f);
            Button(bottom, "Quit", 26f, UiKit.Danger, Quit, -1f);

            RectTransform lan = Panel(_main, "Lan", 822f, 800f);
            RectTransform row = HorizontalRow(lan, 50f);
            TMP_Text label = Text(row, "LAN (testing)", 22f, UiKit.Muted, false);
            UiKit.Size(label, 160f, -1f);
            _hostLanButton = Button(row, "Host LAN", 22f, UiKit.ButtonColor, () => Session.HostLan(), 150f);
            _ipInput = UiKit.MakeInput(row, "IP (empty = this PC)", _style.mediumFont, 22f);
            UiKit.Size(_ipInput, 0f, -1f, 1f);
            _joinLanButton = Button(row, "Join LAN", 22f, UiKit.ButtonColor, () => Session.JoinLan(_ipInput.text), 150f);
        }

        private void BuildLobby()
        {
            _lobby = Screen("Lobby");
            RectTransform panel = Panel(_lobby, "Panel", 120f, 800f);

            _lobbyName = Text(panel, "", 44f, UiKit.TextColor, true);
            _lobbyName.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.Size(_lobbyName, -1f, 60f);

            RectTransform codeRow = HorizontalRow(panel, 100f);
            _codeRow = codeRow.gameObject;
            _code = Text(codeRow, "", 76f, UiKit.Accent, true);
            _code.characterSpacing = 12f;
            UiKit.Size(_code, 0f, -1f, 1f);
            Button copy = Button(codeRow, "Copy", 28f, UiKit.ButtonColor, Copy, 170f);
            _copyLabel = copy.GetComponentInChildren<TMP_Text>();
            _codeHint = Text(panel, "", 24f, UiKit.Muted, false);
            UiKit.Size(_codeHint, -1f, 34f);

            _slots = new TMP_Text[Session != null && Session.Lobby != null ? Session.Lobby.MaxMembers : 4];
            for (int i = 0; i < _slots.Length; i++)
            {
                Image row = UiKit.Box(panel, "Slot", UiKit.Row);
                UiKit.Size(row, -1f, 62f);
                _slots[i] = Text(row.transform, "", 28f, UiKit.TextColor, false);
                _slots[i].alignment = TextAlignmentOptions.MidlineLeft;
                _slots[i].textWrappingMode = TextWrappingModes.NoWrap;
                UiKit.Place(_slots[i].rectTransform, Vector2.zero, Vector2.one, new Vector2(24f, 0f), new Vector2(-24f, 0f));
            }

            _inviteButton = Button(panel, "Invite friends", 28f, UiKit.ButtonColor, () => Session.InviteFriends(), -1f);
            UiKit.Size(_inviteButton, -1f, 68f);
            _startButton = Button(panel, "Start", 34f, UiKit.Accent, () => Session.StartGame(), -1f);
            UiKit.Size(_startButton, -1f, 76f);
            _waiting = Text(panel, "", 30f, UiKit.Muted, false);
            UiKit.Size(_waiting, -1f, 76f);
            _leaveButton = Button(panel, "Leave", 28f, UiKit.Danger, () => Session.Leave(), -1f);
            UiKit.Size(_leaveButton, -1f, 68f);
        }

        private RectTransform Screen(string name)
        {
            // A fixed reference-sized column in the middle: on taller screens (4:3, 16:10) it stays centred.
            RectTransform r = UiKit.NewRect(name, _root);
            UiKit.Center(r, UiKit.ReferenceResolution);
            return r;
        }

        /// <summary>Places a rect centred horizontally, <paramref name="top"/> pixels below the top edge.</summary>
        private static void Row(RectTransform r, float top, float height, float width) =>
            UiKit.Place(r, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-width * 0.5f, -top - height), new Vector2(width * 0.5f, -top));

        /// <summary>A dark box that grows downwards with its rows.</summary>
        private static RectTransform Panel(Transform parent, string name, float top, float width)
        {
            Image box = UiKit.Box(parent, name, UiKit.Panel);
            RectTransform r = box.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1f);
            r.sizeDelta = new Vector2(width, 0f);
            r.anchoredPosition = new Vector2(0f, -top);
            var layout = UiKit.Layout<VerticalLayoutGroup>(box.gameObject, 12f, 24);
            layout.childForceExpandWidth = true;
            box.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return r;
        }

        private static RectTransform HorizontalRow(Transform parent, float height)
        {
            RectTransform r = UiKit.NewRect("Row", parent);
            var layout = UiKit.Layout<HorizontalLayoutGroup>(r.gameObject, 12f);
            layout.childForceExpandHeight = true;
            layout.childAlignment = TextAnchor.MiddleCenter;
            UiKit.Size(r, -1f, height);
            return r;
        }

        private void Heading(Transform parent, string text)
        {
            TMP_Text t = Text(parent, text, 30f, UiKit.TextColor, true);
            t.alignment = TextAlignmentOptions.BottomLeft;
            UiKit.Size(t, -1f, 42f);
        }

        private TMP_Text Text(Transform parent, string text, float size, Color color, bool bold) =>
            UiKit.Label(parent, text, bold ? _style.boldFont : _style.mediumFont, size, color, TextAlignmentOptions.Center);

        /// <summary>Width -1 = share the row equally.</summary>
        private Button Button(Transform parent, string text, float size, Color color, UnityAction onClick, float width)
        {
            Button b = UiKit.MakeButton(parent, text, _style.boldFont, size, color, onClick, out _);
            UiKit.Size(b, width < 0f ? 0f : width, -1f, width < 0f ? 1f : 0f);
            return b;
        }
    }
}
