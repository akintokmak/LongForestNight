using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class VOrman
{
    public static readonly Vector2 CamurNokta = new Vector2(28.5f, -37.4f);
    const float YolYari = 3.2f, Omuz = 11f;

    static Scene AcOrman()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s.path == Hedef && s.isLoaded) return s; }
        return EditorSceneManager.OpenScene(Hedef, OpenSceneMode.Additive);
    }
    static Terrain[] MerkezAraziler(Scene sc) => sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Terrain>()).Where(t => Merkez.Contains(t.name)).ToArray();
    static Terrain AraziBul(Terrain[] ts, float x, float z) => ts.FirstOrDefault(t => { var o = t.transform.position; var s = t.terrainData.size; return x >= o.x && x < o.x + s.x && z >= o.z && z < o.z + s.z; });
    public static Vector2[] Rota() => File.ReadAllLines(D + "rota.txt").Select(l => { var a = l.Split(' '); return new Vector2(float.Parse(a[0], CultureInfo.InvariantCulture), float.Parse(a[1], CultureInfo.InvariantCulture)); }).ToArray();

    static float[] Yumusat(float[] v, int sig)
    {
        var o = new float[v.Length];
        for (int i = 0; i < v.Length; i++) { float t = 0, w = 0; for (int k = -3 * sig; k <= 3 * sig; k++) { int j = Mathf.Clamp(i + k, 0, v.Length - 1); float g = Mathf.Exp(-k * k / (2f * sig * sig)); t += v[j] * g; w += g; } o[i] = t / w; }
        return o;
    }

    // Yolun her noktasının hedef yüksekliği (yumuşatılmış, çamurda çukur)
    public static float[] YolYukseklik(Terrain[] ts, Vector2[] r, out int camurI)
    {
        var h = r.Select(p => { var t = AraziBul(ts, p.x, p.y); return t ? t.SampleHeight(new Vector3(p.x, 0, p.y)) + t.transform.position.y : 0; }).ToArray();
        var y = Yumusat(h, 12);
        camurI = 0; float en = 1e9f; for (int i = 0; i < r.Length; i++) { float d = (r[i] - CamurNokta).sqrMagnitude; if (d < en) { en = d; camurI = i; } }
        for (int i = 0; i < r.Length; i++) { float m = Mathf.Abs(i - camurI) * 2f; if (m < 16) y[i] -= 0.8f * (0.5f + 0.5f * Mathf.Cos(Mathf.PI * m / 16f)); }
        return y;
    }

    public static void Yol()
    {
        var sb = new StringBuilder(); var sc = AcOrman();
        try
        {
            var ts = MerkezAraziler(sc); var r = Rota(); var yy = YolYukseklik(ts, r, out int ci);
            sb.AppendLine($"rota {r.Length} nokta, camur indeks {ci} ({r[ci]}) y={yy[ci]:F1}");
            var toprak = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/TerrainDemoScene_URP/Terrain/Layers/Grass_Soil_A.terrainlayer");
            var cakil = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/TerrainDemoScene_URP/Terrain/Layers/Pebbles_B.terrainlayer");
            var camur = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/Orman/Camur_Islak.terrainlayer"); var islak = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/Orman/Camur_Islak.terrainlayer");
            foreach (var t in ts)
            {
                var td = t.terrainData; var o = t.transform.position; var S = td.size;
                Undo.RegisterCompleteObjectUndo(td, "yol");
                // --- yükseklik ---
                int hr = td.heightmapResolution; float hs = S.x / (hr - 1);
                var H = td.GetHeights(0, 0, hr, hr);
                var dist = new float[hr, hr]; var hedef = new float[hr, hr];
                for (int a = 0; a < hr; a++) for (int b = 0; b < hr; b++) dist[a, b] = 1e9f;
                for (int i = 0; i < r.Length; i++)
                {
                    var p = r[i]; int cx = Mathf.RoundToInt((p.x - o.x) / hs), cz = Mathf.RoundToInt((p.y - o.z) / hs), R = Mathf.CeilToInt(Omuz / hs) + 1;
                    if (cx < -R || cz < -R || cx > hr + R || cz > hr + R) continue;
                    for (int z = Mathf.Max(0, cz - R); z <= Mathf.Min(hr - 1, cz + R); z++)
                        for (int x = Mathf.Max(0, cx - R); x <= Mathf.Min(hr - 1, cx + R); x++)
                        {
                            float wx = o.x + x * hs, wz = o.z + z * hs; float d = Mathf.Sqrt((wx - p.x) * (wx - p.x) + (wz - p.y) * (wz - p.y));
                            if (d < dist[z, x]) { dist[z, x] = d; hedef[z, x] = yy[i]; }
                        }
                }
                int deg = 0;
                for (int z = 0; z < hr; z++) for (int x = 0; x < hr; x++)
                    {
                        float d = dist[z, x]; if (d >= Omuz) continue;
                        float w = d <= YolYari + 0.8f ? 1 : 1 - Mathf.SmoothStep(0, 1, (d - YolYari - 0.8f) / (Omuz - YolYari - 0.8f));
                        float hn = (hedef[z, x] - o.y) / S.y; H[z, x] = Mathf.Lerp(H[z, x], hn, w); deg++;
                    }
                td.SetHeights(0, 0, H);
                // --- doku ---
                var katman = td.terrainLayers.ToList(); int eski = katman.Count;
                foreach (var k in new[] { toprak, cakil, camur, islak }) if (!katman.Contains(k)) katman.Add(k);
                int ar = td.alphamapResolution; var A0 = td.GetAlphamaps(0, 0, ar, ar);
                td.terrainLayers = katman.ToArray();
                var A = new float[ar, ar, katman.Count];
                for (int a = 0; a < ar; a++) for (int b = 0; b < ar; b++) for (int c = 0; c < eski; c++) A[a, b, c] = A0[a, b, c];
                int iT = katman.IndexOf(toprak), iC = katman.IndexOf(cakil), iM = katman.IndexOf(camur), iI = katman.IndexOf(islak);
                float as_ = S.x / ar; var dA = new float[ar, ar]; var camA = new float[ar, ar];
                for (int a = 0; a < ar; a++) for (int b = 0; b < ar; b++) dA[a, b] = 1e9f;
                for (int i = 0; i < r.Length; i++)
                {
                    var p = r[i]; int cx = Mathf.FloorToInt((p.x - o.x) / as_), cz = Mathf.FloorToInt((p.y - o.z) / as_), R = Mathf.CeilToInt(10 / as_) + 1;
                    if (cx < -R || cz < -R || cx > ar + R || cz > ar + R) continue;
                    float m = Mathf.Abs(i - ci) * 2f; float cm = m < 20 ? Mathf.Clamp01(1.3f - 1.3f * m / 20f) : 0;
                    for (int z = Mathf.Max(0, cz - R); z <= Mathf.Min(ar - 1, cz + R); z++)
                        for (int x = Mathf.Max(0, cx - R); x <= Mathf.Min(ar - 1, cx + R); x++)
                        {
                            float wx = o.x + (x + .5f) * as_, wz = o.z + (z + .5f) * as_; float d = Mathf.Sqrt((wx - p.x) * (wx - p.x) + (wz - p.y) * (wz - p.y));
                            if (d < dA[z, x]) dA[z, x] = d;
                            if (d < 9.5f) camA[z, x] = Mathf.Max(camA[z, x], cm * (1 - Mathf.SmoothStep(0, 1, (d - 4.5f) / 5f + (float)((x * 73 + z * 31) % 17) / 60f)));
                        }
                }
                var rnd = new System.Random(7);
                for (int z = 0; z < ar; z++) for (int x = 0; x < ar; x++)
                    {
                        float d = dA[z, x]; if (d >= 6.5f && camA[z, x] <= 0) continue;
                        float iz = (float)rnd.NextDouble() * 0.15f;
                        float wt = d >= 6.5f ? 0 : d <= YolYari - 0.6f ? 1 : 1 - Mathf.SmoothStep(0, 1, (d - YolYari + 0.6f) / 1.6f + iz);
                        float wc = d < 6.5f ? Mathf.Clamp01(1 - Mathf.Abs(d - YolYari) / 2.2f) * 0.5f : 0;
                        float wm = camA[z, x];
                        float top = 0; for (int c = 0; c < katman.Count; c++) top += A[z, x, c];
                        float yeni = Mathf.Clamp01(wt * (1 - wm) + wc * (1 - wm) + wm);
                        for (int c = 0; c < katman.Count; c++) A[z, x, c] *= (1 - yeni);
                        float tt = wt * (1 - wm), cc = wc * (1 - wm), mm = wm, sum = tt + cc + mm;
                        if (sum > 0) { float izli = d < 3.6f ? 1 : 1 - Mathf.SmoothStep(0, 1, (d - 3.6f) / 2.8f); A[z, x, iT] += yeni * tt / sum; A[z, x, iC] += yeni * cc / sum; A[z, x, iM] += yeni * mm / sum * izli; A[z, x, iI] += yeni * mm / sum * (1 - izli); }
                    }
                td.SetAlphamaps(0, 0, A);
                // --- çimen/çalı: yol üstünden kaldır ---
                int dr = td.detailResolution; float ds = S.x / dr; int temiz = 0;
                for (int l = 0; l < td.detailPrototypes.Length; l++)
                {
                    var M = td.GetDetailLayer(0, 0, dr, dr, l);
                    for (int z = 0; z < dr; z++) for (int x = 0; x < dr; x++)
                        {
                            if (M[z, x] == 0) continue;
                            float wx = o.x + (x + .5f) * ds, wz = o.z + (z + .5f) * ds;
                            int a = Mathf.Clamp(Mathf.FloorToInt((wz - o.z) / as_), 0, ar - 1), b = Mathf.Clamp(Mathf.FloorToInt((wx - o.x) / as_), 0, ar - 1);
                            if (dA[a, b] < YolYari + 1.2f) { M[z, x] = 0; temiz++; }
                        }
                    td.SetDetailLayer(0, 0, l, M);
                }
                // --- yol üstündeki ağaç/kayaları kaldır ---
                var agac = td.treeInstances.ToList(); int once = agac.Count;
                agac.RemoveAll(ti => { var w = Vector3.Scale(ti.position, S) + o; return r.Any(p => (new Vector2(w.x, w.z) - p).sqrMagnitude < 6.5f * 6.5f); });
                td.SetTreeInstances(agac.ToArray(), true);
                EditorUtility.SetDirty(td);
                sb.AppendLine($"{t.name}: yukseklik {deg} nokta, katman {eski}->{katman.Count}, cimen silinen {temiz}, agac {once}->{agac.Count}");
            }
            // yoldaki kayalar
            int ks = 0; foreach (var g in sc.GetRootGameObjects().Where(g => g.name == "Rocks")) foreach (Transform k in g.transform.Cast<Transform>().ToArray()) { var p = new Vector2(k.position.x, k.position.z); if (r.Any(q => (q - p).sqrMagnitude < 9 * 9)) { Object.DestroyImmediate(k.gameObject); ks++; } }
            sb.AppendLine($"yoldan kaldirilan kaya: {ks}");
            AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(sc);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
