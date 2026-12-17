using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class DvrBuild
{
    // Only for an explicit simulator test invocation from the command line.
    public static void RunSimulator()
    {
        ConfigureSimulator();
        EditorSceneManager.OpenScene(ScenePath);
        CheckPlaybackConfiguration();
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        Debug.Log("[DVR sim] Opening Play mode");
        EditorApplication.EnterPlaymode();
    }
}
