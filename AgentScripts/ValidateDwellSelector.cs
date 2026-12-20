using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Petble.Interaction;
using UnityEditor;
using UnityEngine;

public static class ValidateDwellSelector
{
    private sealed class Pointer : IInteractionPointerSource
    {
        public bool Inside = true;
        public bool Valid = true;
        public double AgeSeconds;

        public PointerSample ReadSample()
        {
            var point = Inside ? new Vector2(.5f, .5f) : new Vector2(.05f, .05f);
            return new PointerSample(point, Time.realtimeSinceStartupAsDouble - AgeSeconds,
                Valid, PointerDataKind.SyntheticTest, "dwell-selector-validation");
        }
    }

    private sealed class Target : MonoBehaviour, IDwellTarget
    {
        public bool Available => isActiveAndEnabled;

        public bool ProjectArea(Camera camera, float scale, out Vector2 center, out Vector2 radii)
        {
            center = new Vector2(Screen.width * .5f, Screen.height * .5f);
            radii = new Vector2(Mathf.Max(40, Screen.width * .1f), Mathf.Max(40, Screen.height * .1f));
            return Available;
        }
    }

    private static async Task Until(Func<bool> condition, float timeout = 5)
    {
        var deadline = EditorApplication.timeSinceStartup + timeout;
        while (!condition())
        {
            if (EditorApplication.timeSinceStartup > deadline)
                throw new TimeoutException("Dwell validation timed out.");
            EditorApplication.QueuePlayerLoopUpdate();
            await Task.Delay(20);
        }
    }

    private static async Task Wait(float seconds)
    {
        await Task.Delay(Mathf.CeilToInt(seconds * 1000));
    }

    private static void Check(List<object> checks, string name, bool passed, object detail = null)
    {
        checks.Add(new { name, passed, detail });
        if (!passed) throw new InvalidOperationException("Failed: " + name);
    }

    public static async Task<string> Run()
    {
        if (!Application.isPlaying)
            throw new InvalidOperationException("Enter Play Mode before running dwell validation.");

        var checks = new List<object>();
        var root = new GameObject("DwellSelectorValidation");
        var canvasObject = new GameObject("DwellSelectorValidationCanvas");
        var cameraObject = new GameObject("DwellSelectorValidationCamera");
        var selector = root.AddComponent<DwellSelector>();
        var target = root.AddComponent<Target>();
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var camera = cameraObject.AddComponent<Camera>();
        camera.enabled = false;
        var pointer = new Pointer();
        var selected = 0;
        selector.Selected += (_, __) => selected++;
        selector.Configure(null, target, camera, canvas);
        selector.SetPointerSource(pointer);
        selector.SetDwellSeconds(.2f);

        try
        {
            pointer.Inside = false;
            selector.BeginSelection();
            await Until(() => selector.IsArmed);
            pointer.Inside = true;
            await Until(() => selector.IsInside);
            await Wait(.25f);
            Check(checks, "continuous valid dwell selects once", selected == 1 && !selector.IsSelecting);
            await Wait(.25f);
            Check(checks, "holding pointer cannot duplicate selection", selected == 1);

            pointer.Inside = false;
            selector.BeginSelection();
            await Until(() => selector.IsArmed);
            pointer.Inside = true;
            await Until(() => selector.IsInside);
            await Wait(.08f);
            var partial = selector.Progress;
            pointer.Inside = false;
            await Until(() => selector.Progress == 0);
            Check(checks, "leaving resets progress", partial > 0 && selected == 1);

            pointer.Inside = true;
            await Wait(.25f);
            Check(checks, "reentry completes after a valid exit", selected == 2);

            pointer.Inside = false;
            selector.BeginSelection();
            await Until(() => selector.IsArmed);
            pointer.Valid = false;
            await Wait(.1f);
            Check(checks, "invalid input disarms selection", !selector.IsArmed && selector.Progress == 0);

            pointer.Valid = true;
            await Wait(.25f);
            Check(checks, "valid input over the same target requires rearm", selected == 2);
            pointer.Inside = false;
            await Until(() => selector.IsArmed);
            pointer.Inside = true;
            await Until(() => selector.IsInside);
            await Wait(.25f);
            Check(checks, "rearm after invalid input can select", selected == 3);

            pointer.AgeSeconds = 1;
            selector.BeginSelection();
            await Wait(.25f);
            Check(checks, "stale input never selects", selected == 3 && selector.Progress == 0);

            var folder = Path.Combine("Artifacts", "Validation", "DwellSelector");
            Directory.CreateDirectory(folder);
            var json = JsonConvert.SerializeObject(new
            {
                passed = checks.Count,
                unityVersion = Application.unityVersion,
                checks
            }, Formatting.Indented);
            File.WriteAllText(Path.Combine(folder, "playmode.json"), json);
            return json;
        }
        finally
        {
            if (root != null) UnityEngine.Object.Destroy(root);
            if (canvasObject != null) UnityEngine.Object.Destroy(canvasObject);
            if (cameraObject != null) UnityEngine.Object.Destroy(cameraObject);
        }
    }
}
