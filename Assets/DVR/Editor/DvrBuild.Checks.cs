using System;
using DVR;
using UnityEditor;
using UnityEngine;

public static partial class DvrBuild
{
    // Run with: unity run . -- -executeMethod DvrBuild.CheckPlaylistParser
    [MenuItem("DVR/Check playlist parser")]
    public static void CheckPlaylistParser()
    {
        const string countryPlaylist = "#EXTM3U\n"
            + "#EXTINF:-1 tvg-id=\"DDNews.in@SD\" group-title=\"News\",DD News (720p)\n"
            + "https://example.test/dd.m3u8\n"
            + "#EXTINF:-1 tvg-id=\"Music.in\" group-title=\"Music;Entertainment\",Tunes\n"
            + "https://example.test/tunes.m3u8\n"
            + "#EXTINF:-1 group-title=\"News\",Plain HTTP\n"
            + "http://example.test/insecure.m3u8\n"
            + "#EXTINF:-1 group-title=\"News\",Needs referrer\n"
            + "#EXTVLCOPT:http-referrer=https://example.test/\n"
            + "https://example.test/referrer.m3u8\n"
            + "#EXTINF:-1 group-title=\"News\",Duplicate\n"
            + "https://example.test/dd.m3u8\n"
            + "#EXTINF:-1 group-title=\"News\",Curated already\n"
            + "https://example.test/curated.m3u8\n";
        var parsed = IptvPlaylist.Parse(countryPlaylist.Replace("\n", "\r\n"), new[] { "https://example.test/curated.m3u8" });
        Expect(parsed.Count == 2, $"keeps only usable HTTPS entries (got {parsed.Count})");
        Expect(parsed[0].Name == "DD News (720p)" && parsed[0].Group == "News", "reads name and group");
        Expect(parsed[1].Group == "Music", "uses the first of several groups");

        const string categoryPlaylist = "#EXTM3U\n"
            + "#EXTINF:-1 tvg-id=\"DWNews.de@English\" group-title=\"News\",DW\n"
            + "https://example.test/dw.m3u8\n"
            + "#EXTINF:-1 tvg-id=\"\" group-title=\"News\",Unknown\n"
            + "https://example.test/unknown.m3u8\n";
        var byCountry = IptvPlaylist.Parse(categoryPlaylist);
        Expect(byCountry[0].Group == "DE" && byCountry[1].Group == "Other", "single-group playlists group by country");
        Expect(IptvPlaylist.Parse(null).Count == 0 && IptvPlaylist.Parse("garbage").Count == 0, "tolerates empty input");
        var commas = IptvPlaylist.Parse("#EXTM3U\n#EXTINF:-1 group-title=\"News, Talk\",Station, International\nhttps://example.test/station.m3u8\n");
        Expect(commas.Count == 1 && commas[0].Name == "Station, International", "preserves commas in channel names");
        Expect(IptvPlaylist.Matches(commas[0], "INTERNATIONAL") && IptvPlaylist.Matches(new ChannelCatalog.Channel("Station", "https://example.test", "Talk"), "talk")
            && !IptvPlaylist.Matches(commas[0], "missing"), "searches names and categories without case sensitivity");
        Debug.Log("[DVR] Playlist parser checks passed");
    }

    // Run with: unity run . -- -executeMethod DvrBuild.CheckAudioBridge
    [MenuItem("DVR/Check audio bridge")]
    public static void CheckAudioBridge()
    {
        AudioBridge.Configure();
        var rate = AudioSettings.outputSampleRate;
        var ring = new ManagedRing();
        AudioBridge.AttachManaged(ring);
        AudioBridge.Volume = 1;
        const int block = 512;
        var input = new float[block * 2];
        var phase = 0.0;
        var dsp = 0.0;
        float peak = 0, worstJump = 0, last = float.NaN;
        var filledBlocks = 0;
        for (var b = 0; b < 400; b++)
        {
            for (var i = 0; i < block; i++)
            {
                var v = (float)(0.5 * Math.Sin(phase));
                phase += 2 * Math.PI * 440 / rate;
                input[i * 2] = v;
                input[i * 2 + 1] = -v;
            }
            ring.Write(input, 2);
            dsp += (double)block / rate;
            // Two speakers asking for the same tick must get the same block.
            var first = AudioBridge.Block(dsp, block, out var l, out var r);
            var again = AudioBridge.Block(dsp, block, out var l2, out _);
            Expect(first == again && ReferenceEquals(l, l2), "one mix per DSP tick");
            if (!first || b < 10) continue;
            filledBlocks++;
            for (var i = 0; i < block; i++)
            {
                peak = Mathf.Max(peak, Mathf.Abs(l[i]));
                Expect(Mathf.Abs(l[i] + r[i]) < 1e-4f, "left and right stay separate");
                if (!float.IsNaN(last)) worstJump = Mathf.Max(worstJump, Mathf.Abs(l[i] - last));
                last = l[i];
            }
        }
        AudioBridge.DetachManaged(ring);
        // A 440 Hz sine at amplitude 0.5 moves at most 2*pi*440*0.5/rate per sample.
        var maxStep = (float)(2 * Math.PI * 440 * 0.5 / rate) * 1.5f;
        Expect(filledBlocks > 350, $"steady output once primed ({filledBlocks} blocks)");
        Expect(peak > 0.45f && peak < 0.55f, $"amplitude preserved (peak {peak:0.000})");
        Expect(worstJump < maxStep, $"no clicks across blocks (largest step {worstJump:0.0000}, limit {maxStep:0.0000})");
        Expect(!AudioBridge.Block(dsp + 1, block, out _, out _), "silent once detached");
        Debug.Log($"[DVR] Audio bridge checks passed at {rate} Hz");
    }

    // Run with: unity run . -- -executeMethod DvrBuild.CheckDepthModel
    [MenuItem("DVR/Check depth model")]
    public static void CheckDepthModel()
    {
        var asset = AssetDatabase.LoadAssetAtPath<Unity.InferenceEngine.ModelAsset>(Root + "/Models/DepthAnythingV2Small.onnx");
        Expect(asset != null, "Depth Anything V2 Small imported as a model");
        var image = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/ProjectionArt/Artwork offline.asset");
        using var worker = new Unity.InferenceEngine.Worker(DepthEstimator.Network(asset), Unity.InferenceEngine.BackendType.CPU);
        using var normaliser = new Unity.InferenceEngine.Worker(DepthEstimator.Normaliser(), Unity.InferenceEngine.BackendType.CPU);
        using var input = new Unity.InferenceEngine.Tensor<float>(
            new Unity.InferenceEngine.TensorShape(1, 3, DepthEstimator.Height, DepthEstimator.Width));
        var prepared = new RenderTexture(DepthEstimator.Width, DepthEstimator.Height, 0, RenderTextureFormat.ARGBHalf);
        var prep = new Material(AssetDatabase.LoadAssetAtPath<Shader>(Root + "/EditorSupport/DepthPrep.shader"));
        DepthEstimator.Prepare(image, prepared, prep);
        Unity.InferenceEngine.TextureConverter.ToTensor(prepared, input);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        worker.Schedule(input);
        normaliser.Schedule(worker.PeekOutput());
        using var output = (normaliser.PeekOutput() as Unity.InferenceEngine.Tensor<float>).ReadbackAndClone();
        prepared.Release();
        watch.Stop();
        Expect(output.shape == new Unity.InferenceEngine.TensorShape(1, 1, DepthEstimator.Height, DepthEstimator.Width),
            $"output shape {output.shape}");
        var values = output.DownloadToArray();
        float min = float.MaxValue, max = float.MinValue, sum = 0, square = 0;
        foreach (var v in values)
        {
            Expect(!float.IsNaN(v) && !float.IsInfinity(v), "depth values are finite");
            min = Mathf.Min(min, v); max = Mathf.Max(max, v); sum += v; square += v * v;
        }
        var mean = sum / values.Length;
        var spread = Mathf.Sqrt(Mathf.Max(0, square / values.Length - mean * mean));
        Expect(min < 0.02f && max > 0.95f, $"normalised to 0..1 (min {min:0.000}, max {max:0.000})");
        Expect(spread > 0.05f, $"depth varies across the picture (spread {spread:0.000})");
        Debug.Log($"[DVR] Depth model checks passed: spread {spread:0.000}, CPU inference {watch.ElapsedMilliseconds} ms");
    }

    private static void Expect(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("DVR check failed: " + message);
    }

    public static void CheckPlaybackConfiguration()
    {
        var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
        Expect(apis.Length == 1 && apis[0] == UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3,
            "native SurfaceTexture bridge requires GLES3");
        if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
            Expect(!PlayerSettings.graphicsJobs, "native video requires graphics jobs disabled");
        var audio = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]);
        Expect(audio.FindProperty("m_SampleRate").intValue == 48000 && audio.FindProperty("m_DSPBufferSize").intValue == 1024,
            "Meta spatial audio uses 48 kHz and 1024-frame buffers");
        Expect(UnityEngine.Object.FindObjectsByType<OVRCameraRig>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 1,
            "one tracked camera rig");
        var surface = UnityEngine.Object.FindAnyObjectByType<ScreenSurface>();
        Expect(Enum.GetValues(typeof(ScreenSurface.Curve)).Length == 2, "only Flat and Curved screen shapes");
        var controls = GameObject.Find("Transport and room controls");
        var mainButtons = 0;
        foreach (Transform child in controls.transform) if (child.GetComponent<UnityEngine.UI.Button>()) mainButtons++;
        Expect(mainButtons == 6, "six primary controls; setup controls are nested");
        foreach (var point in new[] { Vector3.zero, new Vector3(-0.25f, 0.12f, 0), new Vector3(0.25f, -0.12f, 0) })
        {
            var target = surface.transform.TransformPoint(point);
            var ray = new Ray(target - surface.transform.forward, surface.transform.forward);
            foreach (var renderer in surface.transform.parent.GetComponentsInChildren<MeshRenderer>())
                if (renderer.transform != surface.transform)
                    Expect(!renderer.bounds.IntersectRay(ray, out var distance) || distance >= 1,
                        "screen aperture is not covered by " + renderer.name);
        }
        foreach (var component in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Expect(component.GetType().Name is not ("OVRDebugHeadController" or "OVRSceneSampleController" or "OVRPlayerController" or "OVRRuntimeController"),
                "no sample camera/locomotion controller");
        Debug.Log("[DVR] Playback configuration checks passed");
    }
}
