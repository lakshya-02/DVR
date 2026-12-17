using System.IO;
using UnityEditor.Android;

// Adds Media3 to the generated Gradle library so DvrPlayer.java compiles. Kept in code rather than a
// custom template so Unity upgrades keep their own template.
public sealed class DvrGradle : IPostGenerateGradleAndroidProject
{
    private const string Media3 = "1.11.1";
    public int callbackOrder => 100;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        var build = Path.Combine(path, "build.gradle");
        var text = File.ReadAllText(build);
        // Unity/Meta bring older jdk7/jdk8 artifacts; align them with the merged Kotlin stdlib.
        if (!text.Contains("org.jetbrains.kotlin:kotlin-bom"))
            text += "\ndependencies { implementation platform('org.jetbrains.kotlin:kotlin-bom:1.8.0') }\n";
        if (!text.Contains("androidx.media3:media3-exoplayer"))
            text += "\n// DVR playback engine (Assets/Plugins/Android/DvrPlayer.java)\ndependencies {\n"
            + $"    implementation 'androidx.media3:media3-exoplayer:{Media3}'\n"
            + $"    implementation 'androidx.media3:media3-exoplayer-hls:{Media3}'\n"
            + $"    implementation 'androidx.media3:media3-datasource:{Media3}'\n"
            + "}\n";
        File.WriteAllText(build, text);

        // Compile Media3 against the installed API 36 without changing the app's target/min SDK.
        foreach (var module in new[] { build, Path.Combine(path, "..", "launcher", "build.gradle") })
        {
            var moduleText = File.ReadAllText(module);
            if (!moduleText.Contains("// DVR compile API"))
                File.AppendAllText(module, "\n// DVR compile API: required by Media3\nandroid { compileSdk 36 }\n");
        }

        var properties = Path.Combine(path, "..", "gradle.properties");
        if (File.Exists(properties))
        {
            var lines = File.ReadAllText(properties);
            if (!lines.Contains("android.useAndroidX=true"))
                File.AppendAllText(properties, "\nandroid.useAndroidX=true\n");
        }
    }
}
