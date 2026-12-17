using System;
using DVR;
using Oculus.Interaction;
using Oculus.Interaction.Editor.QuickActions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public static partial class DvrBuild
{
    private static void BuildProjectionRoom(OVRCameraRig rig)
    {
        var station = Place("Projection Room", null, Vector3.zero);
        var camera = rig.centerEyeAnchor.GetComponent<Camera>();
        var links = new DiscDeck.SceneLinks
        {
            passthrough = UnityEngine.Object.FindAnyObjectByType<OVRPassthroughLayer>(),
            station = station,
            head = rig.centerEyeAnchor,
            leftController = rig.leftControllerAnchor,
            rightController = rig.rightControllerAnchor,
        };
        MakeScreen(station, camera, links);
        MakeConsole(station, camera, links);
        MakePanel(station, camera, links);
        MakeControls(camera, links);
        MakeStageControls(camera, links);
        MakeSpeakers(station, links);

        var session = new GameObject("Projection room session");
        links.personal = session.AddComponent<PersonalDrivePanel>();
        session.AddComponent<DiscDeck>().Configure(links);
    }

    private static void MakeScreen(Transform station, Camera camera, DiscDeck.SceneLinks links)
    {
        var screen = Place("Television", station, new Vector3(0, 0.28f, 1.9f));
        links.screen = screen;
        var shell = Finish("Black lacquer", 0x212020, 0.19f, 0.27f);
        var brass = Finish("Brushed bronze", 0x9D714A, 0.42f, 0.37f);
        var frame = new System.Collections.Generic.List<Renderer>();
        AddScreenFrame(frame, screen, "Slim screen frame", 1.075f, 0.621f, 0.012f, 0.029f, shell);
        AddScreenFrame(frame, screen, "Bronze surround", 1.057f, 0.602f, -0.003f, 0.015f, brass);
        AddScreenFrame(frame, screen, "Light absorbing border", 1.052f, 0.597f, -0.009f, 0.009f, shell);
        // The picture is a real mesh so it can curve and carry AI depth; overlays stay on the canvas in front.
        var surfaceObject = Place("Projection surface", screen, new Vector3(0, 0, -0.016f));
        surfaceObject.gameObject.AddComponent<MeshFilter>();
        surfaceObject.gameObject.AddComponent<MeshRenderer>().sharedMaterial = ScreenMaterial();
        var picture = surfaceObject.gameObject.AddComponent<ScreenSurface>();
        var display = MakeCanvas("Display", screen, camera, new Vector3(0, 0, -0.020f), new Vector2(1040, 585), 0.001f);
        picture.Configure(frame.ToArray(), display.transform);
        links.surface = picture;
        var snow = Ui<RawImage>(display.transform, "Tuning static", 0, 0, 1040, 585);
        snow.texture = StaticNoise();
        snow.raycastTarget = false;
        var line = ImageAt(display.transform, "Power line", 0, 0, 1040, 10, new Color(0.93f, 0.95f, 1f));
        links.screenStatus = Label(display.transform, "Insert a disc", 0, 0, 910, 130, 36, Amber, TextAnchor.MiddleCenter);

        // Channel banner, lower left, like a broadcast info bar.
        var banner = Ui<CanvasGroup>(display.transform, "Channel banner", -255, -210, 480, 112);
        Plate(banner.transform, "Banner plate", 0, 0, 480, 112, new Color(Night.r, Night.g, Night.b, 0.9f), 12);
        Plate(banner.transform, "Banner edge", -234, 0, 8, 88, Marquee, 4);
        var number = Label(banner.transform, "1", -170, 0, 110, 96, 50, Amber, TextAnchor.MiddleCenter, emphasis: true);
        var name = Label(banner.transform, "Channel", 62, 18, 340, 44, 28, Paper, TextAnchor.MiddleLeft);
        name.font = bodyBold;
        Fit(name, 20, 30);
        var detail = Label(banner.transform, "", 62, -26, 340, 32, 19, Muted, TextAnchor.MiddleLeft);

        links.television = screen.gameObject.AddComponent<Television>();
        var tv = new SerializedObject(links.television);
        Set(tv, "picture", picture);
        Set(tv, "demoClip", AssetDatabase.LoadAssetAtPath<VideoClip>(Root + "/Media/OfflineDemo.mp4"));
        tv.ApplyModifiedPropertiesWithoutUndo();

        links.screenEffects = screen.gameObject.AddComponent<ScreenEffects>();
        var fx = new SerializedObject(links.screenEffects);
        Set(fx, "television", links.television);
        Set(fx, "picture", picture.transform);
        Set(fx, "staticNoise", snow);
        Set(fx, "powerLine", line);
        Set(fx, "banner", banner);
        Set(fx, "bannerNumber", number);
        Set(fx, "bannerName", name);
        Set(fx, "bannerDetail", detail);
        fx.ApplyModifiedPropertiesWithoutUndo();

        links.depth = screen.gameObject.AddComponent<DepthEstimator>();
        var model = AssetDatabase.LoadAssetAtPath<Unity.InferenceEngine.ModelAsset>(Root + "/Models/DepthAnythingV2Small.onnx");
        if (model == null) throw new InvalidOperationException("Depth Anything V2 Small did not import as a model.");
        links.depth.Configure(model, picture, AssetDatabase.LoadAssetAtPath<Shader>(Root + "/EditorSupport/DepthBlend.shader"),
            AssetDatabase.LoadAssetAtPath<Shader>(Root + "/EditorSupport/DepthPrep.shader"));
    }

    private static Material ScreenMaterial()
    {
        var path = AssetPath("Projection screen", "mat");
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/EditorSupport/Screen.shader");
            if (shader == null) throw new InvalidOperationException("Missing DVR/Screen shader.");
            material = new Material(shader) { name = "Projection screen" };
            AssetDatabase.CreateAsset(material, path);
        }
        return material;
    }

    private static void AddScreenFrame(System.Collections.Generic.List<Renderer> parts, Transform screen,
        string name, float width, float height, float z, float depth, Material material)
    {
        // A bezel needs an aperture: a solid plate can hide both the flat and displaced picture.
        const float innerWidth = 1.04f, innerHeight = 0.585f;
        var side = (width - innerWidth) / 2;
        var top = (height - innerHeight) / 2;
        foreach (var sign in new[] { -1f, 1f })
        {
            parts.Add(Profile(screen, name + " horizontal " + sign, new Vector3(0, sign * (innerHeight + top) / 2, z),
                new Vector3(width, top, depth), material).GetComponent<MeshRenderer>());
            parts.Add(Profile(screen, name + " vertical " + sign, new Vector3(sign * (innerWidth + side) / 2, 0, z),
                new Vector3(side, innerHeight, depth), material).GetComponent<MeshRenderer>());
        }
    }

    private static void MakeConsole(Transform station, Camera camera, DiscDeck.SceneLinks links)
    {
        var console = Place("Projection shelf", station, new Vector3(0, -0.38f, 0.8f));
        links.shelf = console;
        var wood = Finish("Walnut", 0xAA6842, 0.03f, 0.30f, Grain());
        var brass = Finish("Brushed bronze", 0x9D714A, 0.42f, 0.37f);
        var shell = Finish("Black lacquer", 0x212020, 0.19f, 0.27f);
        var graphite = Finish("Graphite", 0x3A3431, 0.11f, 0.20f);
        var felt = Finish("Rack cork", 0x443029, 0, 0.13f);
        Profile(console, "Walnut shelf", new Vector3(0, -0.082f, 0), new Vector3(0.94f, 0.047f, 0.51f), wood);
        Profile(console, "Bronze seam", new Vector3(0, -0.098f, -0.001f), new Vector3(0.93f, 0.009f, 0.505f), brass);

        var player = Place("Optical disc deck", console, new Vector3(0, 0, 0.064f));
        Profile(player, "Die-cast shell", new Vector3(0, 0.019f, 0.069f), new Vector3(0.346f, 0.128f, 0.293f), shell);
        Profile(player, "Smoked top cover", new Vector3(0, 0.084f, 0.078f), new Vector3(0.335f, 0.017f, 0.274f), graphite);
        Profile(player, "Machined fascia", new Vector3(0, 0.009f, -0.084f), new Vector3(0.331f, 0.104f, 0.026f), graphite);
        // The open tray sits left of centre and projects 17 cm forward, hiding anything on the fascia
        // behind or below it from a seated eye. Labels go above the opening and buttons to its right.
        const float trayX = -0.052f;
        Profile(player, "Disc opening", new Vector3(trayX, 0.025f, -0.100f), new Vector3(0.190f, 0.028f, 0.012f), shell);
        Profile(player, "Open disc tray", new Vector3(trayX, 0.012f, -0.174f), new Vector3(0.190f, 0.020f, 0.165f), graphite);
        Profile(player, "Tray pull", new Vector3(trayX, 0.011f, -0.255f), new Vector3(0.173f, 0.013f, 0.015f), brass);
        MeshAt(player, "Outer tray guides", new Vector3(trayX, 0.026f, -0.168f), RingMesh("Optical well", 0.062f, 0.072f, 0.002f), brass);
        var socket = MeshAt(player, "Spindle", new Vector3(trayX, 0.027f, -0.168f),
            RingMesh("Optical spindle", 0.004f, 0.016f, 0.005f), brass);
        links.slot = Place("Disc latch", player, socket.localPosition + Vector3.up * 0.005f);

        for (var i = 0; i < 9; i++)
            Box(player, "Cooling vent", new Vector3(-0.105f + i * 0.026f, 0.093f, 0.15f), new Vector3(0.012f, 0.001f, 0.028f), shell);
        var face = MakeCanvas("Deck fascia controls", player, camera, new Vector3(0, 0.008f, -0.108f), new Vector2(330, 96), 0.001f);
        var brand = Label(face.transform, "DVR", -126, 41, 70, 18, 15, Paper, TextAnchor.MiddleLeft, emphasis: true);
        brand.characterSpacing = 28;
        links.readyLight = ImageAt(face.transform, "Transport light", -88, 41, 11, 5, Amber);
        Label(face.transform, "X  Recenter", -24, 41, 110, 18, 14, Paper, TextAnchor.MiddleLeft);
        links.eject = MakeButton(face.transform, "Eject", 108, 23, 104, 40);
        links.reveal = MakeButton(face.transform, "Controls", 108, -23, 104, 40);
        links.reveal.GetComponentInChildren<TextMeshProUGUI>().fontSize = 19;
        links.eject.GetComponentInChildren<TextMeshProUGUI>().fontSize = 21;
        StyleEject(links.eject);
        QuickActionsAPI.AddPokeCanvasInteraction(face.gameObject);

        links.mechanicalAudio = player.gameObject.AddComponent<AudioSource>();
        links.mechanicalAudio.clip = MechanicalClick();
        links.mechanicalAudio.playOnAwake = false;
        links.mechanicalAudio.spatialBlend = 0.8f;
        links.mechanicalAudio.volume = 0.44f;
        links.mechanicalAudio.minDistance = 0.3f;
        links.mechanicalAudio.maxDistance = 1.5f;

        string[] ids = { "offline", "feature", "personal", "sports", "indian", "news" };
        if (ChannelCatalog.Discs.Count != ids.Length)
            throw new InvalidOperationException("The mounting positions must match the media catalog.");
        links.discs = new DiscDeck.DiscObject[ids.Length];
        for (var i = 0; i < ids.Length; i++)
        {
            var discIndex = i;
            var media = System.Linq.Enumerable.Single(ChannelCatalog.Discs, item => item.Id == ids[discIndex]);
            var x = i < 3 ? -0.33f : 0.33f;
            var z = -0.158f + (i % 3) * 0.158f;
            var rest = Place(media.Name + " cradle", console, new Vector3(x, -0.054f, z));
            Profile(rest, "Recessed cork cradle", Vector3.zero, new Vector3(0.162f, 0.009f, 0.151f), felt);
            Profile(rest, "Rear riser", new Vector3(0, 0.010f, 0.045f), new Vector3(0.106f, 0.024f, 0.042f), graphite);
            var home = Place("Disc position", rest, new Vector3(0, 0.029f, 0));
            home.localRotation = Quaternion.Euler(-20f, i < 3 ? 9f : -9f, 0);
            links.discs[i] = MakeDisc(console, home, media);
        }

        AddLight(station, "Console key", LightType.Point, new Vector3(-0.52f, 0.44f, 0.42f),
            Hex(0xFFE0B7), 1.20f, 2.7f);
    }

    private static DiscDeck.DiscObject MakeDisc(Transform parent, Transform home, ChannelCatalog.Disc media)
    {
        var disc = Place(media.Name + " disc", parent, Vector3.zero);
        MeshAt(disc, "Polycarbonate", Vector3.zero, RingMesh("Optical profile", 0.011f, 0.073f, 0.005f),
            Finish("Optical polycarbonate", 0xADB1AD, 0.30f, 0.65f));
        MeshAt(disc, "Printed artwork", new Vector3(0, 0.0033f, 0), RingMesh("Optical label", 0.014f, 0.071f, 0.0005f),
            Finish("Print " + media.Id, 0xFFFFFF, 0.02f, 0.19f, DiscArt(media.Id)));
        MeshAt(disc, "Mirrored hub", new Vector3(0, 0.0035f, 0), RingMesh("Optical hub", 0.011f, 0.018f, 0.0004f),
            Finish("Optical polycarbonate", 0xADB1AD, 0.30f, 0.65f));
        var print = MakeCanvas("Printed title", disc, null, new Vector3(0, 0.004f, -0.035f),
            new Vector2(236, 67), 0.00043f);
        print.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        ImageAt(print.transform, "Label field", 0, 0, 236, 67, new Color(0.051f, 0.041f, 0.04f, 0.89f));
        Label(print.transform, media.Name, 0, 0, 226, 63,
            media.Name.Length > 19 ? 24 : 29, Paper, TextAnchor.MiddleCenter);
        var collider = disc.gameObject.AddComponent<BoxCollider>();
        collider.size = new Vector3(0.145f, 0.024f, 0.145f);
        disc.SetPositionAndRotation(home.position, home.rotation);
        var interactions = QuickActionsAPI.AddGrabInteraction(disc.gameObject).ToArray();
        var body = disc.GetComponent<Rigidbody>();
        var grabbable = disc.GetComponent<Grabbable>();
        if (body == null || grabbable == null || interactions.Length == 0)
            throw new InvalidOperationException($"Grab template could not configure {media.Name}.");
        grabbable.MaxGrabPoints = 1;
        return new DiscDeck.DiscObject { catalogId = media.Id, home = home, body = body, grabbable = grabbable, interactions = interactions };
    }

    private static void MakePanel(Transform station, Camera camera, DiscDeck.SceneLinks links)
    {
        var housing = Place("Disc and source panel", station, new Vector3(0, -0.599f, 1.22f));
        Profile(housing, "Anodized edge", new Vector3(0, 0, 0.011f), new Vector3(1.061f, 0.253f, 0.017f),
            Finish("Brushed bronze", 0x9D714A, 0.42f, 0.37f));
        var panel = MakeCanvas("Source controls", housing, camera, Vector3.zero, new Vector2(1056, 250), 0.001f);
        links.sourcePanel = housing.gameObject;
        Plate(panel.transform, "Glass surface", 0, 0, 1056, 250, Night, 18);
        ImageAt(panel.transform, "Identity edge", -176, 0, 2, 202, new Color(Muted.r, Muted.g, Muted.b, 0.25f));
        // Left column, top to bottom: title, Drive badge (Personal only), status, then the streaming apps
        // (library) or Open in another player (live and streamed film). DiscDeck moves the status per view.
        links.title = Label(panel.transform, "Disc library", -348, 100, 320, 38, 30, Marquee, TextAnchor.MiddleLeft, emphasis: true);
        links.title.characterSpacing = 2;
        Fit(links.title, 22, links.title.fontSize);
        links.status = Label(panel.transform, "", -348, 38, 320, 84, 19, Paper, TextAnchor.UpperLeft);

        var identity = Plate(panel.transform, "Google Drive account", -348, 60, 323, 40, Hex(0x1F2A3A), 10);
        links.driveIdentity = identity.gameObject;
        var mark = Ui<RawImage>(identity.transform, "Official Google Drive logo", -139, 0, 30, 30);
        mark.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Media/GoogleDrive.png");
        mark.raycastTarget = false;
        if (mark.texture == null) throw new InvalidOperationException("Google Drive's official logo asset is missing.");
        links.driveAccount = Label(identity.transform, "Google Drive", 20, 0, 270, 38, 19, Color.white, TextAnchor.MiddleLeft);
        Fit(links.driveAccount, 16, 19);
        links.driveIdentity.SetActive(false);

        links.discButtons = new Button[links.discs.Length];
        for (var i = 0; i < links.discs.Length; i++)
        {
            var index = i;
            var media = System.Linq.Enumerable.Single(ChannelCatalog.Discs, item => item.Id == links.discs[index].catalogId);
            links.discButtons[i] = MakeSourceTile(panel.transform, media.Name, i);
        }

        links.rows = new Button[5];
        for (var i = 0; i < links.rows.Length; i++)
            links.rows[i] = MakeSourceTile(panel.transform, "", i);

        links.previous = MakeButton(panel.transform, "Previous", -109, -94, 98, 48);
        links.next = MakeButton(panel.transform, "Next", -2, -94, 98, 48);
        links.random = MakeButton(panel.transform, "Random channel", 157, -94, 206, 48);
        links.search = MakeButton(panel.transform, "Search", 105, -94, 98, 48);
        links.back = MakeButton(panel.transform, "Settings", 218, -94, 112, 48);
        links.driveLibrary = MakeButton(panel.transform, "Folders", 365, -94, 165, 48);
        links.category = MakeButton(panel.transform, "All", 365, -94, 165, 48);
        var categoryLabel = links.category.GetComponentInChildren<TextMeshProUGUI>();
        Fit(categoryLabel, 16, 22);

        links.servicesCaption = Label(panel.transform, "Streaming apps", -348, 10, 320, 24, 15, Muted, TextAnchor.MiddleLeft, emphasis: true);
        links.servicesCaption.fontStyle = FontStyles.UpperCase;
        links.servicesCaption.characterSpacing = 10;
        links.netflix = MakeButton(panel.transform, "Netflix", -430, -36, 155, 46);
        links.prime = MakeButton(panel.transform, "Prime Video", -266, -36, 155, 46);
        links.youtube = MakeButton(panel.transform, "YouTube", -430, -94, 155, 46);
        links.hotstar = MakeButton(panel.transform, "JioHotstar", -266, -94, 155, 46);
        links.externalPlayer = MakeButton(panel.transform, "Open in another player", -348, -94, 320, 46);
        links.performance = MakeButton(panel.transform, "Afterglow   /   Live 3D show", 173, -90, 656, 48);
        links.qr = Ui<RawImage>(panel.transform, "Drive pairing QR", 406, 4, 157, 157);
        links.qr.raycastTarget = false;
        links.qr.gameObject.SetActive(false);
        UseControlOverlay(panel);
        QuickActionsAPI.AddRayCanvasInteraction(panel.gameObject);
    }

    private static Button MakeSourceTile(Transform panel, string label, int index)
    {
        var row = MakeButton(panel, label, 5 + 336 * (index % 2), 79 - (index / 2) * 55, 320, 48);
        // Disc and channel names are read, not scanned: sentence case in the reading face.
        var text = row.GetComponentInChildren<TextMeshProUGUI>();
        text.font = body;
        text.fontStyle = FontStyles.Normal;
        text.characterSpacing = 0.5f;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.rectTransform.sizeDelta = new Vector2(288, 42);
        text.fontSize = 22;
        Fit(text, 17, 22);
        return row;
    }

    private static void MakeStageControls(Camera camera, DiscDeck.SceneLinks links)
    {
        links.stageShader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/EditorSupport/Afterglow.shader");
        if (!links.stageShader) throw new InvalidOperationException("Missing Afterglow shader");
        var panel = MakeCanvas("Stage doorway", null, camera, Vector3.zero, new Vector2(260,60), .0016f);
        links.door = MakeButton(panel.transform, "Step inside", 0, 0, 258, 58);
        UseControlOverlay(panel);
        QuickActionsAPI.AddRayCanvasInteraction(panel.gameObject);
        panel.gameObject.SetActive(false);

        var fade = MakeCanvas("Stage fade", links.head, camera, Vector3.forward*.35f, new Vector2(3,3), 1);
        fade.sortingOrder = 32000;
        links.fade = ImageAt(fade.transform, "Curtain", 0, 0, 3, 3, Color.black);
        links.fade.raycastTarget = false;
        UseControlOverlay(fade);
        links.fade.enabled = false;
    }

    private static void MakeControls(Camera camera, DiscDeck.SceneLinks links)
    {
        var controls = MakeCanvas("Transport and room controls", links.screen, camera, new Vector3(0, -0.22f, -0.04f),
            new Vector2(1000, 104), 0.0008f);
        Plate(controls.transform, "Control plate", 0, 0, 1000, 104, Night, 18);
        var t = controls.transform;
        Row(-454,
            ((c, w) => links.discLibrary = MakeButton(t, "Library", c, 12, w, 54), 150),
            ((c, w) => links.rewind = MakeButton(t, "-10s", c, 12, w, 54), 120),
            ((c, w) => links.pause = MakeButton(t, "Play / Pause", c, 12, w, 54), 170),
            ((c, w) => links.forward = MakeButton(t, "+10s", c, 12, w, 54), 120),
            ((c, w) => links.room = MakeButton(t, "Immersive", c, 12, w, 54), 150),
            ((c, w) => links.settings = MakeButton(t, "Settings", c, 12, w, 54), 150));
        links.footer = Label(t, "B / Y: controls   |   X: recenter screen", 0, -31, 950, 28, 17, Muted, TextAnchor.MiddleCenter);

        var settings = MakeCanvas("Cinema settings", t, camera, new Vector3(0, 160, 0), new Vector2(1000, 160), 1);
        Plate(settings.transform, "Settings plate", 0, 0, 1000, 160, Night, 16);
        Row(-414,
            ((c, w) => links.stereo = MakeButton(settings.transform, "3D off", c, 32, w, 50), 140),
            ((c, w) => links.curve = MakeButton(settings.transform, "Flat", c, 32, w, 50), 120),
            ((c, w) => links.sound = MakeButton(settings.transform, "Speaker setup", c, 32, w, 50), 180),
            ((c, w) => links.move = MakeButton(settings.transform, "Position screen", c, 32, w, 50), 190),
            ((c, w) => links.recenter = MakeButton(settings.transform, "Recenter", c, 32, w, 50), 150));
        Row(-313,
            ((c, w) => links.quieter = MakeButton(settings.transform, "Vol -", c, -30, w, 50), 100),
            ((c, w) => links.volumeLabel = Label(settings.transform, "100%", c, -30, w, 50, 22, Paper, TextAnchor.MiddleCenter), 80),
            ((c, w) => links.louder = MakeButton(settings.transform, "Vol +", c, -30, w, 50), 100),
            ((c, w) => links.panelEject = MakeButton(settings.transform, "Eject", c, -30, w, 50), 140),
            ((c, w) => links.hide = MakeButton(settings.transform, "Hide controls", c, -30, w, 50), 170));
        StyleEject(links.panelEject);
        UseControlOverlay(settings);
        QuickActionsAPI.AddRayCanvasInteraction(settings.gameObject);
        links.settingsPanel = settings.gameObject;
        settings.gameObject.SetActive(false);

        var speakers = MakeCanvas("Speaker settings", t, camera, new Vector3(0, 160, 0), new Vector2(1000, 160), 1);
        Plate(speakers.transform, "Speaker plate", 0, 0, 1000, 160, Night, 16);
        Label(speakers.transform, "Grab a speaker to move it. Screen speakers follow screen size. Settings closes this panel.", 0, 42, 950, 42, 17, Paper, TextAnchor.MiddleCenter);
        links.speakerLayout = MakeButton(speakers.transform, "Screen speakers", -342, -26, 220, 48);
        links.addSpeakers = MakeButton(speakers.transform, "Add pair", -96, -26, 180, 48);
        links.removeSpeakers = MakeButton(speakers.transform, "Remove pair", 108, -26, 200, 48);
        links.resetSpeakers = MakeButton(speakers.transform, "Reset positions", 342, -26, 230, 48);
        UseControlOverlay(speakers);
        QuickActionsAPI.AddRayCanvasInteraction(speakers.gameObject);
        links.speakerPanel = speakers.gameObject;
        speakers.gameObject.SetActive(false);

        foreach (var seek in new[] { links.rewind, links.forward })
            seek.GetComponentInChildren<TextMeshProUGUI>().fontStyle = FontStyles.Normal;
        UseControlOverlay(controls);
        QuickActionsAPI.AddRayCanvasInteraction(controls.gameObject);
        var restore = MakeCanvas("Restore controls", links.screen, camera, new Vector3(0, -0.26f, -0.04f), new Vector2(198, 55), 0.0008f);
        links.floatingReveal = MakeButton(restore.transform, "Show controls", 0, 0, 188, 53);
        UseControlOverlay(restore);
        QuickActionsAPI.AddRayCanvasInteraction(restore.gameObject);
        restore.gameObject.SetActive(false);
    }

    // A stereo pair follows the screen; additional pairs are added from speaker settings.
    private static void MakeSpeakers(Transform station, DiscDeck.SceneLinks links)
    {
        var root = Place("Room speakers", station, Vector3.zero);
        var outputs = new[]
        {
            MakeSpeaker(root, SpeakerOutput.Role.Left, new Vector3(-0.72f, -0.15f, -0.15f)),
            MakeSpeaker(root, SpeakerOutput.Role.Right, new Vector3(0.72f, -0.15f, -0.15f)),
        };

        var direct = new GameObject("Headphones output", typeof(AudioSource)).AddComponent<SpeakerOutput>();
        direct.transform.SetParent(root, false);
        direct.Configure(SpeakerOutput.Role.Headphones, null);
        links.speakers = root.gameObject.AddComponent<SpeakerRig>();
        links.speakers.Configure(outputs, direct, links.screen);
    }

    private static SpeakerOutput MakeSpeaker(Transform root, SpeakerOutput.Role role, Vector3 at)
    {
        var walnut = Finish("Walnut", 0xAA6842, 0.03f, 0.30f, Grain());
        var cloth = Finish("Speaker cloth", 0x1F1C1B, 0f, 0.08f);
        var graphite = Finish("Graphite", 0x3A3431, 0.11f, 0.20f);
        var brass = Finish("Brushed bronze", 0x9D714A, 0.42f, 0.37f);
        var box = new Vector3(0.20f, 0.34f, 0.22f);

        var speaker = Place($"Speaker {role}", root, at);
        // Front (local -Z) faces the seat at the station origin.
        var away = new Vector3(at.x, 0, 1.9f + at.z);
        speaker.localRotation = Quaternion.LookRotation(away.sqrMagnitude > 0.01f ? away : Vector3.forward, Vector3.up);
        Profile(speaker, "Cabinet", Vector3.zero, box, walnut);
        Profile(speaker, "Grille baffle", new Vector3(0, 0, -box.z / 2 - 0.002f), new Vector3(box.x - 0.014f, box.y - 0.014f, 0.006f), cloth);

        var face = Quaternion.Euler(-90, 0, 0);
        const float woofer = 0.068f;
        var wooferY = -box.y * 0.17f;
        var surround = MeshAt(speaker, "Woofer surround", new Vector3(0, wooferY, -box.z / 2 - 0.006f),
            RingMesh("Woofer surround", woofer * 0.82f, woofer, 0.004f), graphite);
        surround.localRotation = face;
        var cone = MeshAt(speaker, "Woofer cone", new Vector3(0, wooferY, -box.z / 2 - 0.005f),
            RingMesh("Woofer cone", woofer * 0.2f, woofer * 0.82f, 0.003f), cloth);
        cone.localRotation = face;
        var cap = MeshAt(speaker, "Dust cap", new Vector3(0, wooferY, -box.z / 2 - 0.008f),
            RingMesh("Dust cap", 0f, 0.022f, 0.003f), graphite);
        cap.SetParent(cone, true);
        var tweeter = MeshAt(speaker, "Tweeter", new Vector3(0, box.y * 0.27f, -box.z / 2 - 0.006f),
            RingMesh("Tweeter", 0.006f, 0.019f, 0.004f), brass);
        tweeter.localRotation = face;

        // Level ring: glows with the speaker's own signal so each source reads as live from across the room.
        var glow = MeshAt(speaker, "Level ring", new Vector3(0, wooferY, -box.z / 2 - 0.0045f),
            RingMesh("Level ring", woofer * 1.02f, woofer * 1.1f, 0.002f), SpeakerGlow());
        glow.localRotation = face;

        var collider = speaker.gameObject.AddComponent<BoxCollider>();
        collider.size = box + new Vector3(0.02f, 0.02f, 0.02f);
        speaker.gameObject.AddComponent<AudioSource>();
        var output = speaker.gameObject.AddComponent<SpeakerOutput>();
        output.Configure(role, cone, glow.GetComponent<MeshRenderer>());
        var acoustic = speaker.gameObject.AddComponent<MetaXRAudioSource>();
        acoustic.EnableSpatialization = true;
        acoustic.EnableAcoustics = true;
        acoustic.ReverbSendDb = -60f;
        // Ray grab lets the wearer push a speaker into a far corner of the room.
        QuickActionsAPI.AddRayGrabInteraction(speaker.gameObject);
        QuickActionsAPI.AddGrabInteraction(speaker.gameObject);
        return output;
    }

    private static Material SpeakerGlow()
    {
        var material = Finish("Speaker glow", 0x2A2016, 0f, 0.4f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", Color.black);
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void UseControlOverlay(Canvas canvas)
    {
        foreach (var text in canvas.GetComponentsInChildren<TMP_Text>(true))
            text.fontSharedMaterial = OverlayText(text.font);
        var path = AssetPath("Floating controls", "mat");
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/EditorSupport/VisibleControls.shader");
            if (shader == null) throw new InvalidOperationException("Missing floating controls shader.");
            material = new Material(shader) { name = "Floating controls" };
            AssetDatabase.CreateAsset(material, path);
        }

        foreach (var graphic in canvas.GetComponentsInChildren<Graphic>(true))
            if (graphic is not TMP_Text) graphic.material = material;
    }

    private static void StyleEject(Button button)
    {
        var colors = button.colors;
        colors.normalColor = Danger;
        colors.highlightedColor = Hex(0xF26D71);
        colors.selectedColor = Danger;
        colors.pressedColor = Hex(0xB83236);
        colors.disabledColor = Hex(0x2A1C20);
        button.colors = colors;
        button.GetComponentInChildren<TextMeshProUGUI>().color = Color.white;
    }
}
