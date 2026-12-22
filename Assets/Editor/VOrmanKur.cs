using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class VOrman
{
    const string Hedef = "Assets/Scenes/Orman.unity";
    static readonly string[] Merkez = { "Terrain_1_1", "Terrain_1_2", "Terrain_2_1", "Terrain_2_2" };

    // Demo sahnesinin kopyası: gereksizler silinir, merkez 4 parça kendi verimize kopyalanır, dışı vekil (düşük çözünürlük)
    public static void Kur()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s.path == Hedef) EditorSceneManager.CloseScene(s, true); }
        if (File.Exists(Hedef)) { AssetDatabase.DeleteAsset("Assets/Scenes/Orman_bos.unity"); sb.AppendLine("eski bos sahne tasindi: " + AssetDatabase.MoveAsset(Hedef, "Assets/Scenes/Orman_bos.unity")); }
        if (!AssetDatabase.CopyAsset(Demo, Hedef)) { sb.AppendLine("KOPYA HATA"); File.WriteAllText(D + "orman.txt", sb.ToString()); return; }
        if (!AssetDatabase.IsValidFolder("Assets/Orman")) AssetDatabase.CreateFolder("Assets", "Orman");
        if (!AssetDatabase.IsValidFolder("Assets/Orman/Arazi")) AssetDatabase.CreateFolder("Assets/Orman", "Arazi");
        var sc = EditorSceneManager.OpenScene(Hedef, OpenSceneMode.Additive);
        try
        {
            var sil = new[] { "Bookmarks", "VirtualCameras", "Timelines", "UI", "EventSystem", "HDRP Compositor", "------------", "Pine_A" };
            foreach (var g in sc.GetRootGameObjects()) if (sil.Contains(g.name)) { sb.AppendLine("silindi " + g.name); Object.DestroyImmediate(g); }
            var kok = sc.GetRootGameObjects().First(g => g.name == "Terrain");
            var yuksek = kok.transform.Find("TerrainHigh"); var vekil = kok.transform.Find("TerrainProxy");
            vekil.gameObject.SetActive(true);
            foreach (var t in yuksek.GetComponentsInChildren<Terrain>(true))
            {
                string k = t.name.Substring(0, 11);
                if (Merkez.Contains(k))
                {
                    string dst = $"Assets/Orman/Arazi/{k}.asset";
                    if (!File.Exists(dst)) AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(t.terrainData), dst);
                    var nd = AssetDatabase.LoadAssetAtPath<TerrainData>(dst);
                    t.terrainData = nd; var col = t.GetComponent<TerrainCollider>(); if (col) col.terrainData = nd;
                    t.name = k; t.gameObject.SetActive(true);
                    sb.AppendLine($"merkez {k} -> {dst}");
                }
                else t.gameObject.SetActive(false);
            }
            foreach (var p in vekil.GetComponentsInChildren<Terrain>(true))
            {
                string k = p.name.Substring(0, 11);
                bool ac = !Merkez.Contains(k);
                p.gameObject.SetActive(ac);
                if (ac) { p.drawTreesAndFoliage = false; p.name = k + "_vekil"; }
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Hedef, true) };
            EditorSceneManager.SaveScene(sc);
            sb.AppendLine("kok: " + string.Join(", ", sc.GetRootGameObjects().Select(g => g.name)));
            sb.AppendLine($"aktif arazi: {sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Terrain>()).Count()}");
        }
        finally { EditorSceneManager.CloseScene(sc, true); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
