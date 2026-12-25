// EditMode check of the mansion data tables (rooms, doors, stairs, furniture, props, markers).
using NUnit.Framework;

namespace FriendSloppy.Samples.Mansion.Editor.Tests
{
    public class MansionLayoutTests
    {
        [Test]
        public void MansionData_HasNoProblems() => Assert.That(MansionChecks.Run(), Is.Empty);
    }
}
