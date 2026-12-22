using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Yükleme sahnesini kurar ve build listesini [Yukleme, Orman] yapar.
public static class VYukleme
{
    const string Yol = "Assets/Scenes/Yukleme.unity", Orman = "Assets/Scenes/Orman.unity";
    public static string Kur()
    {
        EditorSceneManager.SaveOpenScenes();
        var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var y = new GameObject("Yukleme").AddComponent<Yukleme>(); y.logo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Orman/Logo/Logo.png");
        EditorSceneManager.SaveScene(sc, Yol);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Yol, true), new EditorBuildSettingsScene(Orman, true) };
        EditorSceneManager.OpenScene(Orman);
        return "kuruldu " + string.Join(" | ", EditorBuildSettings.scenes.Select(s => s.path));
    }
}
