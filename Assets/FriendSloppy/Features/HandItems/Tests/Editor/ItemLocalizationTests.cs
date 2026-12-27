using NUnit.Framework;
using UnityEngine.Localization;

namespace FriendSloppy.Features.HandItems.Tests
{
    public class ItemLocalizationTests
    {
        [Test]
        public void WithoutSettings_FetchFinishesAtOnceAndNeverCreatesSettings()
        {
            Assume.That(ItemInteractLocalization.IsAvailable, Is.False, "Project has Localization settings.");
            void Listener(Locale _) { }
            ItemInteractLocalization.AddLocaleListener(Listener);
            ItemInteractLocalization.RemoveLocaleListener(Listener);

            bool completed = false;
            string result = "unset";
            var fetch = ItemInteractLocalization.FetchString(ItemInteractLocalization.PickUpTooltipKey, value =>
            {
                completed = true;
                result = value;
            });

            Assert.IsFalse(fetch.MoveNext());
            Assert.IsTrue(completed);
            Assert.IsNull(result);
            Assert.IsFalse(ItemInteractLocalization.IsAvailable);
        }
    }
}
