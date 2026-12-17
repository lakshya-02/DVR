using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class DvrBuild
{
    // Renders the generated scene from a seated eye at the station origin. No headset or passthrough involved.
    [MenuItem("DVR/Render preview images")]
    public static void RenderPreview()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        // Match the runtime browse state: library tiles visible, Drive and channel-only controls hidden.
        var hidden = new System.Collections.Generic.HashSet<string> { "", "Previous", "Next", "Random channel", "Search",
            "Settings", "Folders", "All", "Open in another player", "Drive pairing QR", "Google Drive account" };
        foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name is "Tuning static" or "Power line" or "Channel banner") t.gameObject.SetActive(false);
        foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.parent != null && t.parent.name == "Source controls" && hidden.Contains(t.name))
                t.gameObject.SetActive(false);

        // Untracked hand and controller models sit at the rig origin in the Editor and would surround the eye.
        foreach (var renderer in Object.FindAnyObjectByType<OVRCameraRig>().GetComponentsInChildren<Renderer>(true))
            renderer.enabled = false;

        var output = Path.GetFullPath("Builds/Preview");
        Directory.CreateDirectory(output);
        var camera = new GameObject("Preview camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.36f, 0.36f, 0.38f);
        camera.nearClipPlane = 0.02f;
        camera.allowMSAA = true;
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            canvas.worldCamera = camera;

        Shoot(camera, output, "seated", Vector3.zero, new Vector3(0, -0.30f, 1f), 70);
        Shoot(camera, output, "panels", Vector3.zero, new Vector3(0, -0.52f, 1.22f), 42);
        Shoot(camera, output, "deck", new Vector3(0, -0.02f, 0.02f), new Vector3(0, -0.40f, 0.40f), 50);
        Shoot(camera, output, "disc", new Vector3(-0.22f, -0.20f, 0.12f), new Vector3(-0.33f, -0.43f, 0.43f), 30);
        Shoot(camera, output, "screen", Vector3.zero, new Vector3(0, 0.45f, 3f), 40);

        // Personal view with the longest disconnected-companion message, as DiscDeck lays it out.
        var retryShown = false;
        foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.parent == null || t.parent.name != "Source controls") continue;
            var personalOnly = t.name is "Previous" or "Next" or "Search" or "Settings" or "Folders" or "Google Drive account";
            var libraryOnly = t.name is "Netflix" or "Prime Video" or "YouTube" or "JioHotstar" or "Streaming apps" or "Afterglow   /   Live 3D show"
                || System.Array.Exists(new[] { "Big Buck Bunny", "Sita Sings the Blues", "Personal Media", "Live Sports", "Indian TV", "World News" }, n => n == t.name);
            if (personalOnly) t.gameObject.SetActive(true);
            if (libraryOnly) t.gameObject.SetActive(false);
            if (!retryShown && t.name == "" && t.GetComponent<UnityEngine.UI.Button>())
            {
                retryShown = true;
                t.gameObject.SetActive(true);
                t.GetComponentInChildren<TMPro.TMP_Text>().text = "Retry connection";
            }
        }
        foreach (var text in Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (text.name == "Disc library") text.text = "Personal · Google";
            if (text.name == "Google Drive" ) text.text = "Connection unavailable";
            if (text.name != "" || text.transform.parent.name != "Source controls" || text.alignment != TMPro.TextAlignmentOptions.TopLeft) continue;
            text.gameObject.SetActive(true);
            text.text = "Start the DVR companion on your PC and reconnect Quest by USB.";
            text.rectTransform.anchoredPosition = new Vector2(-348, 8);
            text.rectTransform.sizeDelta = new Vector2(320, 60);
        }
        Shoot(camera, output, "personal", Vector3.zero, new Vector3(0, -0.60f, 1.22f), 34);
        Object.DestroyImmediate(camera.gameObject);
        Debug.Log($"[DVR] Preview images written to {output}");
    }

    private static void Shoot(Camera camera, string folder, string name, Vector3 eye, Vector3 target, float fov)
    {
        const int width = 1600, height = 1000;
        camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
        camera.fieldOfView = fov;
        var target2 = new RenderTexture(width, height, 24) { antiAliasing = 4 };
        camera.targetTexture = target2;
        camera.Render();
        RenderTexture.active = target2;
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        RenderTexture.active = null;
        camera.targetTexture = null;
        File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
        Object.DestroyImmediate(image);
        target2.Release();
    }
}
