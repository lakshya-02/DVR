#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Video;
using UnityEngine.XR;

namespace DVR
{
    public sealed partial class DiscDeck
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartSimulatorProbe()
        {
            if (!Array.Exists(Environment.GetCommandLineArgs(), arg => arg == "-dvrProbe")) return;
            var deck = FindAnyObjectByType<DiscDeck>();
            if (deck) deck.StartCoroutine(deck.SimulatorProbe());
        }

        private static void CheckSim(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("[DVR sim] FAIL " + message);
            Debug.Log("[DVR sim] PASS " + message);
        }

        private IEnumerator SimulatorProbe()
        {
            var until = Time.realtimeSinceStartup + 120;
            while ((!placed || !XRSettings.isDeviceActive || !OVRManager.hasInputFocus) && Time.realtimeSinceStartup < until) yield return null;
            Recenter();
            yield return new WaitForSecondsRealtime(1);
            CheckSim(placed && XRSettings.isDeviceActive, "tracked station " + XRSettings.loadedDeviceName);
            CheckSim(Mathf.Abs(scene.screen.localPosition.z - 1.9f) < 0.01f, "screen placement");
            var fixtureOrigin = Environment.GetEnvironmentVariable("DVR_FIXTURE_ORIGIN");
            if (!string.IsNullOrEmpty(fixtureOrigin)) yield return ProbePlaybackFixtures(fixtureOrigin);
            var hand = new Vector3(0.18f, -0.23f, 0.18f);
            var index = Array.FindIndex(scene.discs, d => d.catalogId == "offline");
            yield return ClickControlRay(scene.discButtons[index], hand);
            CheckSim(loaded == scene.discs[index], "controller ray inserted film");
            until = Time.realtimeSinceStartup + 25;
            while (!Television.HasPicture && Time.realtimeSinceStartup < until) yield return null;
            var frame = Television.DecodedFrames;
            yield return new WaitForSecondsRealtime(2);
            CheckSim(Television.HasPicture && Television.DecodedFrames > frame, "offline playback");
            var shape = scene.surface.Shape;
            scene.curve.onClick.Invoke();
            yield return new WaitForSecondsRealtime(.6f);
            CheckSim(scene.surface.Shape != shape && Television.HasPicture, "alternate screen shape");
            scene.curve.onClick.Invoke();
            var mode = stereoMode;
            ApplyStereo(StereoMode.AiDepth, true);
            // A clean Windows shader cache can take over 20 seconds on first use.
            until = Time.realtimeSinceStartup + 90;
            while (!scene.depth.OutputValid && Time.realtimeSinceStartup < until) yield return null;
            bool depthOk = scene.depth.OutputValid;
            ApplyStereo(mode,true);
            CheckSim(depthOk, "AI depth");
            ToggleTheater();
            yield return new WaitForSecondsRealtime(1);
            CheckSim(!scene.passthrough.enabled && Television.HasPicture, "immersive playback");
            ToggleTheater();
            Eject();
            yield return new WaitForSecondsRealtime(1);
            CheckSim(!Television.HasPicture && showingLibrary, "eject");
            Debug.Log("[DVR sim] Baseline complete");
            yield return ClickControlRay(scene.performance, hand);
            yield return new WaitForSecondsRealtime(1);
            CheckSim(stage && scene.surface.CurrentTexture == stage.Film && Door.gameObject.activeInHierarchy,
                "Afterglow ray and preview");
            Debug.Log("[DVR sim] Ready for walkthrough");
        }

        private IEnumerator ProbeFrameDiagnostics()
        {
            var player = Television.GetComponentInChildren<VideoPlayer>();
            int warnings = 0, recoveries = 0;
            void CountLogs(string message, string _, LogType level)
            {
                if (message.StartsWith("[DVR playback] No frame progress", StringComparison.Ordinal)) warnings++;
                if (message.StartsWith("[DVR playback] Frame progress resumed", StringComparison.Ordinal)) recoveries++;
            }
            Application.logMessageReceived += CountLogs;
            try
            {
                Television.TogglePause();
                yield return new WaitForSecondsRealtime(6);
                CheckSim(warnings == 0, "fixture deliberate pause does not warn");
                Television.TogglePause();
                yield return new WaitForSecondsRealtime(.5f);

                // Stop delivery below the DVR transport to simulate a frozen decoder.
                player.Pause();
                yield return new WaitForSecondsRealtime(6);
                CheckSim(warnings == 1, "fixture frozen frames warn once");
                player.Play();
                yield return new WaitForSecondsRealtime(1);
                CheckSim(recoveries == 1, "fixture advancing frames report recovery");
            }
            finally { Application.logMessageReceived -= CountLogs; }
        }

        // Only the opt-in Editor recording moves the rig. Real viewing always uses tracked poses.
        public IEnumerator Walkthrough()
        {
            var rig = scene.head.GetComponentInParent<OVRCameraRig>().transform;
            var home = new Pose(rig.position,rig.rotation);
            var first = stage;
            var origin = scene.head.position;
            var hand = new Vector3(.18f,-.23f,.18f);
            var actor = stage.transform.Find("Delta");
            var pose = actor.localRotation;
            var before = stage.Seconds;
            yield return new WaitForSecondsRealtime(2);
            CheckSim(stage.Seconds > before && actor.localRotation != pose, "moving preview");
            yield return ClickControlRay(scene.door,hand);
            yield return new WaitForSecondsRealtime(1);
            CheckSim(stage.Inside && !scene.station.gameObject.activeSelf && !scene.passthrough.enabled,
                "ray entry and hidden cinema");
            var sound = actor.GetComponentInChildren<AudioSource>();
            CheckSim(sound.isPlaying && sound.spatialBlend == 1, "positional performer audio");
            var initial = stage.Seconds;
            var start = Time.unscaledTime;
            try
            {
                while (true)
                {
                    float t = Mathf.Clamp01((Time.unscaledTime-start)/16f);
                    float angle = Mathf.SmoothStep(0,360,t);
                    var turn = Quaternion.AngleAxis(angle, Vector3.up);
                    var center = stage.transform.position;
                    center.y = origin.y;
                    var position = center + turn * (origin-center) * (1-.24f*Mathf.Sin(t*Mathf.PI));
                    rig.SetPositionAndRotation(position + turn*(home.position-origin), turn*home.rotation);
                    if (t >= 1) break;
                    yield return null;
                }
            }
            finally { rig.SetPositionAndRotation(home.position,home.rotation); }
            CheckSim(stage.Seconds > initial + 14, "performance continued through orbit");
            ToggleReturn();
            yield return new WaitForSecondsRealtime(1);
            yield return ClickControlRay(scene.door,hand);
            yield return new WaitForSecondsRealtime(1);
            CheckSim(!stage.Inside && stage == first && stage.Seconds > initial && scene.surface.Visible
                && scene.surface.CurrentTexture == stage.Film && sound.spatialBlend == 0, "return without restart");
            CrossDoor();
            yield return new WaitForSecondsRealtime(1);
            CrossDoor();
            yield return new WaitForSecondsRealtime(1);
            CheckSim(!stage.Inside && FindObjectsByType<Afterglow>(FindObjectsSortMode.None).Length == 1
                && stage.GetComponentsInChildren<Camera>().Length == 1 && stage.GetComponentsInChildren<AudioSource>().Length == 3
                && stage.transform.childCount == 5, "repeat entry without duplicate objects");
            Debug.Log("[DVR sim] Walkthrough complete");
        }
    }
}
#endif
