using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class VOlcum
{
    public const string Klasor = @"D:\AkinOs\scratch\olcum\";
    // Build listesindeki ilk sahneyi (ya da açık sahneyi) EXE olarak derler
    public static string Derle() => Derle(BuildOptions.None);
    public static string Derle(BuildOptions secenek)
    {
        var sahne = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path;
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = File.Exists("Assets/Scenes/Yukleme.unity") && sahne == "Assets/Scenes/Orman.unity" ? new[] { "Assets/Scenes/Yukleme.unity", sahne } : new[] { sahne }, locationPathName = Klasor + "Olcum.exe",
            target = BuildTarget.StandaloneWindows64, options = secenek
        });
        return $"{r.summary.result} sure={r.summary.totalTime.TotalSeconds:F0}s boyut={r.summary.totalSize / 1048576}MB sahne={sahne}";
    }
    public static string OrmanDerle()
    {
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/TerrainDemoScene_URP/Scenes/TerrainDemoScene.unity");
        return Derle();
    }
    public static string SablonDerle()
    {
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Orman.unity");
        return Derle();
    }
    // Yarida kalan derlemeden sonra: onbellegi silip sifirdan derler
    public static string SablonTemizDerle()
    {
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Orman.unity");
        return Derle(BuildOptions.CleanBuildCache);
    }
    public static string Sahneler() => string.Join(" | ", AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath));
}
