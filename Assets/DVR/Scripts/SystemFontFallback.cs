using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace DVR
{
    // Anton and Atkinson cover Latin only. iptv-org and Drive names can be Devanagari, Tamil, Arabic and
    // so on, so the headset's own Noto fonts are added as TMP fallbacks once at start.
    public static class SystemFontFallback
    {
        private static readonly string[] Scripts =
            { "Devanagari", "Bengali", "Tamil", "Telugu", "Gujarati", "Gurmukhi", "Kannada", "Malayalam", "Arabic", "CJK" };
        private static bool done;

        public static void Apply(IEnumerable<TMP_FontAsset> fonts)
        {
            if (done) return;
            done = true;
            var fallbacks = new List<TMP_FontAsset>();
            try
            {
                foreach (var path in Font.GetPathsToOSFonts())
                {
                    var file = System.IO.Path.GetFileName(path);
                    if (!file.StartsWith("Noto", StringComparison.Ordinal) || !file.Contains("Regular")) continue;
                    if (Array.FindIndex(Scripts, s => file.Contains(s)) < 0) continue;
                    var asset = TMP_FontAsset.CreateFontAsset(path, 0, 72, 7, GlyphRenderMode.SDFAA, 1024, 1024);
                    if (asset != null) fallbacks.Add(asset);
                }
            }
            catch (Exception error)
            {
                Debug.LogWarning($"[DVR] System font fallback unavailable: {error.Message}");
            }

            foreach (var font in fonts)
            {
                if (font == null) continue;
                font.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
                foreach (var fallback in fallbacks)
                    if (!font.fallbackFontAssetTable.Contains(fallback)) font.fallbackFontAssetTable.Add(fallback);
            }
            Debug.Log($"[DVR] {fallbacks.Count} system script fonts available as fallbacks");
        }
    }
}
