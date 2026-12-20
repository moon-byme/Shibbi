using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Petble.Activities;
using Petble.Communication;
using Petble.Interaction;
using UnityEditor;
using UnityEngine;

public static class ValidateRestFlowEvidence
{
    private sealed class TestPointer : IInteractionPointerSource
    {
        public Vector2 Position = new Vector2(.05f, .05f);
        public bool Valid = true;

        public PointerSample ReadSample() => new PointerSample(
            Position,
            Time.realtimeSinceStartupAsDouble,
            Valid,
            PointerDataKind.SyntheticTest,
            "rest-flow-evidence");
    }

    private sealed class Snapshot
    {
        public string checkpoint;
        public string activityState;
        public string animatorState;
        public int frame;
        public double monotonicSeconds;
        public bool bubbleVisible;
        public float bubbleOpacity;
        public bool targetAvailable;
        public bool selectorInside;
        public bool selectorArmed;
        public bool selectorSelecting;
        public float dwellProgress;
        public int eventCount;
        public string lastEvent;
    }

    private static readonly List<Snapshot> Snapshots = new List<Snapshot>();
    private static string folder;
    private static RestActivityController activity;
    private static RestInteractionTarget target;
    private static RestPoseController pose;
    private static ThoughtBubbleController bubble;
    private static TestPointer pointer;
    private static int eventStartIndex;

    private static InteractionEventRecord LastEvent()
    {
        var records = activity.EventLog.Records;
        return records.Count == 0 ? null : records[records.Count - 1];
    }

    private static string AnimatorState()
    {
        if (pose == null || pose.Animator == null || !pose.Animator.isInitialized)
            return "unavailable";

        var info = pose.Animator.GetCurrentAnimatorStateInfo(0);
        if (info.IsName("Base Layer.Idle")) return "Idle";
        if (info.IsName("Base Layer.RestSide.Enter")) return "RestSide.Enter";
        if (info.IsName("Base Layer.RestSide.Rest")) return "RestSide.Rest";
        if (info.IsName("Base Layer.RestSide.Exit")) return "RestSide.Exit";
        if (info.IsName("Base Layer.RestBelly.Enter")) return "RestBelly.Enter";
        if (info.IsName("Base Layer.RestBelly.Rest")) return "RestBelly.Rest";
        if (info.IsName("Base Layer.RestBelly.Exit")) return "RestBelly.Exit";
        return info.fullPathHash.ToString();
    }

    private static Snapshot SnapshotAt(string checkpoint)
    {
        var last = LastEvent();
        return new Snapshot
        {
            checkpoint = checkpoint,
            activityState = activity.State.ToString(),
            animatorState = AnimatorState(),
            frame = Time.frameCount,
            monotonicSeconds = Time.realtimeSinceStartupAsDouble,
            bubbleVisible = bubble != null && bubble.IsVisible,
            bubbleOpacity = bubble != null ? bubble.Opacity : 0,
            targetAvailable = target != null && target.Available,
            selectorInside = activity.Selector != null && activity.Selector.IsInside,
            selectorArmed = activity.Selector != null && activity.Selector.IsArmed,
            selectorSelecting = activity.Selector != null && activity.Selector.IsSelecting,
            dwellProgress = activity.Selector != null ? activity.Selector.Progress : 0,
            eventCount = activity.EventLog.Records.Count,
            lastEvent = last == null ? "" : last.eventName
        };
    }

    private static async Task Until(Func<bool> condition, float timeout = 30)
    {
        var deadline = EditorApplication.timeSinceStartup + timeout;
        while (!condition())
        {
            if (EditorApplication.timeSinceStartup > deadline)
                throw new TimeoutException("Timed out while collecting Rest flow evidence.");
            EditorApplication.QueuePlayerLoopUpdate();
            await Task.Delay(20);
        }
    }

    private static async Task Capture(string checkpoint)
    {
        Snapshots.Add(SnapshotAt(checkpoint));
        var path = Path.GetFullPath(Path.Combine(folder, checkpoint + ".png"));
        if (File.Exists(path)) File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        await Until(() => File.Exists(path), 5);
        await Task.Delay(100);
    }

    private static async Task ReenterTarget(Vector2 position)
    {
        // PNG capture can produce a long editor frame. Exercise the real recovery
        // path: leave the target, wait for a valid rearm, then enter again.
        pointer.Position = new Vector2(.05f, .05f);
        await Until(() => activity.Selector.IsArmed && !activity.Selector.IsInside);
        pointer.Position = position;
        await Until(() => activity.Selector.IsInside);
    }

    private static bool HasEvent(string name)
    {
        return activity.EventLog.Records.Skip(eventStartIndex).Any(record => record.eventName == name);
    }

    private static int CountEvents(string name)
    {
        return activity.EventLog.Records.Skip(eventStartIndex).Count(record => record.eventName == name);
    }

    private static void WriteTrace(string status, Exception error = null)
    {
        if (string.IsNullOrEmpty(folder) || activity == null) return;
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "events.json"), activity.EventLog.ToJson());
        File.WriteAllText(Path.Combine(folder, "trace.json"), JsonConvert.SerializeObject(new
        {
            status,
            error = error == null ? null : error.ToString(),
            unityVersion = Application.unityVersion,
            scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
            resolution = new { Screen.width, Screen.height },
            snapshots = Snapshots
        }, Formatting.Indented));
    }

    public static async Task<string> Run()
    {
        if (!Application.isPlaying)
            throw new InvalidOperationException("Enter Play Mode before collecting evidence.");

        activity = UnityEngine.Object.FindAnyObjectByType<RestActivityController>();
        target = UnityEngine.Object.FindAnyObjectByType<RestInteractionTarget>();
        pose = UnityEngine.Object.FindAnyObjectByType<RestPoseController>();
        bubble = UnityEngine.Object.FindAnyObjectByType<ThoughtBubbleController>();
        if (activity == null || target == null || pose == null || bubble == null || activity.EventLog == null)
            throw new InvalidOperationException("Required Rest flow objects are missing.");

        folder = Path.Combine("Artifacts", "Validation", "RestFlow-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(folder);
        pointer = new TestPointer();
        activity.Selector.SetPointerSource(pointer);

        try
        {
            Snapshots.Clear();
            // The scene may have already presented its automatic invitation before
            // the editor script starts. Cancel it so this run owns one clean attempt.
            pointer.Position = new Vector2(.05f, .05f);
            activity.Cancel();
            await Until(() => pose.IsIdle && !activity.Selector.IsSelecting &&
                (activity.State == RestActivityState.Cancelled || activity.State == RestActivityState.Preparing));
            await Until(() => !bubble.IsVisible && bubble.Opacity <= .001f, 5);
            eventStartIndex = activity.EventLog.Records.Count;
            await Until(() => pose.IsIdle && (activity.State == RestActivityState.Preparing ||
                activity.State == RestActivityState.Cancelled));
            await Capture("01-initial-idle");

            if (!activity.TryRequestRest())
                throw new InvalidOperationException("Rest request could not be started.");
            await Until(() => activity.State == RestActivityState.AwaitingSelection &&
                bubble.IsVisible && bubble.Opacity >= .99f);
            await Capture("02-request-bubble");
            await Until(() => activity.Selector.IsSelecting && target.Available);
            await Capture("03-halo-empty");

            var camera = Camera.main;
            var canvas = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)
                .OrderByDescending(item => item.isActiveAndEnabled).FirstOrDefault();
            if (camera == null || canvas == null || !target.ProjectArea(camera, canvas.scaleFactor, out var center, out _))
                throw new InvalidOperationException("Rest target could not be projected for evidence.");

            pointer.Position = new Vector2(center.x / Screen.width, center.y / Screen.height);
            await Until(() => activity.Selector.Progress >= .25f);
            await Capture("04-halo-partial");
            await ReenterTarget(pointer.Position);
            await Until(() => activity.Selector.Progress >= .75f);
            await Capture("05-halo-complete");
            await ReenterTarget(pointer.Position);
            await Until(() => activity.State == RestActivityState.EnteringRest ||
                activity.State == RestActivityState.Resting);
            await Capture("06-selection-completed");
            await Until(() => pose.IsResting);
            await Capture("07-rest-loop");
            await Until(() => HasEvent("reward_granted"));
            await Capture("08-reward-started");
            await Until(() => HasEvent("reward_token_arrived"));
            await Capture("09-first-reward-arrived");
            await Until(() => HasEvent("activity_ended") && pose.IsIdle, 45);
            await Capture("10-idle-ended");

            var expected = new[] { "request_presented", "target_entered", "selection_completed",
                "activity_completed", "reward_granted", "activity_ended", "free_interval_started" };
            foreach (var name in expected)
                if (!HasEvent(name)) throw new InvalidOperationException("Missing event: " + name);
            if (CountEvents("selection_completed") != 1 || CountEvents("reward_granted") != 1)
                throw new InvalidOperationException("Selection or reward was duplicated.");

            WriteTrace("passed");
            return JsonConvert.SerializeObject(new { status = "passed", folder, snapshots = Snapshots.Count }, Formatting.Indented);
        }
        catch (Exception error)
        {
            WriteTrace("failed", error);
            throw;
        }
        finally
        {
            activity.Selector.SetPointerSource(UnityEngine.Object.FindAnyObjectByType<PointerInputRouter>());
        }
    }
}
