using NUnit.Framework;
using Petble.Interaction;
using UnityEngine;

namespace Petble.Tests.EditMode
{
    public sealed class PointerSampleTests
    {
        [Test]
        public void FreshValidSampleIsAccepted()
        {
            var now = 10d;
            var sample = new PointerSample(new Vector2(.5f, .5f), now - .1d, true,
                PointerDataKind.SyntheticTest, "test");
            Assert.That(sample.IsFresh(now), Is.True);
        }

        [Test]
        public void StaleFutureAndInvalidSamplesAreRejected()
        {
            var now = 10d;
            Assert.That(new PointerSample(new Vector2(.5f, .5f), now - .251d, true,
                PointerDataKind.SyntheticTest, "test").IsFresh(now), Is.False);
            Assert.That(new PointerSample(new Vector2(.5f, .5f), now + .051d, true,
                PointerDataKind.SyntheticTest, "test").IsFresh(now), Is.False);
            Assert.That(new PointerSample(new Vector2(-.01f, .5f), now, true,
                PointerDataKind.SyntheticTest, "test").IsFresh(now), Is.False);
            Assert.That(new PointerSample(new Vector2(float.NaN, .5f), now, true,
                PointerDataKind.SyntheticTest, "test").IsFresh(now), Is.False);
            Assert.That(new PointerSample(new Vector2(.5f, .5f), now, false,
                PointerDataKind.SyntheticTest, "test").IsFresh(now), Is.False);
        }
    }
}
