using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Kendi orman sahnemiz: demo sahnesinden türetilir, merkez 4 parça kopyalanır
public static partial class VOrman
{
    const string D = @"D:\AkinOs\scratch\kopru2\";
    const string Demo = "Assets/TerrainDemoScene_URP/Scenes/TerrainDemoScene.unity";

    public static void Listele()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); sb.AppendLine($"acik sahne {s.path} kirli={s.isDirty}"); }
        var sc = EditorSceneManager.OpenScene(Demo, OpenSceneMode.Additive);
        try
        {
            foreach (var g in sc.GetRootGameObjects())
            {
                sb.AppendLine($"KOK {g.name} aktif={g.activeSelf} prefab={PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g)} cocuk={g.transform.childCount}");
                foreach (Transform c in g.transform) sb.AppendLine($"   {c.name} aktif={c.gameObject.activeSelf} bil=[{string.Join(",", c.GetComponents<Component>().Select(k => k ? k.GetType().Name : "null"))}]");
            }
            foreach (var t in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Terrain>(true)).Take(1))
            {
                var td = t.terrainData;
                sb.AppendLine("agac turleri: " + string.Join(", ", td.treePrototypes.Select(p => p.prefab ? p.prefab.name : "-")));
                sb.AppendLine("katmanlar: " + string.Join(", ", td.terrainLayers.Select(l => l ? l.name : "-")));
            }
            foreach (var t in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Terrain>(true)).Where(t => t.name.StartsWith("Terrain_1_2")))
            {
                var td = t.terrainData;
                sb.AppendLine($"{t.name} veri={AssetDatabase.GetAssetPath(td)} agac=[{string.Join(", ", td.treePrototypes.Select(p => p.prefab ? p.prefab.name : "-"))}] detay=[{string.Join(", ", td.detailPrototypes.Select(p => p.prototype ? p.prototype.name : p.prototypeTexture ? p.prototypeTexture.name : "-"))}] katman=[{string.Join(", ", td.terrainLayers.Select(l => l ? l.name : "-"))}] mat={(t.materialTemplate ? t.materialTemplate.name : "-")} instanced={t.drawInstanced}");
            }
        }
        finally { EditorSceneManager.CloseScene(sc, true); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
