// Editor bootstrap: builds the runtime scene programmatically using the Unity 4.5 editor API
// (EditorApplication.NewScene / SaveScene — EditorSceneManager does not exist in 4.5).
// Run via:  Unity.exe -quit -batchmode -projectPath <proj> -executeMethod SceneBootstrap.Build -logFile <log>
using UnityEngine;
using UnityEditor;
using LadderSim.Unity;

public class SceneBootstrap
{
    public static void Build()
    {
        string folder = "Assets/Scenes";
        if (!System.IO.Directory.Exists(folder))
        {
            AssetDatabase.CreateFolder("Assets", "Scenes");
            AssetDatabase.Refresh();
        }

        EditorApplication.NewScene();

        GameObject go = new GameObject("LadderSim");
        go.AddComponent<PlcController>();
        go.AddComponent<MainApp>();

        string path = folder + "/Main.unity";
        bool saved = EditorApplication.SaveScene(path);
        AssetDatabase.Refresh();
        if (!saved)
        {
            Debug.LogError("SceneBootstrap: SaveScene failed for " + path);
            return;
        }

        // Mark the scene as part of the build so a Windows player includes it.
        EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene(path, true)
        };

        Debug.Log("SceneBootstrap: wrote " + path);
    }
}