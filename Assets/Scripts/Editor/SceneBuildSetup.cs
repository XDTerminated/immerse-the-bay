using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;

/// <summary>
/// Automatically adds required scenes to build settings
/// Run this via Tools -> Setup Build Scenes
/// </summary>
public class SceneBuildSetup
{
    [MenuItem("Tools/Setup Build Scenes")]
    public static void SetupBuildScenes()
    {
        // Scene names to add (in order)
        string[] sceneNames = { "Classroom Scene", "Test Scene", "gf" };

        // Find all scenes in Assets folder
        string[] guids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" });

        // Convert GUIDs to paths
        var scenePaths = guids.Select(guid => AssetDatabase.GUIDToAssetPath(guid)).ToList();

        // Filter to only our required scenes
        var requiredScenes = scenePaths.Where(path =>
        {
            string sceneName = System.IO.Path.GetFileNameWithoutExtension(path);
            return sceneNames.Contains(sceneName);
        }).ToList();

        if (requiredScenes.Count == 0)
        {
            EditorUtility.DisplayDialog("Error",
                $"Could not find scenes: {string.Join(", ", sceneNames)}\n\n" +
                "Make sure your scene files are named correctly:\n" +
                "- Classroom Scene.unity\n" +
                "- Test Scene.unity\n" +
                "- gf.unity",
                "OK");
            return;
        }

        // Create EditorBuildSettingsScene array
        var buildScenes = requiredScenes.Select(path =>
            new EditorBuildSettingsScene(path, true)
        ).ToArray();

        // Set the build settings
        EditorBuildSettings.scenes = buildScenes;

        // Show success message
        string sceneList = string.Join("\n", requiredScenes.Select(p =>
            $"  - {System.IO.Path.GetFileNameWithoutExtension(p)}"
        ));

        EditorUtility.DisplayDialog("Success!",
            $"Added {requiredScenes.Count} scenes to build settings:\n\n{sceneList}\n\n" +
            "Scene order: Classroom Scene → Test Scene → gf",
            "OK");

        UnityEngine.Debug.Log($"[SceneBuildSetup] Added {requiredScenes.Count} scenes to build settings");
    }
}
