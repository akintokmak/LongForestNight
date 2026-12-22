using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class VOrman
{
    static string DemoVeri(string ad) => AssetDatabase.FindAssets(ad + "_ t:TerrainData", new[] { "Assets/TerrainDemoScene_URP/Terrain/Data" }).Select(AssetDatabase.GUIDToAssetPath).First(p => !p.EndsWith(" 1.asset"));
    static void VeriKopyala(TerrainData k, TerrainData td)
    {
        int hr = k.heightmapResolution; td.SetHeights(0, 0, k.GetHeights(0, 0, hr, hr));
        td.terrainLayers = k.terrainLayers; int ar = k.alphamapResolution; td.SetAlphamaps(0, 0, k.GetAlphamaps(0, 0, ar, ar));
        td.detailPrototypes = k.detailPrototypes; int dr = k.detailResolution;
        for (int l = 0; l < k.detailPrototypes.Length; l++) td.SetDetailLayer(0, 0, l, k.GetDetailLayer(0, 0, dr, dr, l));
        td.treePrototypes = k.treePrototypes; td.SetTreeInstances(k.treeInstances, true);
        EditorUtility.SetDirty(td);
    }

    // Merkez 4 parçamızı demodaki orijinal veriye döndürür (yön: demo -> bizim; demo dosyalarına yazmaz)
    public static void Sifirla()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        try
        {
            foreach (var t in MerkezAraziler(sc))
            {
                var yol = AssetDatabase.GetAssetPath(t.terrainData);
                if (!yol.StartsWith("Assets/Orman/")) { sb.AppendLine($"DUR: {t.name} bizim kopyayi kullanmiyor ({yol})"); return; }
                var k = AssetDatabase.LoadAssetAtPath<TerrainData>(DemoVeri(t.name));
                VeriKopyala(k, t.terrainData);
                sb.AppendLine($"{t.name} <- demo, agac={t.terrainData.treeInstanceCount}");
            }
            foreach (var g in sc.GetRootGameObjects().Where(g => g.name == "CamurAlani")) Object.DestroyImmediate(g);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
