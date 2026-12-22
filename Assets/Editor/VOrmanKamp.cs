using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class VOrman
{
    public static Vector2 KampNokta() { var a = File.ReadAllText(D + "kamp.txt").Trim().Split(' '); return new Vector2(float.Parse(a[0], CultureInfo.InvariantCulture), float.Parse(a[1], CultureInfo.InvariantCulture)); }
    const float KampCekirdek = 14f, KampDis = 26f;

    // Göl kenarında açık, düz, yeşil kamp çayırı
    public static void Kamp()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        try
        {
            var ts = MerkezAraziler(sc); var K = KampNokta();
            // çekirdekteki ortalama yükseklik
            float top = 0; int n = 0;
            for (float a = -KampCekirdek; a <= KampCekirdek; a += 2) for (float b = -KampCekirdek; b <= KampCekirdek; b += 2) if (a * a + b * b <= KampCekirdek * KampCekirdek) { top += ZeminY(ts, K + new Vector2(a, b)); n++; }
            float hedefY = top / n; sb.AppendLine($"kamp {K} hedef y={hedefY:F1}");
            var cimLayer = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/TerrainDemoScene_URP/Terrain/Layers/Grass_A.terrainlayer");
            var rnd = new System.Random(11);
            foreach (var t in ts)
            {
                var td = t.terrainData; var o = t.transform.position; var S = td.size;
                int hr = td.heightmapResolution; float hs = S.x / (hr - 1); var H = td.GetHeights(0, 0, hr, hr); int deg = 0;
                for (int z = 0; z < hr; z++) for (int x = 0; x < hr; x++)
                    {
                        float d = Vector2.Distance(new Vector2(o.x + x * hs, o.z + z * hs), K); if (d >= KampDis) continue;
                        float w = d <= KampCekirdek ? 1 : 1 - Mathf.SmoothStep(0, 1, (d - KampCekirdek) / (KampDis - KampCekirdek));
                        H[z, x] = Mathf.Lerp(H[z, x], (hedefY - o.y) / S.y, w * 0.9f); deg++;
                    }
                if (deg == 0) continue;
                td.SetHeights(0, 0, H);
                var katman = td.terrainLayers.ToList(); if (!katman.Contains(cimLayer)) { sb.AppendLine("Grass_A yok!"); continue; }
                int iG = katman.IndexOf(cimLayer); int ar = td.alphamapResolution; float as_ = S.x / ar; var A = td.GetAlphamaps(0, 0, ar, ar);
                for (int z = 0; z < ar; z++) for (int x = 0; x < ar; x++)
                    {
                        float d = Vector2.Distance(new Vector2(o.x + (x + .5f) * as_, o.z + (z + .5f) * as_), K); if (d >= KampDis) continue;
                        float w = (d <= 18 ? 0.9f : 0.9f * (1 - Mathf.SmoothStep(0, 1, (d - 18) / (KampDis - 18)))) * (0.85f + 0.15f * (float)rnd.NextDouble());
                        for (int c = 0; c < katman.Count; c++) A[z, x, c] *= (1 - w); A[z, x, iG] += w;
                    }
                td.SetAlphamaps(0, 0, A);
                int dr = td.detailResolution; float ds = S.x / dr;
                for (int l = 0; l < td.detailPrototypes.Length; l++)
                {
                    var pr = td.detailPrototypes[l]; string ad = pr.prototype ? pr.prototype.name : ""; bool cim = ad.StartsWith("Grass_");
                    var M = td.GetDetailLayer(0, 0, dr, dr, l); bool dg = false;
                    for (int z = 0; z < dr; z++) for (int x = 0; x < dr; x++)
                        {
                            float d = Vector2.Distance(new Vector2(o.x + (x + .5f) * ds, o.z + (z + .5f) * ds), K); if (d >= KampDis - 4) continue;
                            int yeni = cim ? (rnd.NextDouble() < 0.5 ? 1 : 0) : 0;
                            if (M[z, x] != yeni) { M[z, x] = yeni; dg = true; }
                        }
                    if (dg) td.SetDetailLayer(0, 0, l, M);
                }
                var ag = td.treeInstances.Where(ti => { var w = Vector3.Scale(ti.position, S) + o; return Vector2.Distance(new Vector2(w.x, w.z), K) > KampDis; }).ToArray();
                sb.AppendLine($"{t.name}: yukseklik {deg}, agac {td.treeInstanceCount}->{ag.Length}"); td.SetTreeInstances(ag, true);
                EditorUtility.SetDirty(td);
            }
            int ks = 0; foreach (var g in sc.GetRootGameObjects().Where(g => g.name == "Rocks")) foreach (Transform k in g.transform.Cast<Transform>().ToArray()) if (Vector2.Distance(new Vector2(k.position.x, k.position.z), K) < KampDis + 4) { Object.DestroyImmediate(k.gameObject); ks++; }
            sb.AppendLine($"kaya silinen {ks}");
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }

    // FPS: koridordan ve göl manzarasından uzak ağaç/çimenleri sil
    public static void Seyrelt()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        try
        {
            var ts = MerkezAraziler(sc); var r = Rota(); var K = KampNokta();
            float YolaMesafe(Vector2 q) { float m = 1e9f; for (int i = 0; i < r.Length; i += 2) m = Mathf.Min(m, (r[i] - q).sqrMagnitude); return Mathf.Sqrt(m); }
            foreach (var t in ts)
            {
                var td = t.terrainData; var o = t.transform.position; var S = td.size;
                var ag = td.treeInstances.Where(ti => { var w = Vector3.Scale(ti.position, S) + o; var q = new Vector2(w.x, w.z); return YolaMesafe(q) < 110 || Vector2.Distance(q, K) < 380; }).ToArray();
                int once = td.treeInstanceCount; td.SetTreeInstances(ag, true);
                int dr = td.detailResolution; float ds = S.x / dr; var uzak = new bool[dr, dr];
                for (int z = 0; z < dr; z += 1) for (int x = 0; x < dr; x += 1) { var q = new Vector2(o.x + (x + .5f) * ds, o.z + (z + .5f) * ds); uzak[z, x] = Vector2.Distance(q, K) > 70 && YolaMesafe(q) > 50; }
                long silinen = 0;
                for (int l = 0; l < td.detailPrototypes.Length; l++)
                {
                    var M = td.GetDetailLayer(0, 0, dr, dr, l); bool dg = false;
                    for (int z = 0; z < dr; z++) for (int x = 0; x < dr; x++) if (uzak[z, x] && M[z, x] != 0) { silinen += M[z, x]; M[z, x] = 0; dg = true; }
                    if (dg) td.SetDetailLayer(0, 0, l, M);
                }
                EditorUtility.SetDirty(td); sb.AppendLine($"{t.name}: agac {once}->{ag.Length}, cimen silinen {silinen}");
            }
            int ks = 0; foreach (var g in sc.GetRootGameObjects().Where(g => g.name == "Rocks")) foreach (Transform k in g.transform.Cast<Transform>().ToArray()) { var q = new Vector2(k.position.x, k.position.z); if (YolaMesafe(q) > 110 && Vector2.Distance(q, K) > 380) { Object.DestroyImmediate(k.gameObject); ks++; } }
            sb.AppendLine($"uzak kaya silinen {ks}");
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
