using NUnit.Framework;
using Petble.Activities;

namespace Petble.Tests.EditMode
{
    public sealed class ProgressionModelTests
    {
        private static ActivityDefinition[] Catalog(bool implemented)
        {
            return new[]
            {
                new ActivityDefinition { id = "rest", mandatory = true, implemented = implemented },
                new ActivityDefinition { id = "give-paw", mandatory = true, implemented = implemented },
                new ActivityDefinition { id = "affection", mandatory = true, implemented = implemented },
                new ActivityDefinition { id = "play", mandatory = true, implemented = implemented },
                new ActivityDefinition { id = "music", mandatory = true, implemented = implemented }
            };
        }

        [Test]
        public void FirstCompletionGrantsFiveAndRepeatGrantsOne()
        {
            var model = new ProgressionModel(Catalog(true));
            Assert.That(model.TryComplete("rest", "rest-first", out var first), Is.True);
            Assert.That(first.Amount, Is.EqualTo(5));
            Assert.That(first.Total, Is.EqualTo(5));
            Assert.That(model.TryComplete("rest", "rest-repeat", out var repeat), Is.True);
            Assert.That(repeat.Amount, Is.EqualTo(1));
            Assert.That(repeat.Total, Is.EqualTo(6));
        }

        [Test]
        public void ReceiptIsIdempotent()
        {
            var model = new ProgressionModel(Catalog(true));
            Assert.That(model.TryComplete("rest", "same-receipt", out _), Is.True);
            Assert.That(model.TryComplete("rest", "same-receipt", out _), Is.False);
            Assert.That(model.Total, Is.EqualTo(5));
            Assert.That(model.CompletedActivities, Is.EqualTo(1));
        }

        [Test]
        public void UnimplementedUnknownAndInvalidReceiptsCannotAward()
        {
            var model = new ProgressionModel(Catalog(false));
            Assert.That(model.TryComplete("music", "music", out _), Is.False);
            Assert.That(model.TryComplete("unknown", "unknown", out _), Is.False);
            Assert.That(model.TryComplete("rest", "", out _), Is.False);
            Assert.That(model.TryComplete("rest", null, out _), Is.False);
            Assert.That(model.Total, Is.Zero);
        }

        [Test]
        public void RepetitionsCannotUnlockWhenMandatoryActivityIsMissing()
        {
            var definitions = Catalog(true);
            definitions[4].implemented = false;
            var model = new ProgressionModel(definitions);
            for (var i = 0; i < 30; i++)
                Assert.That(model.TryComplete("rest", "repeat-" + i, out _), Is.True);
            Assert.That(model.Total, Is.GreaterThanOrEqualTo(25));
            Assert.That(model.Level, Is.Zero);
            Assert.That(model.AccessoryUnlocked, Is.False);
        }

        [Test]
        public void FiveMandatoryFirstCompletionsUnlockExactlyAtTwentyFive()
        {
            var model = new ProgressionModel(Catalog(true));
            var ids = new[] { "rest", "give-paw", "affection", "play", "music" };
            for (var i = 0; i < ids.Length - 1; i++)
            {
                Assert.That(model.TryComplete(ids[i], ids[i] + "-first", out var grant), Is.True);
                Assert.That(grant.Amount, Is.EqualTo(5));
                Assert.That(model.Level, Is.Zero);
            }
            Assert.That(model.Total, Is.EqualTo(20));
            Assert.That(model.TryComplete(ids[4], ids[4] + "-first", out var final), Is.True);
            Assert.That(final.Amount, Is.EqualTo(5));
            Assert.That(final.Total, Is.EqualTo(25));
            Assert.That(final.Level, Is.EqualTo(1));
            Assert.That(model.AccessoryUnlocked, Is.True);
        }
    }
}
