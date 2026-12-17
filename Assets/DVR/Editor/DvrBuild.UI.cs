using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// DVR design system. One place for colour, type, spacing and shape so every panel matches.
//   Night / Surface / Hover / Press  dark cinema glass, cool so the warm accent and the film stand out
//   Marquee                          the single accent: titles, focus edges, channel numbers
//   Paper / Muted                    primary and secondary text (contrast 15:1 and 7:1 on Night)
//   Danger                           Eject only
// Type: Anton (display, tracked, uppercase on buttons) for headings, buttons and numbers;
// Atkinson Hyperlegible for anything read as a sentence. Canvas units are millimetres.
public static partial class DvrBuild
{
    private static readonly Color Night = Hex(0x0D1016);
    private static readonly Color Surface = Hex(0x1A212B);
    private static readonly Color Hover = Hex(0x23424B);
    private static readonly Color Press = Hex(0x2E6370);
    private static readonly Color Disabled = Hex(0x141820);
    private static readonly Color Marquee = Hex(0xFFB547);
    private static readonly Color Paper = Hex(0xF4F1EA);
    private static readonly Color Muted = Hex(0x9AA5B4);
    private static readonly Color Danger = Hex(0xE5484D);
    // Older names kept for the 3D props that already use them.
    private static readonly Color Amber = Marquee;
    private static readonly Color Case = Surface;

    private const float Gap = 10;      // between controls
    private const float Pad = 24;      // panel inset
    private const string UiFolder = Root + "/UI";

    private static TMP_FontAsset display, body, bodyBold;

    private static void PrepareTypography()
    {
        if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            throw new InvalidOperationException("Assets/TextMesh Pro is missing. Restore it from Git (TMP Essential Resources, unpacked from com.unity.ugui).");
        display = FontAsset("Anton-Regular.ttf", "Anton SDF");
        body = FontAsset("AtkinsonHyperlegible-Regular.ttf", "Atkinson SDF");
        bodyBold = FontAsset("AtkinsonHyperlegible-Bold.ttf", "Atkinson Bold SDF");
    }

    private static TMP_FontAsset FontAsset(string file, string name)
    {
        var path = $"{Root}/Typography/{name}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (asset == null)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>($"{Root}/Typography/{file}");
            if (font == null) throw new InvalidOperationException($"Missing font {file}.");
            asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024);
            asset.name = name;
            AssetDatabase.CreateAsset(asset, path);
            asset.atlasTextures[0].name = name + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            asset.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
        }
        // Mobile SDF is the Quest-friendly variant; pre-bake Latin so the first frame needs no atlas work.
        asset.material.shader = Shader.Find("TextMeshPro/Mobile/Distance Field");
        asset.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~·•−–—…▶₹");
        EditorUtility.SetDirty(asset);
        return asset;
    }

    // Floating controls draw over the scene (ZTest Always); their text needs the overlay SDF shader.
    private static Material OverlayText(TMP_FontAsset font)
    {
        var path = $"{UiFolder}/{font.name} Overlay.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Folder(UiFolder);
            material = new Material(font.material) { name = font.name + " Overlay" };
            AssetDatabase.CreateAsset(material, path);
        }
        material.CopyPropertiesFromMaterial(font.material);
        material.shader = Shader.Find("TextMeshPro/Mobile/Distance Field Overlay");
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        AssetDatabase.CreateFolder(Path.GetDirectoryName(path)!.Replace('\\', '/'), Path.GetFileName(path));
    }

    // A white rounded rectangle, 9-sliced, tinted per use. Corner radius 24 px.
    private static Sprite RoundedSprite()
    {
        Folder(UiFolder);
        var path = $"{UiFolder}/Rounded.png";
        if (!File.Exists(path))
        {
            const int size = 96, radius = 24;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius), 0);
                    var dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius), 0);
                    var edge = radius - Mathf.Sqrt(dx * dx + dy * dy);
                    texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(edge + 0.5f)));
                }
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteBorder.x < 1)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = new Vector4(30, 30, 30, 30);
            importer.mipmapEnabled = true;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // A rounded plate. radius is the corner radius in millimetres.
    private static Image Plate(Transform parent, string name, float x, float y, float width, float height, Color color, float radius = 14)
    {
        var image = ImageAt(parent, name, x, y, width, height, color);
        image.sprite = RoundedSprite();
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 24f / Mathf.Max(1, radius);
        return image;
    }

    private static Image ImageAt(Transform parent, string name, float x, float y, float width, float height, Color color)
    {
        var image = Ui<Image>(parent, name, x, y, width, height);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextAlignmentOptions Align(TextAnchor anchor) => anchor switch
    {
        TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
        TextAnchor.UpperCenter => TextAlignmentOptions.Top,
        TextAnchor.UpperRight => TextAlignmentOptions.TopRight,
        TextAnchor.MiddleLeft => TextAlignmentOptions.MidlineLeft,
        TextAnchor.MiddleRight => TextAlignmentOptions.MidlineRight,
        TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft,
        TextAnchor.LowerCenter => TextAlignmentOptions.Bottom,
        TextAnchor.LowerRight => TextAlignmentOptions.BottomRight,
        _ => TextAlignmentOptions.Midline,
    };

    // emphasis: Anton display type with tracking. Otherwise Atkinson Hyperlegible for reading.
    private static TextMeshProUGUI Label(Transform parent, string text, float x, float y, float width, float height,
        int size, Color color, TextAnchor align, bool emphasis = false)
    {
        var label = Ui<TextMeshProUGUI>(parent, text, x, y, width, height);
        label.font = emphasis ? display : body;
        label.text = text;
        label.fontSize = emphasis ? size * 1.08f : size;
        label.characterSpacing = emphasis ? 3 : 0.5f;
        label.lineSpacing = emphasis ? 0 : 6;
        label.color = color;
        label.alignment = Align(align);
        label.textWrappingMode = TextWrappingModes.Normal;
        // Anton's line box is ~1.5 em; Ellipsis/Truncate would hide a line taller than its rect.
        label.overflowMode = TextOverflowModes.Overflow;
        // Channel, Drive and playlist names are untrusted: never interpret them as markup.
        label.richText = false;
        label.raycastTarget = false;
        return label;
    }

    private static void Fit(TMP_Text label, float min, float max)
    {
        label.enableAutoSizing = true;
        label.fontSizeMin = min;
        label.fontSizeMax = max;
    }

    private static Button MakeButton(Transform parent, string name, float x, float y, float width, float height)
    {
        var image = Plate(parent, name, x, y, width, height, Color.white, Mathf.Min(12, height * 0.24f));
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.normalColor = Surface;
        colors.highlightedColor = Hover;
        colors.selectedColor = Surface;
        colors.pressedColor = Press;
        colors.disabledColor = Disabled;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.targetGraphic = image;
        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        var label = Label(button.transform, name, 0, 1, width - 16, height - 8, 21, Paper, TextAnchor.MiddleCenter, emphasis: true);
        label.fontStyle = FontStyles.UpperCase;
        label.characterSpacing = 6;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        Fit(label, 14, label.fontSize);
        return button;
    }

    // Lays buttons left to right with an even gap. Returns the right edge.
    private static float Row(float left, params (Action<float, float> place, float width)[] items)
    {
        var x = left;
        foreach (var item in items)
        {
            item.place(x + item.width / 2, item.width);
            x += item.width + Gap;
        }
        return x - Gap;
    }
}
