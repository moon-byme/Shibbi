using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Petble.Activities;
using Petble.Interaction;
using Petble.Communication;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Petble.Tests.EditMode
{
    public class CatalogTests
    {
        [TestCase("rest")]
        [TestCase("give-paw")]
        [TestCase("affection")]
        [TestCase("play")]
        [TestCase("music")]
        public void CatalogControlsEligibility(string id)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ActivityCatalog>("Assets/Activities/ActivityCatalog.asset");
            Assert.IsNotNull(catalog);
            var item = catalog.activities.Single(a => a.id == id);
            Assert.IsTrue(item.mandatory);
            var model = new ProgressionModel(catalog.activities);
            Assert.AreEqual(item.implemented, model.TryComplete(id, "first", out _));
            Assert.AreEqual(item.implemented ? 5 : 0, model.Total);
            Assert.IsFalse(model.TryComplete(id, "first", out _));
            Assert.AreEqual(0, model.Level);
        }
    }

    public class ActivityFlowTests
    {
        sealed class InputSource : IInteractionPointerSource
        {
            public Vector2 Point = Outside;
            public bool Valid = true;
            public double Age;
            public PointerSample ReadSample() => new PointerSample(Point, Time.realtimeSinceStartupAsDouble - Age,
                Valid, PointerDataKind.SyntheticTest, "flow-test");
        }

        static Vector2 Outside => new Vector2(.97f, .08f);
        static T Find<T>() where T : Component => UnityEngine.Object.FindAnyObjectByType<T>();

        static IEnumerator Until(Func<bool> ready, string stage, float seconds = 12)
        {
            double end = Time.realtimeSinceStartupAsDouble + seconds;
            while (!ready())
            {
                Assert.Less(Time.realtimeSinceStartupAsDouble, end, stage);
                yield return null;
            }
        }

        [UnitySetUp]
        public IEnumerator Open()
        {
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                    Assert.Ignore("Save open scenes before running this suite.");
            yield return new EnterPlayMode();
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "SampleScene")
                yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("SampleScene");
            yield return Until(() => Find<RestInterfaceView>() != null &&
                Find<RestInterfaceView>().transform.Find("ShibiPanel/Activity-rest") != null, "HUD initialization", 30);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }

        [UnityTest] public IEnumerator Rest() => Exercise("rest");
        [UnityTest] public IEnumerator GivePaw() => Exercise("give-paw");
        [UnityTest] public IEnumerator Affection() => Exercise("affection");

        [UnityTest] public IEnumerator RestIcon() => ExerciseIcon("rest");
        [UnityTest] public IEnumerator GivePawIcon() => ExerciseIcon("give-paw");
        [UnityTest] public IEnumerator AffectionIcon() => ExerciseIcon("affection");
        [UnityTest] public IEnumerator BallIcon() => ExerciseIcon("play");

        [UnityTest] public IEnumerator DisableDuringRest() => ExerciseIcon("rest", true);
        [UnityTest] public IEnumerator DisableDuringGivePaw() => ExerciseIcon("give-paw", true);
        [UnityTest] public IEnumerator DisableDuringAffection() => ExerciseIcon("affection", true);
        [UnityTest] public IEnumerator DisableDuringBall() => ExerciseIcon("play", true);

        static IEnumerator ExerciseIcon(string id, bool disable = false)
        {
            var session = Find<RestActivityController>();
            var needs = Find<PetNeedsController>();
            var input = new InputSource();
            Find<PointerInputRouter>().SetSource(input);
            session.Cancel();
            var icon = (RectTransform)Find<RestInterfaceView>().transform.Find("ShibiPanel/Activity-" + id);
            Assert.IsNotNull(icon, id);
            var menu = icon.GetComponent<DwellSelector>();
            if (id == "play" && session.GetComponent("BallActivity") == null)
            {
                Assert.IsNull(menu, "Ball icon must be inert without an activity");
                Assert.Ignore("BallActivity unavailable in this build");
            }
            Assert.IsNotNull(menu, id);
            Assert.AreEqual(1.75f, menu.DwellSeconds, .001f);
            yield return Until(() => menu.IsArmed, "icon ready " + id);
            Vector2 center = RectTransformUtility.WorldToScreenPoint(null, icon.TransformPoint(icon.rect.center));
            var point = new Vector2(center.x / Screen.width, center.y / Screen.height);
            input.Point = point;
            yield return Until(() => menu.Progress > .2f, "partial icon");
            input.Age = 1;
            yield return Until(() => !menu.IsArmed && menu.Progress == 0, "discard stale sample");
            input.Age = 0;
            yield return new WaitForSecondsRealtime(2);
            Assert.IsNull(needs.ActiveNeed);
            Assert.AreEqual(0, menu.Progress);
            input.Point = Outside;
            yield return Until(() => menu.IsArmed, "leave after stale sample");
            input.Point = point;
            yield return Until(() => needs.ActiveNeed.HasValue, "icon request " + id);
            var request = session.EventLog.Records.Last(e => e.eventName == "request_presented");
            Assert.AreEqual(id, request.activityId);
            Assert.AreEqual("child_initiated", request.requestOrigin);
            bool bubble = needs.ThoughtBubble.IsRequested || needs.ThoughtBubble.IsVisible;
            input.Point = Outside;
            yield return Until(() => session.Selector.IsArmed, "target ready");
            Assert.AreEqual(2f, session.Selector.DwellSeconds, .001f);
            var paw = Find<GivePawActivity>();
            var affection = Find<AffectionActivity>();
            if (disable)
            {
                session.enabled = false;
                yield return new WaitForSecondsRealtime(2.2f);
                Assert.IsFalse(paw.IsActive || affection.IsActive, "Activity still active after session disable");
                Assert.IsFalse(needs.ThoughtBubble.IsVisible);
                Assert.IsFalse(menu.IsSelecting, "Menu still accepts input");
            }
            else if (paw.IsActive) paw.Cancel();
            else if (affection.IsActive) affection.Cancel();
            else session.Cancel();
            yield return Until(() => !needs.ActiveNeed.HasValue && !session.Selector.IsSelecting, "cancel");
            Assert.IsFalse(session.EventLog.Records.Any(e => e.attemptId == request.attemptId &&
                (e.eventName == "selection_completed" || e.eventName == "reward_granted")));
            Assert.AreEqual(0, Find<ProgressionController>().Model.Total);
            Assert.IsFalse(bubble, "A manual request should only show the halo");
        }

        static IEnumerator Exercise(string id)
        {
            var session = Find<RestActivityController>();
            var paw = Find<GivePawActivity>();
            var affection = Find<AffectionActivity>();
            var needs = Find<PetNeedsController>();
            var selector = session.Selector;
            var input = new InputSource();
            Find<PointerInputRouter>().SetSource(input);
            var canvas = Find<RestInterfaceView>().GetComponent<Canvas>();
            IDwellTarget target = Find<RestInteractionTarget>();
            Func<bool> request = session.TryRequestRest;
            Action cancel = session.Cancel;
            Action<bool> pause = value => { if (value) session.Pause(); else session.Resume(); };
            if (id == "give-paw")
            {
                target = paw;
                request = paw.TryRequest;
                cancel = paw.Cancel;
                pause = paw.SetPaused;
            }
            if (id == "affection")
            {
                target = affection;
                request = affection.TryRequest;
                cancel = affection.Cancel;
                pause = affection.SetPaused;
            }
            session.Cancel();
            var folder = Path.Combine("Artifacts", "Flows", id, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            void Capture(string name)
            {
                File.WriteAllText(Path.Combine(folder, name + ".json"), session.EventLog.ToJson());
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            }
            try
            {
                for (int round = 0; round < 2; round++)
                {
                    input.Point = Outside;
                    yield return Until(() => needs.IsBodyIdle && needs.ThoughtBubble.Opacity <= .001f, "idle");
                    Assert.IsTrue(request(), id);
                    var attempt = session.EventLog.Records.Last(e => e.activityId == id && e.eventName == "request_presented").attemptId;
                    int Count(string name) => session.EventLog.Records.Count(e => e.attemptId == attempt && e.eventName == name);
                    yield return Until(() => selector.IsArmed && needs.ThoughtBubble.IsVisible, "bubble and target");
                    Assert.IsTrue(target.ProjectArea(Camera.main, canvas.scaleFactor, out var center, out _));
                    var point = new Vector2(center.x / Screen.width, center.y / Screen.height);
                    Capture(round + "-request");
                    yield return new WaitForSecondsRealtime(.4f);
                    Assert.AreEqual(0, selector.Progress);
                    input.Point = point;
                    yield return Until(() => selector.Progress > .15f, "partial dwell");
                    if (round == 0)
                    {
                        input.Valid = false;
                        yield return Until(() => !selector.IsArmed && selector.Progress == 0, "loss");
                        yield return new WaitForSecondsRealtime(2.2f);
                        Assert.AreEqual(0, Count("selection_completed"));
                        input.Valid = true;
                        yield return new WaitForSecondsRealtime(.3f);
                        Assert.AreEqual(0, selector.Progress);
                        input.Point = Outside;
                        yield return Until(() => selector.IsArmed, "rearm");
                        input.Point = point;
                        yield return Until(() => selector.Progress > .1f, "re-entry");
                        pause(true);
                        yield return new WaitForSecondsRealtime(2.2f);
                        Assert.AreEqual(0, Count("selection_completed"));
                        pause(false);
                        yield return new WaitForSecondsRealtime(2.2f);
                        Assert.AreEqual(0, Count("selection_completed"), "Resume must require exit");
                        cancel();
                        yield return null;
                        Assert.AreEqual(0, Count("reward_granted"));
                        Assert.IsNull(needs.ActiveNeed);
                        continue;
                    }
                    Capture("partial");
                    // PNG encoding can stall the editor beyond the selector's frame limit.
                    // Re-enter through the real input path after such a reset.
                    yield return Until(() =>
                    {
                        input.Point = selector.IsArmed ? point : Outside;
                        return selector.Progress > .8f;
                    }, "near confirmation", 30);
                    Capture("near-full");
                    yield return Until(() =>
                    {
                        input.Point = selector.IsArmed ? point : Outside;
                        return Count("selection_completed") > 0;
                    }, "confirmation", 30);
                    Capture("confirmed");
                    yield return Until(() => Count("reward_granted") > 0, "reward");
                    Capture("reward");
                    yield return Until(() => Count("activity_ended") > 0, "end", 45);
                    Assert.IsTrue(needs.IsBodyIdle);
                    Capture("idle");
                    yield return null;
                    var names = session.EventLog.Records.Where(e => e.attemptId == attempt).Select(e => e.eventName);
                    string[] expected = { "request_presented", "selection_completed", "activity_completed",
                        "reward_granted", "activity_ended", "free_interval_started" };
                    CollectionAssert.AreEqual(expected, names.Where(n => expected.Contains(n)).ToArray());
                    Assert.AreEqual(5, Find<ProgressionController>().Model.Total);
                }
            }
            finally
            {
                File.WriteAllText(Path.Combine(folder, "events.json"), session.EventLog.ToJson());
            }
        }
    }
}
