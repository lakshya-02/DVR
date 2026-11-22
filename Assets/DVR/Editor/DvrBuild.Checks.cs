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

    private static void Expect(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("DVR check failed: " + message);
    }
}
