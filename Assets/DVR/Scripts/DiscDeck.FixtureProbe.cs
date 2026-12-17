#if UNITY_EDITOR || (DEVELOPMENT_BUILD && UNITY_ANDROID)
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace DVR
{
    public sealed partial class DiscDeck
    {
        private static readonly string[] FixtureNames = { "timeout", "channels", "buffer", "stall" };

        private IEnumerator ProbePlaybackFixtures(string origin, string selected = "all")
        {
            foreach (var route in FixtureNames)
            {
                if (selected != "all" && selected != route) continue;
                try
                {
                    yield return ProbePlaybackFixture(origin, route);
                }
                finally { Television.Stop(); }
            }
#if UNITY_EDITOR
            Debug.Log("[DVR sim] Local fixture probe complete");
#endif
        }

        private void CheckFixture(bool passed, string label)
        {
#if UNITY_EDITOR
            CheckSim(passed, label);
#else
            ProbeCheck(passed, label);
#endif
        }

        private IEnumerator ProbePlaybackFixture(string origin, string route)
        {
            if (route == "buffer")
            {
                // Re-arm this gate between repeated runs against the same local server.
                using var reset = new UnityWebRequest(origin + "/buffer/reset", "POST");
                reset.timeout = 5;
                yield return reset.SendWebRequest();
                if (reset.responseCode != 204)
                {
                    CheckFixture(false, $"fixture gate reset HTTP {reset.responseCode}");
                    yield break;
                }
            }

            var hls = route == "buffer" || route == "stall";
            var path = hls ? "/" + route + "/stream.m3u8" : "/" + route + ".mp4";
            float timeout = route == "timeout" ? 2 : 10;
            string status = "";
            Television.Play(origin + path, value => status = value, movie: route == "channels", timeout: timeout);
            var until = Time.realtimeSinceStartup + timeout + 2;
            while (status == "Connecting…" && Time.realtimeSinceStartup < until) yield return null;

            if (route == "timeout")
            {
                CheckFixture(status.StartsWith("Connection timed out", StringComparison.Ordinal) && !Television.HasPicture,
                    "fixture first-frame timeout");
                yield break;
            }

            if (status != "Playing" || !Television.HasPicture)
            {
#if UNITY_EDITOR
                if (hls)
                {
                    Debug.LogWarning($"[DVR sim] HLS {route} unverified on Windows VideoPlayer: {status}");
                    yield break;
                }
#endif
                CheckFixture(false, $"fixture {route} first frame ({status})");
                yield break;
            }

            var first = Television.DecodedFrames;
            if (route == "channels")
            {
#if UNITY_EDITOR
                yield return new WaitForSecondsRealtime(1);
#else
                Debug.Log("[DVR probe] Listen for left, right, silence (two seconds each, twice)");
                yield return new WaitForSecondsRealtime(12);
#endif
                var advanced = Television.HasPicture && Television.DecodedFrames > first && !Television.FrameProgressStalled;
                CheckFixture(advanced, "fixture MP4 playback advanced");
#if UNITY_EDITOR
                if (advanced) yield return ProbeFrameDiagnostics();
#endif
                yield break;
            }

            // Require actual midstream progress, then a five-second presentation stall.
            until = Time.realtimeSinceStartup + 20;
            while (Television.HasPicture && !Television.FrameProgressStalled && Time.realtimeSinceStartup < until)
                yield return null;
            var frozen = Television.DecodedFrames;
            if (!Television.HasPicture || !Television.FrameProgressStalled || frozen <= first)
            {
                CheckFixture(false, $"fixture {route} expected a midstream freeze ({status})");
                yield break;
            }
            if (route == "stall")
            {
                yield return new WaitForSecondsRealtime(1);
                CheckFixture(Television.HasPicture && Television.FrameProgressStalled && Television.DecodedFrames == frozen,
                    "fixture sustained HLS stall");
                yield break;
            }

            using var release = new UnityWebRequest(origin + "/buffer/release", "POST");
            release.timeout = 5;
            yield return release.SendWebRequest();
            if (release.responseCode != 204)
            {
                CheckFixture(false, $"fixture gate release HTTP {release.responseCode}");
                yield break;
            }
            until = Time.realtimeSinceStartup + 10;
            while (Television.HasPicture && Television.FrameProgressStalled && Time.realtimeSinceStartup < until)
                yield return null;
            CheckFixture(Television.HasPicture && !Television.FrameProgressStalled && Television.DecodedFrames > frozen,
                "fixture HLS frame recovery after release");
        }
    }
}
#endif
