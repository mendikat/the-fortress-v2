using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Menú Fortress: prepara el proyecto (escena y ajustes) y compila el juego en Build/.</summary>
public static class BuildGame
{
    const string Scene = "Assets/Scenes/Fortress.unity";

    [MenuItem("Fortress/Preparar proyecto")]
    public static void Setup()
    {
        PlayerSettings.productName = "The Fortress";
        PlayerSettings.companyName = "Fortress";
        PlayerSettings.colorSpace = ColorSpace.Gamma;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.runInBackground = true;
        PlayerSettings.resizableWindow = true;
        if (!File.Exists(Scene))
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("The Fortress").AddComponent<Game>();
            EditorSceneManager.SaveScene(s, Scene);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Fortress/Compilar para Windows")]
    public static void Windows()
    {
        // en la línea de órdenes, -salida fichero.exe compila en otro sitio (p. ej. con el juego abierto)
        var a = System.Environment.GetCommandLineArgs();
        int k = System.Array.IndexOf(a, "-salida");
        string exe = k >= 0 && k + 1 < a.Length ? a[k + 1] : "Build/Fortress.exe";
        Setup();
        var r = BuildPipeline.BuildPlayer(new[] { Scene }, exe, BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log($"COMPILACIÓN: {r.summary.result}, {r.summary.totalErrors} errores, {r.summary.totalSize / 1048576} MB");
        if (Application.isBatchMode && r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
