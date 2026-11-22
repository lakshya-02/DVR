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
        if (text.Contains("androidx.media3:media3-exoplayer")) return;
        text += "\n// DVR playback engine (Assets/Plugins/Android/DvrPlayer.java)\ndependencies {\n"
            + $"    implementation 'androidx.media3:media3-exoplayer:{Media3}'\n"
            + $"    implementation 'androidx.media3:media3-exoplayer-hls:{Media3}'\n"
            + $"    implementation 'androidx.media3:media3-datasource:{Media3}'\n"
            + "}\n";
        File.WriteAllText(build, text);

        var properties = Path.Combine(path, "..", "gradle.properties");
        if (File.Exists(properties))
        {
            var lines = File.ReadAllText(properties);
            if (!lines.Contains("android.useAndroidX=true"))
                File.AppendAllText(properties, "\nandroid.useAndroidX=true\n");
        }
    }
}
