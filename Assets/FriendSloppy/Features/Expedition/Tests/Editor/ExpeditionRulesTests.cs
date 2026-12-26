// EditMode tests of the pure expedition rules.
using NUnit.Framework;

namespace FriendSloppy.Features.Expedition.Tests
{
    public class ExpeditionRulesTests
    {
        [Test]
        public void QuotaGrowsPerLevel()
        {
            Assert.AreEqual(100, ExpeditionRules.Quota(100, 0, 1.25f));
            Assert.AreEqual(125, ExpeditionRules.Quota(100, 1, 1.25f));
            Assert.AreEqual(156, ExpeditionRules.Quota(100, 2, 1.25f));
        }

        [Test]
        public void GhostsAreNotCounted()
        {
            var counts = ExpeditionRules.Count(new[] { 1, 2, 3 }, id => id == 3, id => id != 2);
            Assert.AreEqual((1, 2), counts);
        }

        [Test]
        public void NextMapWraps()
        {
            Assert.AreEqual(1, ExpeditionRules.NextMap(0, 2));
            Assert.AreEqual(0, ExpeditionRules.NextMap(1, 2));
            Assert.AreEqual(0, ExpeditionRules.NextMap(0, 0));
        }

        [Test]
        public void AllReadyNeedsEveryPlayer()
        {
            Assert.IsFalse(ExpeditionRules.AllReady(0, 0));
            Assert.IsFalse(ExpeditionRules.AllReady(1, 2));
            Assert.IsTrue(ExpeditionRules.AllReady(2, 2));
        }

        [Test]
        public void CountdownFiresOnceAndRestartsAfterCancel()
        {
            var countdown = new Countdown();
            Assert.IsFalse(countdown.Tick(true, 2f, 3f));
            Assert.IsFalse(countdown.Tick(false, 2f, 3f)); // somebody got out
            Assert.IsFalse(countdown.Running);
            Assert.IsFalse(countdown.Tick(true, 2f, 3f));  // full time again
            Assert.IsTrue(countdown.Tick(true, 1f, 3f));
            Assert.IsFalse(countdown.Running);
        }

        [Test]
        public void CountdownNumberFollowsServerTime()
        {
            Assert.AreEqual(0, ExpeditionRules.SecondsLeft(0d, 100d));
            Assert.AreEqual(5, ExpeditionRules.SecondsLeft(105d, 100d));
            Assert.AreEqual(1, ExpeditionRules.SecondsLeft(105d, 104.5d));
            Assert.AreEqual(1, ExpeditionRules.SecondsLeft(105d, 105.2d)); // never 0 while still counting
        }

        [Test]
        public void SignShowsCounterThenRedCountdown()
        {
            Assert.AreEqual("Players 1/2", ExpeditionRules.SignText(1, 2, 0, false));
            StringAssert.Contains("<color=#FF2020>", ExpeditionRules.SignText(2, 2, 5, false));
            StringAssert.Contains(">5<", ExpeditionRules.SignText(2, 2, 5, false));
        }

        [Test]
        public void DayGrowsWithEveryWonRound()
        {
            var state = new ExpeditionState();
            Assert.AreEqual(1, ExpeditionRules.Day(state.QuotaLevel));
            state.Depart();
            state.TryReport(true);
            Assert.AreEqual(2, ExpeditionRules.Day(state.QuotaLevel));
        }

        [Test]
        public void ResultCountsOnceAndOnlyOnExpedition()
        {
            var state = new ExpeditionState();
            Assert.IsFalse(state.TryReport(true)); // waiting room
            state.Depart();
            Assert.IsTrue(state.TryReport(true));
            Assert.IsFalse(state.TryReport(true)); // twice
            Assert.AreEqual(1, state.QuotaLevel);
            state.Depart();
            Assert.IsTrue(state.TryReport(false));
            Assert.AreEqual(1, state.QuotaLevel);
        }
    }
}
