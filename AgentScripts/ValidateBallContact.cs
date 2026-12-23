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
        var joints = dog.bones.Where(b => b != null).Distinct().ToArray();
        var initial = joints.Select(b => b.position).ToArray();
        float height = dog.bounds.size.y;
        Check("Ball starts from the serialized scene position", target.Available);
        Check("Ball target projects inside the safe area", target.Project(Camera.main, 1, out _, out _));

        Check("Request starts Ball through the activity owner", activity.RequestForValidation());
        await Until(() => activity.State == Petble.Activities.BallActivityState.AwaitingGrab, "Ball invitation");
        string attempt = CurrentAttempt();
        await Wait(.2f);
        Check("Request leaves Ball at its serialized position",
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
        pointer.Point = new Vector2(.05f, .05f);
        await Wait(.15f);
        pointer.Point = BallPoint();
        await Until(() => activity.State == Petble.Activities.BallActivityState.Carrying, "ball capture after dwell", 8);

        Check("Dwell confirms Ball exactly once", Count(attempt, "selection_completed") == 1);
        Check("Ball capture enters carrying presentation", Presentation.IsCarrying && !session.Selector.IsSelecting);
        Check("Play_Bow clip is the configured standing asset", Stand.UsesPlayBowClip &&
            session.EventLog.Records.Any(e => e.attemptId == attempt && e.eventName == "play_bow_started" && e.reason == "Play_Bow"));
        GameObject halo = GameObject.Find("BallActivityHalo");
        await Wait(.25f);
        Check("Ball halo is hidden after capture", halo == null || halo.GetComponent<CanvasGroup>() == null ||
            halo.GetComponent<CanvasGroup>().alpha < .05f);
        await Until(() => Stand.IsStanding && !Stand.IsAnimating, "Play_Bow hold", 5);
        await Capture("04-carrying-play-bow");
        float maxTravel = joints.Select((joint, i) => Vector3.Distance(initial[i], joint.position)).Max();

        pointer.Age = 1;
        await Wait(.25f);
        Check("Stale carry sample cannot earn points", !Presentation.CarryInputFresh && Count(attempt, "reward_granted") == 0);
        pointer.Valid = false;
        pointer.Age = 0;
        await Wait(.25f);
        Check("Tracking loss during carry does not complete Ball", activity.State == Petble.Activities.BallActivityState.Carrying &&
            Count(attempt, "reward_granted") == 0 && Count(attempt, "tracking_lost") == 1);
        pointer.Valid = true;
        Vector3 contact = Camera.main.WorldToViewportPoint(dog.bounds.center);
        pointer.Point = new Vector2(contact.x, contact.y);
        await Until(() => Count(attempt, "ball_touched_dog") == 1, "contact through pointer", 4);
        Check("Dog contact credits one reward", Count(attempt, "reward_granted") == 1 &&
            Count(attempt, "activity_completed") == 1,
            new { state = activity.State.ToString(), reward = Count(attempt, "reward_granted"), completed = Count(attempt, "activity_completed"),
                touched = Count(attempt, "ball_touched_dog"), carrying = Presentation.IsCarrying, fresh = Presentation.CarryInputFresh });
        await Capture("05-contact-reward");
        await Until(() => activity.State == Petble.Activities.BallActivityState.Idle, "Ball return to stable Idle", 5);
        Check("Ball ends in stable Idle before cooldown", activity.State == Petble.Activities.BallActivityState.Idle && !activity.IsActive);
        Check("Ball starts the seven-second free interval", session.FreeSecondsRemaining >= 6.9f);
        Check("Ball emits one activity_ended after return", Count(attempt, "activity_ended") == 1 &&
            Count(attempt, "free_interval_started") == 1);
        await Capture("06-idle-after-reward");

        string[] expected = { "request_presented", "target_entered", "selection_completed", "play_bow_started",
            "tracking_lost", "ball_touched_dog", "activity_completed", "reward_granted",
            "return_to_idle_started", "activity_ended", "free_interval_started" };
        string[] actual = session.EventLog.Records.Where(e => e.attemptId == attempt).Select(e => e.eventName).ToArray();
        Check("Ball trace contains the contract events in order",
            actual.Where(name => expected.Contains(name) && name != "target_entered")
                .SequenceEqual(expected.Where(name => name != "target_entered")) &&
            actual.TakeWhile(name => name != "selection_completed").Contains("target_entered"),
            new { expected, actual });

        File.WriteAllText(Folder + "/events-synthetic.json", session.EventLog.ToJson());
        // Necessary motion check only. The direction and final pose still need visual review.
        Check("Play_Bow moves the visible rig beyond idle jitter", height > 0 && maxTravel > height * .05f,
            new { maxTravel, height, bones = joints.Length });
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
