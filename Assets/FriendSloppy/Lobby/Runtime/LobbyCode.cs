// Pure lobby text rules: join code generation, "code or lobby id?" parsing and the Steam invite launch argument.
// No Steam calls here, so it is unit tested (Lobby/Tests).
using System;

namespace FriendSloppy.Lobby
{
    public static class LobbyCode
    {
        public const int Length = 6;

        // No look-alikes: 0 / O, 1 / I / L.
        public const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

        // Shortest text treated as a numeric Steam lobby id (real ids have 18 digits).
        private const int MinIdDigits = 15;

        private const string ConnectArgument = "+connect_lobby";

        public static string Generate(Random random)
        {
            var chars = new char[Length];
            for (int i = 0; i < Length; i++) chars[i] = Alphabet[random.Next(Alphabet.Length)];
            return new string(chars);
        }

        /// <summary>
        /// True when the text is a join code (<paramref name="code"/> set, upper case) or a lobby id
        /// (<paramref name="lobbyId"/> set). Surrounding spaces and letter case are ignored.
        /// </summary>
        public static bool TryParse(string text, out string code, out ulong lobbyId)
        {
            code = null;
            lobbyId = 0;
            text = text?.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(text)) return false;

            if (text.Length >= MinIdDigits) return ulong.TryParse(text, out lobbyId) && lobbyId != 0;

            if (text.Length != Length) return false;
            foreach (char c in text)
                if (Alphabet.IndexOf(c) < 0) return false;

            code = text;
            return true;
        }

        /// <summary>Lobby id after "+connect_lobby" (Steam starts the game like this for an accepted invite), else 0.</summary>
        public static ulong FromLaunchArguments(string[] args)
        {
            for (int i = 0; args != null && i < args.Length - 1; i++)
                if (args[i] == ConnectArgument && ulong.TryParse(args[i + 1], out ulong id)) return id;
            return 0;
        }
    }
}
