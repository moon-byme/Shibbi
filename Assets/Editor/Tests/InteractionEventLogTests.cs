using NUnit.Framework;
using Petble.Interaction;
using UnityEngine;

namespace Petble.Tests.EditMode
{
    public sealed class InteractionEventLogTests
    {
        private GameObject root;
        private InteractionEventLog log;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("InteractionEventLogTests");
            log = root.AddComponent<InteractionEventLog>();
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null)
                Object.DestroyImmediate(root);
        }

        [Test]
        public void RecordPreservesAttemptActivityOriginAndSelectionMetadata()
        {
            var sample = new PointerSample(new Vector2(.5f, .5f), Time.realtimeSinceStartupAsDouble,
                true, PointerDataKind.SyntheticTest, "edit-mode-test");
            log.Record("attempt-1", "selection_completed", sample, 2f, activity: "rest",
                requestOrigin: "automatic");
            Assert.That(log.Records, Has.Count.EqualTo(1));
            var record = log.Records[0];
            Assert.That(record.attemptId, Is.EqualTo("attempt-1"));
            Assert.That(record.activityId, Is.EqualTo("rest"));
            Assert.That(record.requestOrigin, Is.EqualTo("automatic"));
            Assert.That(record.selectionSeconds, Is.EqualTo(2f));
            Assert.That(record.selectionDurationAvailable, Is.True);
            Assert.That(record.simulated, Is.True);
            Assert.That(record.dataKind, Is.EqualTo(nameof(PointerDataKind.SyntheticTest)));
        }

        [Test]
        public void ExportContainsTechnicalPurposeAndRecordedEvents()
        {
            var sample = new PointerSample(new Vector2(.5f, .5f), Time.realtimeSinceStartupAsDouble,
                true, PointerDataKind.MouseSimulation, "mouse-debug");
            log.Record("attempt-2", "activity_ended", sample, activity: "rest",
                requestOrigin: "child_initiated");
            var json = log.ToJson();
            Assert.That(json, Does.Contain("technical-interaction-events"));
            Assert.That(json, Does.Contain("activity_ended"));
            Assert.That(json, Does.Contain("child_initiated"));
        }
    }
}
