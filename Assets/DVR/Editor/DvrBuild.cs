using System;
using System.IO;
using Meta.XR;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;
using DVR;
using Oculus.Interaction;
using Oculus.Interaction.Editor.QuickActions;
using Oculus.Interaction.OVR.Editor.QuickActions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public static partial class DvrBuild
{
    private const string Root = "Assets/DVR";
    private const string ScenePath = Root + "/DVR.unity";

    [MenuItem("DVR/Rebuild prototype scene")]
    public static void Assemble()
    {
        PrepareTypography();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        OVRQuickActionsAPI.AddOVRInteractionRig();
        var rig = UnityEngine.Object.FindAnyObjectByType<OVRCameraRig>();
        if (rig == null) throw new InvalidOperationException("Meta interaction rig has no OVRCameraRig.");
        foreach (var component in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (component.GetType().Name is "OVRDebugHeadController" or "OVRSceneSampleController" or "OVRPlayerController" or "OVRRuntimeController")
                UnityEngine.Object.DestroyImmediate(component);
        var manager = rig.GetComponent<OVRManager>();
        var managerFields = new SerializedObject(manager);
        managerFields.FindProperty("_trackingOriginType").intValue = (int)OVRManager.TrackingOrigin.FloorLevel;
        managerFields.FindProperty(nameof(OVRManager.isInsightPassthroughEnabled)).boolValue = true;
        managerFields.ApplyModifiedPropertiesWithoutUndo();

        new GameObject("Room passthrough").AddComponent<OVRPassthroughLayer>();
        foreach (var camera in rig.GetComponentsInChildren<Camera>(true))
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
        }

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Hex(0x7D6C61);
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = StudioReflection();
        RenderSettings.reflectionIntensity = 0.85f;
        BuildProjectionRoom(rig);

        ConfigureAndroid();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new InvalidOperationException("DVR scene could not be saved.");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("[DVR] Prototype scene assembled");
    }

    public static void RebuildAndroid()
    {
        Assemble();
        Android();
    }

    public static void Android()
    {
        BuildAndroid(false);
    }

    public static void RebuildWiredPilot()
    {
        Assemble();
        BuildAndroid(true);
    }

    private static void BuildAndroid(bool wiredPilot)
    {
        if (!File.Exists(ScenePath)) Assemble();
        else ConfigureAndroid();
        CheckPlaylistParser();
        CheckAudioBridge();
        CheckPlaybackConfiguration();
        var args = Environment.GetCommandLineArgs();
        var outputAt = Array.IndexOf(args, "-buildOutput") + 1;
        var output = outputAt > 0 && outputAt < args.Length ? args[outputAt] : "Builds/DVR.apk";
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
        var build = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = output,
            target = BuildTarget.Android,
            options = wiredPilot ? BuildOptions.Development : BuildOptions.None,
            extraScriptingDefines = wiredPilot ? new[] { "DVR_WIRED_PILOT" } : Array.Empty<string>()
        });
        if (build.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Android build {build.summary.result} ({build.summary.totalErrors} errors)");
        Debug.Log($"[DVR] APK built at {output}");
    }

    private static void ConfigureAndroid()
    {
        ConfigureOpenXR();
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.allowUnsafeCode = true; // AndroidLiveVideo reads the Media3 audio buffer address.
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.graphicsJobs = false;
        PlayerSettings.companyName = "Lakshya";
        PlayerSettings.productName = "DVR";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.lakshya.dvr");
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.insecureHttpOption = InsecureHttpOption.DevelopmentOnly;
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });

        // Room speakers: Meta XR Audio HRTF spatializer. AudioBridge measures the mixer latency for lip-sync.
        var audio = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]);
        audio.FindProperty("m_SpatializerPlugin").stringValue = "Meta XR Audio";
        audio.FindProperty("m_DSPBufferSize").intValue = 1024; // 512 made Meta XR Audio fail with error 2001.
        audio.FindProperty("m_SampleRate").intValue = 48000;     // "Device default" resolved to 24 kHz on Quest 3.
        audio.ApplyModifiedPropertiesWithoutUndo();

        var config = OVRProjectConfig.CachedProjectConfig;
        config.insightPassthroughSupport = OVRProjectConfig.FeatureSupport.Required;
        EditorUtility.SetDirty(config);
        OVRManifestPreprocessor.GenerateOrUpdateAndroidManifest(true);

        // The SDK generates a disabled developer agent with machine-specific settings.
        var localAgent = AssetDatabase.LoadMainAssetAtPath("Assets/Resources/DevAgentSettings.asset");
        if (localAgent != null)
        {
            var settings = new SerializedObject(localAgent);
            settings.FindProperty("enabled").boolValue = false;
            settings.FindProperty("serverAddress").stringValue = "";
            settings.FindProperty("accessToken").stringValue = "";
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
    }

    [MenuItem("DVR/Configure simulator OpenXR")]
    public static void ConfigureSimulator() => ConfigureOpenXR(BuildTargetGroup.Standalone);

    private static void ConfigureOpenXR(BuildTargetGroup target = BuildTargetGroup.Android)
    {
        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget settings))
        {
            settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            Directory.CreateDirectory("Assets/XR");
            AssetDatabase.CreateAsset(settings, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, settings, true);
        }

        if (!settings.HasManagerSettingsForBuildTarget(target))
            settings.CreateDefaultManagerSettingsForBuildTarget(target);

        var general = settings.SettingsForBuildTarget(target);
        general.InitManagerOnStart = true;
        const string loader = "UnityEngine.XR.OpenXR.OpenXRLoader";
        if (!XRPackageMetadataStore.IsLoaderAssigned(loader, target)
            && !XRPackageMetadataStore.AssignLoader(general.Manager, loader, target))
            throw new InvalidOperationException($"Could not assign the {target} OpenXR loader.");

        FeatureHelpers.RefreshFeatures(target);
        var openXR = OpenXRSettings.GetSettingsForBuildTargetGroup(target);
        var subsampled = openXR.GetFeature<MetaXRSubsampledLayout>();
        if (subsampled != null) { subsampled.enabled = false; EditorUtility.SetDirty(subsampled); }
        openXR.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
        if (target == BuildTargetGroup.Android) Enable<MetaQuestFeature>(openXR);
        Enable<MetaXRFeature>(openXR);
        Enable<OculusTouchControllerProfile>(openXR);
        Enable<MetaQuestTouchPlusControllerProfile>(openXR);
        EditorUtility.SetDirty(openXR);
        EditorUtility.SetDirty(settings);
        EditorUtility.SetDirty(general);
        EditorUtility.SetDirty(general.Manager);
        AssetDatabase.SaveAssets();
    }

    private static void Enable<T>(OpenXRSettings settings) where T : OpenXRFeature
    {
        var feature = settings.GetFeature<T>();
        if (feature == null) throw new InvalidOperationException($"Missing OpenXR feature {typeof(T).Name}.");

        feature.enabled = true;
        EditorUtility.SetDirty(feature);
    }

    private static Color Hex(uint hex) =>
        new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

    private static Transform Place(string name, Transform parent, Vector3 offset)
    {
        var position = new GameObject(name).transform;
        position.SetParent(parent, false);
        position.localPosition = offset;
        return position;
    }

    private static void Box(Transform parent, string name, Vector3 center, Vector3 size, Material material)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = center;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
    }

    // Flat top and bottom faces with their own vertices, so printed artwork is lit evenly to the rim.
    private static Mesh RingMesh(string name, float inner, float outer, float thickness)
    {
        const int segments = 64;
        var vertices = new System.Collections.Generic.List<Vector3>();
        var triangles = new System.Collections.Generic.List<int>();
        var top = Vector3.up * (thickness / 2);
        for (var index = 0; index < segments; index++)
        {
            var theta = Mathf.PI * 2 * index / segments;
            var radial = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));
            // 0-1 top face, 2-3 bottom face, 4-5 outer wall, 6-7 inner wall.
            vertices.AddRange(new[] { radial * inner + top, radial * outer + top, radial * inner - top, radial * outer - top,
                radial * outer + top, radial * outer - top, radial * inner + top, radial * inner - top });
        }

        for (var index = 0; index < segments; index++)
        {
            var v = 8 * index;
            var n = 8 * ((index + 1) % segments);
            triangles.AddRange(new[] { v, n, n + 1, v, n + 1, v + 1, v + 2, v + 3, n + 3, v + 2, n + 3, n + 2,
                v + 4, n + 4, n + 5, v + 4, n + 5, v + 5, v + 6, v + 7, n + 7, v + 6, n + 7, n + 6 });
        }

        var uv = new System.Collections.Generic.List<Vector2>();
        foreach (var vertex in vertices)
            uv.Add(new Vector2(vertex.x, vertex.z) / (2f * outer) + Vector2.one * 0.5f);
        return StoreMesh($"{Root}/{name}.asset", name, vertices, uv, triangles);
    }

    private static Canvas MakeCanvas(string name, Transform parent, Camera camera, Vector3 center, Vector2 size, float scale)
    {
        var canvas = new GameObject(name, typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
        var rect = (RectTransform)canvas.transform;
        rect.SetParent(parent, false);
        rect.localPosition = center;
        rect.localScale = Vector3.one * scale;
        rect.sizeDelta = size;
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        return canvas;
    }

    private static T Ui<T>(Transform parent, string name, float x, float y, float width, float height) where T : Component
    {
        var item = new GameObject(name, typeof(RectTransform), typeof(T));
        var rect = (RectTransform)item.transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
        return item.GetComponent<T>();
    }

    private static void Set(SerializedObject target, string name, UnityEngine.Object value) =>
        target.FindProperty(name).objectReferenceValue = value;

    private static void SetArray(SerializedObject target, string name, UnityEngine.Object[] values)
    {
        var array = target.FindProperty(name);
        array.arraySize = values.Length;
        for (var index = 0; index < values.Length; index++)
            array.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
    }
}
