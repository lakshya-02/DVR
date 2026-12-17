using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace DVR
{
    // Loads public iptv-org M3U playlists. Sources and terms are recorded in MEDIA.md.
    public static class IptvPlaylist
    {
        private const int MaxChannels = 1500;

        // Keeps HTTPS entries that need no custom headers. Groups by group-title, or by the tvg-id
        // country suffix when a category playlist puts every entry in the same group.
        public static List<ChannelCatalog.Channel> Parse(string text, ICollection<string> skipUrls = null)
        {
            var entries = new List<(string name, string group, string country, string url)>();
            string name = null, group = "", country = "";
            var needsHeaders = false;
            foreach (var raw in (text ?? "").Split('\n'))
            {
                var line = raw.Trim();
                if (line.StartsWith("#EXTINF", StringComparison.Ordinal))
                {
                    var comma = -1;
                    var quoted = false;
                    for (var i = 0; i < line.Length; i++)
                    {
                        if (line[i] == '"') quoted = !quoted;
                        else if (line[i] == ',' && !quoted) { comma = i; break; }
                    }
                    name = comma >= 0 ? line.Substring(comma + 1).Trim() : null;
                    group = Attribute(line, "group-title");
                    var id = Attribute(line, "tvg-id");
                    var dot = id.LastIndexOf('.');
                    var at = id.IndexOf('@');
                    country = dot >= 0 ? id.Substring(dot + 1, (at > dot ? at : id.Length) - dot - 1).ToUpperInvariant() : "";
                    needsHeaders = false;
                }
                else if (line.StartsWith("#EXTVLCOPT", StringComparison.Ordinal) || line.StartsWith("#KODIPROP", StringComparison.Ordinal))
                    needsHeaders = true;
                else if (line.Length > 0 && line[0] != '#')
                {
                    if (name != null && !needsHeaders && line.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                        && Uri.IsWellFormedUriString(line, UriKind.Absolute) && (skipUrls == null || !skipUrls.Contains(line)))
                        entries.Add((name, group, country, line));
                    name = null;
                }
            }

            var groups = new HashSet<string>();
            foreach (var entry in entries) groups.Add(entry.group);
            var byCountry = groups.Count <= 1;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var channels = new List<ChannelCatalog.Channel>();
            foreach (var entry in entries)
            {
                if (channels.Count >= MaxChannels || !seen.Add(entry.url)) continue;
                var key = byCountry ? entry.country : entry.group.Split(';')[0];
                channels.Add(new ChannelCatalog.Channel(entry.name, entry.url, string.IsNullOrEmpty(key) ? "Other" : key));
            }
            return channels;
        }

        public static bool Matches(ChannelCatalog.Channel channel, string term) => string.IsNullOrEmpty(term)
            || channel.Name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
            || channel.Group.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;

        private static string Attribute(string line, string key)
        {
            var start = line.IndexOf(key + "=\"", StringComparison.Ordinal);
            if (start < 0) return "";
            start += key.Length + 2;
            var end = line.IndexOf('"', start);
            return end > start ? line.Substring(start, end - start) : "";
        }

        private static string CachePath(string id) => Path.Combine(Application.persistentDataPath, $"iptv-{id}.m3u");

        public static string ReadCache(string id)
        {
            try { return File.Exists(CachePath(id)) ? File.ReadAllText(CachePath(id)) : null; }
            catch (IOException) { return null; }
        }

        // Fetches the playlist and refreshes the cache. Calls back with null on failure.
        public static IEnumerator Fetch(string id, string url, Action<string> done)
        {
            using var request = UnityWebRequest.Get(url);
            request.timeout = 20;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success || string.IsNullOrEmpty(request.downloadHandler.text))
            {
                Debug.LogWarning($"[DVR] Playlist {id} unavailable: {request.error}");
                done(null);
                yield break;
            }

            var text = request.downloadHandler.text;
            if (Parse(text).Count == 0) { done(null); yield break; }
            try { File.WriteAllText(CachePath(id), text); }
            catch (IOException) { }
            done(text);
        }
    }
}
