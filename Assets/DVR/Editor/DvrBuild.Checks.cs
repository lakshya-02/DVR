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

    private static void Expect(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Playlist parser check failed: " + message);
    }
}
