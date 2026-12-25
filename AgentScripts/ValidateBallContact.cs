using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Petble.Activities;
using Petble.Communication;
using Petble.Interaction;
using UnityEditor;
using UnityEngine;

// Play Mode evidence runner for the current BallActivity owner. It exercises
// the production DwellSelector and PointerSample contract; it does not fake
// BallActivity state transitions.
public static class ValidateBallContact
{
    private const string Folder = "Artifacts/BallInteraction";
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly List<object> Checks = new List<object>();

    private sealed class TestPointer : IInteractionPointerSource
    {
        public Vector2 Point = new Vector2(.05f, .05f);
        public bool Valid = true;
        public double Age;
        public string Source = "synthetic-ball-pointer";

        public PointerSample ReadSample() => new PointerSample(
            Point, Time.realtimeSinceStartupAsDouble - Age, Valid,
            PointerDataKind.SyntheticTest, Source);
    }

    private static BallActivity Activity => UnityEngine.Object.FindAnyObjectByType<BallActivity>();
    private static RestActivityController Session => UnityEngine.Object.FindAnyObjectByType<RestActivityController>();
    private static BallInteractionTarget Target => UnityEngine.Object.FindAnyObjectByType<BallInteractionTarget>();
    private static PetNeedsController Needs => UnityEngine.Object.FindAnyObjectByType<PetNeedsController>();
    private static BallPawPassPreview Presentation => Activity != null ? Activity.GetComponent<BallPawPassPreview>() : null;
    private static BallStandPoseController Stand => Activity != null ? Activity.GetComponent<BallStandPoseController>() : null;

    private static async Task Wait(float seconds)
    {
        double end = EditorApplication.timeSinceStartup + seconds;
        while (EditorApplication.timeSinceStartup < end) await Task.Delay(20);
    }

    private static async Task Until(Func<bool> condition, string description, float seconds = 15)
    {
        double end = EditorApplication.timeSinceStartup + seconds;
        while (!condition() && EditorApplication.timeSinceStartup < end)
        {
            if (!Application.isPlaying) throw new Exception("Play Mode exited during validation.");
            await Task.Delay(20);
        }
        if (!condition()) throw new Exception("Timed out: " + description + ". State=" +
            (Activity == null ? "missing" : Activity.State.ToString()));
    }

    private static void Check(string name, bool passed, object detail = null)
    {
        Checks.Add(new { name, passed, detail });
        File.WriteAllText(Folder + "/tests.json", JsonConvert.SerializeObject(new { checks = Checks }, Formatting.Indented));
        if (!passed) throw new Exception("Failed: " + name);
    }

    private static async Task Capture(string name)
    {
        string path = Folder + "/" + name + ".png";
        if (File.Exists(path)) File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        await Until(() => File.Exists(path), "screenshot " + name, 3);
        await Wait(.1f);
    }

    private static Vector2 BallPoint()
    {
        Vector3 screen = Camera.main.WorldToScreenPoint(Target.Visual.position);
        return new Vector2(screen.x / Screen.width, screen.y / Screen.height);
    }

    private static int Count(string attempt, string eventName) =>
        Session.EventLog.Records.Count(e => e.attemptId == attempt && e.eventName == eventName);

    private static string CurrentAttempt() => Session.EventLog.Records.Last(
        e => e.activityId == "play" && e.eventName == "request_presented").attemptId;

    private static void InvokePrivate(string method, params object[] args)
    {
        MethodInfo info = typeof(BallActivity).GetMethod(method, PrivateInstance);
        if (info == null) throw new MissingMethodException(typeof(BallActivity).Name, method);
        info.Invoke(Activity, args);
    }

    private static async Task ArmAndEnter(TestPointer pointer)
    {
        pointer.Point = new Vector2(.05f, .05f);
        await Until(() => Session.Selector.IsArmed, "selector re-arm");
        pointer.Point = BallPoint();
        await Until(() => Session.Selector.IsInside, "pointer entered ball target");
    }

    public static async Task<string> WithTestCatalog()
    {
        if (!Application.isPlaying) throw new Exception("Enter a fresh Play Mode session.");
        var progress = UnityEngine.Object.FindAnyObjectByType<ProgressionController>();
        if (progress.Model.Total != 0) throw new Exception("Requires an empty test session.");
        var original = (ActivityCatalog)new SerializedObject(progress).FindProperty("catalog").objectReferenceValue;
        var copy = UnityEngine.Object.Instantiate(original);
        try
        {
            copy.activities.Single(item => item.id == "play").implemented = true;
            progress.Configure(copy);
            progress.ResetSession();
            return await Run();
        }
        finally
        {
            progress.Configure(original);
            progress.ResetSession();
            UnityEngine.Object.Destroy(copy);
        }
    }

    // Operator shortcuts isolate cancellation and recovery from the dwell checks in Run.
    public static async Task<object> Interruptions()
    {
        if (!Application.isPlaying || Activity == null || Activity.IsActive)
            throw new Exception("A free Play Mode session is required.");
        Directory.CreateDirectory(Folder);
        var router = UnityEngine.Object.FindAnyObjectByType<PointerInputRouter>();
        var model = UnityEngine.Object.FindAnyObjectByType<ProgressionController>().Model;
        int balance = model.Total;
        var destinations = new HashSet<string>();
        var attempts = new List<object>();
        var input = new TestPointer();
        router.SetSource(input);
        try
        {
            Session.Cancel();
            await Until(() => Needs.IsBodyIdle && !Needs.ThoughtBubble.IsVisible, "free session");
            for (int i = 0; i < 24 && (i < 5 || destinations.Count < 4); i++)
            {
                int stage = Math.Min(i, 4);
                if (!Activity.RequestForValidation()) throw new Exception("Request rejected " + i);
                string id = CurrentAttempt();
                if (stage > 0)
                {
                    Activity.CaptureForValidation();
                    await Until(() => Presentation.IsCarrying, "capture");
                    var location = Session.EventLog.Records.Single(e => e.attemptId == id &&
                        e.eventName == "launch_target_presented").reason;
                    destinations.Add(location);
                    await Until(() => Stand.IsStanding && !Stand.IsAnimating, "bow");
                }
                if (stage >= 2) Activity.ThrowForValidation();
                if (stage >= 3) await Until(() => Count(id, "ball_caught") == 1, "catch", 6);
                if (stage >= 4) await Until(() => Count(id, "return_to_idle_started") == 1, "home", 6);
                var phase = Activity.State;
                string[] phases = { "AwaitingGrab", "Carrying", "Throwing", "Reacting", "ReturningToIdle" };
                if (phase.ToString() != phases[stage]) throw new Exception("Unexpected phase " + phase);
                Session.Pause();
                Vector3 position = Target.Visual.position;
                await Wait(.65f);
                if (Activity.State != Petble.Activities.BallActivityState.Paused ||
                    Vector3.Distance(position, Target.Visual.position) > .01f || model.Total != balance)
                    throw new Exception("Pause failed in " + phase);
                Session.Resume();
                if (Activity.State != phase) throw new Exception("Resume failed in " + phase);
                Session.Cancel();
                await Wait(.35f);
                if (Target.Available || Activity.IsActive || !Needs.IsBodyIdle || Needs.ActiveNeed.HasValue ||
                    Session.Selector.IsSelecting || !Mathf.Approximately(Session.Selector.DwellSeconds, 2f) ||
                    Count(id,"cancelled") != 1 || Count(id,"reward_granted") != 0 || model.Total != balance)
                    throw new Exception("Cleanup failed in " + phase);
                attempts.Add(new { id, phase = phase.ToString() });
            }
            if (destinations.Count != 4) throw new Exception("Only " + destinations.Count + " destinations observed");
            return new { passed = attempts.Count, destinations, balance };
        }
        finally
        {
            if (Activity.IsActive) Session.Cancel();
            router.SetSource(null);
            File.WriteAllText(Folder + "/interruptions.json", JsonConvert.SerializeObject(new { attempts, destinations, balance }, Formatting.Indented));
        }
    }

    public static async Task<string> Run()
    {
        if (!Application.isPlaying) throw new Exception("Enter Play Mode.");
        var router = UnityEngine.Object.FindAnyObjectByType<PointerInputRouter>();
        var pointer = new TestPointer();
        Session.Selector.SetPointerSource(router);
        router.SetSource(pointer);
        try { return await Exercise(pointer); }
        finally
        {
            if (Application.isPlaying && router != null)
            {
                if (Session != null) File.WriteAllText(Folder + "/last-events.json", Session.EventLog.ToJson());
                router.SetSource(null);
                if (Activity != null && Activity.IsActive) Session.Cancel();
            }
        }
    }

    private static async Task<string> Exercise(TestPointer pointer)
    {
        if (!Application.isPlaying) throw new Exception("Enter Play Mode.");
        Directory.CreateDirectory(Folder);
        Checks.Clear();
        var model = UnityEngine.Object.FindAnyObjectByType<ProgressionController>().Model;
        int initialScore = model.Total;
        int expectedCredit = model.IsCompleted("play") ? 1 : 5;

        BallActivity activity = Activity;
        RestActivityController session = Session;
        BallInteractionTarget target = Target;
        if (activity == null || session == null || target == null)
            throw new Exception("BallActivity, RestActivityController or BallInteractionTarget is missing.");

        Check("Ball activity is configured", activity.IsReady && Presentation != null && Presentation.IsConfigured &&
            Stand != null && Stand.IsConfigured,
            new { state = activity.State.ToString(), playBow = Stand != null && Stand.UsesPlayBowClip });

        session.Cancel();
        await Until(() => !activity.IsActive && activity.State == Petble.Activities.BallActivityState.Idle,
            "stable Idle before Ball request");
        Vector3 originalPosition = target.transform.position;
        var dog = GameObject.Find("baby").GetComponentsInChildren<SkinnedMeshRenderer>()
            .OrderByDescending(r => r.bounds.size.sqrMagnitude).First();
        var bow = Stand.PlayBowRenderer;
        var joints = bow.bones.Where(b => b != null).Distinct().ToArray();

        float height = dog.bounds.size.y;
        Check("Ball is hidden outside the activity", !target.Available);

        Check("Request starts Ball through the activity owner", activity.RequestForValidation());
        await Until(() => activity.State == Petble.Activities.BallActivityState.AwaitingGrab, "Ball invitation");
        string attempt = CurrentAttempt();
        await Wait(.2f);
        Check("Invitation shows an accessible ball on the rug", target.Available && target.Project(Camera.main, 1, out _, out _) &&
            Vector3.Distance(originalPosition, target.transform.position) < .001f);
        Check("Manual Play shows only the halo", Needs.ActiveNeed == PetNeedType.Play &&
            !Needs.ThoughtBubble.IsVisible && GameObject.Find("BallActivityHalo") != null);
        await Capture("01-request-halo");

        await Wait(.45f);
        Check("No response does not complete Ball",
            activity.State == Petble.Activities.BallActivityState.AwaitingGrab && Count(attempt, "selection_completed") == 0,
            new { state = activity.State.ToString(), activeNeed = Needs.ActiveNeed.ToString(), selecting = session.Selector.IsSelecting,
                armed = session.Selector.IsArmed, inside = session.Selector.IsInside, progress = session.Selector.Progress,
                selected = Count(attempt, "selection_completed") });
        await ArmAndEnter(pointer);
        await Wait(.35f);
        Check("Partial dwell is visible through the shared selector",
            session.Selector.Progress > .1f && session.Selector.Progress < .9f,
            new { progress = session.Selector.Progress });
        await Capture("02-partial-dwell");

        session.Pause();
        await Wait(.2f);
        Check("Pause stops Ball dwell", activity.State == Petble.Activities.BallActivityState.Paused &&
            session.Selector.Progress == 0 && Count(attempt, "selection_completed") == 0);
        await Capture("03-paused");
        session.Resume();
        await Wait(.25f);
        Check("Resume requires a fresh exit and re-entry",
            activity.State == Petble.Activities.BallActivityState.AwaitingGrab && session.Selector.Progress == 0);
        await ArmAndEnter(pointer);
        await Until(() => activity.State == Petble.Activities.BallActivityState.Carrying, "ball capture after dwell", 8);

        Check("Dwell confirms Ball exactly once", Count(attempt, "selection_completed") == 1);
        Check("Ball capture enters carrying presentation", Presentation.IsCarrying && session.Selector.IsSelecting);
        Check("Play_Bow clip is the configured standing asset", Stand.UsesPlayBowClip &&
            session.EventLog.Records.Any(e => e.attemptId == attempt && e.eventName == "play_bow_started" && e.reason == "Play_Bow"));
        GameObject halo = GameObject.Find("BallActivityHalo");
        await Wait(.25f);
        var floor = GameObject.Find("BallLaunchHalo");
        Check("Only the floor halo is visible after capture", floor && floor.GetComponent<Renderer>().enabled &&
            halo && halo.GetComponent<CanvasGroup>().alpha < .01f && !halo.transform.Find("LaunchProgress"));
        await Until(() => Stand.IsStanding && !Stand.IsAnimating, "Play_Bow hold", 5);
        await Capture("04-carrying-play-bow");
        Check("Imported model replaces seated mesh during carry", bow.enabled && bow.gameObject.activeInHierarchy && !dog.enabled);
        var head = joints.Single(j => j.name == "Head");
        var hips = joints.Single(j => j.name == "Hips");
        Check("Play_Bow holds the head below the hips", head.position.y < hips.position.y);
        float minHead = head.position.y, maxHead = minHead;
        bool staysLow = true;

        for (int sample = 0; sample < 26; sample++)
        {
            await Wait(.1f);
            minHead = Mathf.Min(minHead, head.position.y);
            maxHead = Mathf.Max(maxHead, head.position.y);
            staysLow &= head.position.y < hips.position.y;
        }

        int lossesBeforeInterruption = Count(attempt, "tracking_lost");
        pointer.Age = 1;
        await Wait(.25f);
        Check("Stale carry sample cannot earn points", !Presentation.CarryInputFresh && Count(attempt, "reward_granted") == 0);
        pointer.Valid = false;
        pointer.Age = 0;
        await Wait(.25f);
        Check("Tracking loss during carry does not complete Ball", activity.State == Petble.Activities.BallActivityState.Carrying &&
            Count(attempt, "reward_granted") == 0 && Count(attempt, "tracking_lost") == lossesBeforeInterruption + 1);
        pointer.Valid = true;
        Vector3 contact = Camera.main.WorldToViewportPoint(bow.bounds.center);
        pointer.Point = new Vector2(contact.x, contact.y);
        await Wait(1.65f);
        Check("No direct delivery", Count(attempt, "reward_granted") == 0 && Presentation.IsCarrying);
        Presentation.ProjectArea(Camera.main, 1, out var center, out _);
        var goal = new Vector2(center.x / Screen.width, center.y / Screen.height);
        pointer.Point = goal;
        await Wait(.55f);
        Check("Launch dwell progresses", session.Selector.Progress > 0);
        Check("Destination uses the shorter dwell", Mathf.Approximately(session.Selector.DwellSeconds, 1.5f));
        await Capture("04b-aim");
        pointer.Point = new Vector2(.5f,.8f);
        await Wait(.2f);
        Check("Exit resets launch dwell", session.Selector.Progress == 0);
        pointer.Point = goal;
        await Until(() => Count(attempt, "ball_launched") == 1, "launch through dwell", 5);
        session.Pause();
        var frozen = target.Visual.position;
        await Capture("04c-flight-paused");
        await Wait(.35f);
        Check("Pause freezes flight", Vector3.Distance(frozen, target.Visual.position) < .001f);
        session.Resume();
        await Until(() => Count(attempt, "ball_caught") == 1, "catch on rebound", 5);
        Check("No reward until home", target.Available && Count(attempt, "reward_granted") == 0);
        await Capture("05-carrying-home");
        await Until(() => Count(attempt, "return_to_idle_started") == 1, "arrival home", 5);
        await Capture("05b-settle");
        await Until(() => activity.State == Petble.Activities.BallActivityState.Idle, "Ball return to stable Idle", 5);
        Check("Cut restores seated dog without release", !target.Available && dog.enabled &&
            !bow.gameObject.activeInHierarchy && Count(attempt, "ball_released") == 0);
        Check("Home credits once", Count(attempt, "reward_granted") == 1 && Count(attempt, "activity_completed") == 1);
        Check("Credit matches completion history", model.Total - initialScore == expectedCredit,
            new { initialScore, expectedCredit, total = model.Total });
        Check("Capture dwell restored", Mathf.Approximately(session.Selector.DwellSeconds, 2f));
        Check("Ball emits one activity_ended after return", Count(attempt, "activity_ended") == 1 &&
            Count(attempt, "free_interval_started") == 1);
        await Capture("06-idle-after-reward");

        string[] expected = { "request_presented", "target_entered", "selection_completed", "play_bow_started",
            "tracking_lost", "ball_launched", "ball_caught", "return_to_idle_started", "activity_completed", "reward_granted", "activity_ended", "free_interval_started" };
        string[] actual = session.EventLog.Records.Where(e => e.attemptId == attempt).Select(e => e.eventName).ToArray();
        Check("Ball trace contains the contract events in order",
            actual.Where(name => expected.Contains(name) && name != "target_entered" && name != "tracking_lost")
                .SequenceEqual(expected.Where(name => name != "target_entered" && name != "tracking_lost")) &&
            actual.TakeWhile(name => name != "selection_completed").Contains("target_entered"),
            new { expected, actual });

        // Capturing the reward can consume several frames. Measure the interval
        // between its actual markers instead of polling the remaining time.
        await Until(() => Count(attempt, "free_interval_finished") == 1, "Ball free interval", 20);
        double IntervalMarker(string name) => session.EventLog.Records.Single(e =>
            e.attemptId == attempt && e.eventName == name).monotonicSeconds;
        double elapsed = IntervalMarker("free_interval_finished") - IntervalMarker("free_interval_started");
        double creditDelay = IntervalMarker("reward_granted") - IntervalMarker("return_to_idle_started");
        double settle = IntervalMarker("activity_ended") - IntervalMarker("return_to_idle_started");
        Check("Reward follows fade and ends before Idle", creditDelay >= .14 && settle >= .54 && settle > creditDelay,
            new { creditDelay, settle });
        Check("All reward tokens reached the HUD", Count(attempt, "reward_token_arrived") == expectedCredit);
        Check("Ball allows seven seconds before the next automatic request", elapsed >= 7.0, new { elapsed });
        File.WriteAllText(Folder + "/events-synthetic.json", session.EventLog.ToJson());
        // The wait above exceeds the original loop duration.
        Check("Play_Bow keeps moving without standing up", staysLow && height > 0 && maxHead - minHead > height * .005f,
            new { minHead, maxHead, height, staysLow });
        string json = JsonConvert.SerializeObject(new
        {
            passed = Checks.Count,
            activity = "Ball",
            attempt,
            dwellSeconds = session.Selector.DwellSeconds,
            checks = Checks,
            trace = actual
        }, Formatting.Indented);
        File.WriteAllText(Folder + "/tests.json", json);
        return json;
    }
}
