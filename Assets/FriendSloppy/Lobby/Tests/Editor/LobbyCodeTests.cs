using NUnit.Framework;

namespace FriendSloppy.Lobby.Tests
{
    public class LobbyCodeTests
    {
        [Test]
        public void GeneratedCodeHasSixCharactersWithoutLookAlikes()
        {
            var random = new System.Random(1);
            for (int i = 0; i < 500; i++)
            {
                string code = LobbyCode.Generate(random);
                Assert.AreEqual(LobbyCode.Length, code.Length);
                Assert.AreEqual(-1, code.IndexOfAny(new[] { '0', 'O', '1', 'I', 'L' }), code);
                Assert.IsTrue(LobbyCode.TryParse(code, out string parsed, out _));
                Assert.AreEqual(code, parsed);
            }
        }

        [Test]
        public void CodeIgnoresCaseAndSpaces()
        {
            Assert.IsTrue(LobbyCode.TryParse("  ab2cd9 \n", out string code, out ulong id));
            Assert.AreEqual("AB2CD9", code);
            Assert.AreEqual(0UL, id);
        }

        [Test]
        public void LongNumberIsALobbyId()
        {
            Assert.IsTrue(LobbyCode.TryParse(" 109775240000000000 ", out string code, out ulong id));
            Assert.IsNull(code);
            Assert.AreEqual(109775240000000000UL, id);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("ABC")]
        [TestCase("ABCDEFG")]
        [TestCase("ABCDE0")]
        [TestCase("AB-DEF")]
        [TestCase("12345678901234567890123")]
        [TestCase("000000000000000000")]
        public void OtherTextIsRejected(string text) => Assert.IsFalse(LobbyCode.TryParse(text, out _, out _));

        [Test]
        public void LaunchArgumentGivesTheLobbyId()
        {
            Assert.AreEqual(109775240000000000UL,
                LobbyCode.FromLaunchArguments(new[] { "game.exe", "+connect_lobby", "109775240000000000" }));
            Assert.AreEqual(0UL, LobbyCode.FromLaunchArguments(new[] { "game.exe", "+connect_lobby" }));
            Assert.AreEqual(0UL, LobbyCode.FromLaunchArguments(new[] { "game.exe" }));
        }
    }
}
