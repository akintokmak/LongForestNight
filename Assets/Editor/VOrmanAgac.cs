using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class VOrman
{
    // Koridor boyunca sık ağaç: yoldan 6.5-48 m, yola yakın daha sık
    public static void Agac()
    {
        var sb = new StringBuilder(); var sc = AcOrman();
        try
        {
            var ts = MerkezAraziler(sc); var r = Rota(); var KK = KampNokta();
            string kl = "Assets/TerrainDemoScene_URP/Prefabs/Trees/";
            var turler = new[] { "Pine_A", "Pine_B", "Pine_C", "Pine_D", "Conifer" }
                .Select(n => AssetDatabase.FindAssets(n + " t:GameObject", new[] { kl }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == n))
                .Where(p => p != null).Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();
            sb.AppendLine("turler: " + string.Join(", ", turler.Select(g => g.name + "(" + AssetDatabase.GetAssetPath(g) + ")")));
            var agirlik = new[] { 3f, 3f, 2f, 2f, 1.5f };
            var rnd = new System.Random(43);
            var izgara = new HashSet<long>(); const float Ara = 3.0f;
            long Hucre(float x, float z) => ((long)Mathf.FloorToInt(x / Ara) << 32) ^ (uint)Mathf.FloorToInt(z / Ara);
            bool Bos(float x, float z) { int cx = Mathf.FloorToInt(x / Ara), cz = Mathf.FloorToInt(z / Ara); for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) if (izgara.Contains(((long)(cx + a) << 32) ^ (uint)(cz + b))) return false; return true; }
            // mevcut ağaçları da ızgaraya koy
            foreach (var t in ts) foreach (var ti in t.terrainData.treeInstances) { var w = Vector3.Scale(ti.position, t.terrainData.size) + t.transform.position; izgara.Add(Hucre(w.x, w.z)); }
            var yeni = ts.ToDictionary(t => t, t => new List<TreeInstance>());
            var protoIndeks = new Dictionary<Terrain, int[]>();
            foreach (var t in ts)
            {
                var td = t.terrainData; var pr = td.treePrototypes.ToList();
                var idx = turler.Select(g => { int i = pr.FindIndex(p => p.prefab == g); if (i < 0) { pr.Add(new TreePrototype { prefab = g }); i = pr.Count - 1; } return i; }).ToArray();
                td.treePrototypes = pr.ToArray(); protoIndeks[t] = idx;
            }
            int deneme = 0, kondu = 0, red = 0;
            for (int i = 0; i < r.Length; i += 1)
            {
                var p = r[i]; var yon = (r[Mathf.Min(i + 1, r.Length - 1)] - r[Mathf.Max(i - 1, 0)]).normalized; var dik = new Vector2(-yon.y, yon.x);
                for (int k = 0; k < 14; k++)
                {
                    deneme++;
                    float taraf = rnd.NextDouble() < .5 ? -1 : 1;
                    float u = (float)rnd.NextDouble(); float d = 6.5f + 41.5f * u * u; // yola yakın daha sık
                    var q = p + dik * taraf * d + yon * (float)(rnd.NextDouble() * 2 - 1);
                    // en yakın yol noktası 6.5 m'den yakınsa reddet (virajlar)
                    bool yakin = false; for (int j = Mathf.Max(0, i - 40); j < Mathf.Min(r.Length, i + 40); j++) if ((r[j] - q).sqrMagnitude < 6.5f * 6.5f) { yakin = true; break; }
                    if (yakin || !Bos(q.x, q.y) || Vector2.Distance(q, KK) < KampDis + 2) { red++; continue; }
                    var t = AraziBul(ts, q.x, q.y); if (!t) { red++; continue; }
                    var td = t.terrainData; var o = t.transform.position;
                    float nx = (q.x - o.x) / td.size.x, nz = (q.y - o.z) / td.size.z;
                    float h = td.GetInterpolatedHeight(nx, nz) + o.y;
                    if (h < -37.5f || td.GetSteepness(nx, nz) > 33) { red++; continue; }
                    float ws = (float)rnd.NextDouble() * agirlik.Sum(); int tur = 0; while (ws > agirlik[tur]) { ws -= agirlik[tur]; tur++; }
                    float s = 0.85f + (float)rnd.NextDouble() * 0.5f;
                    yeni[t].Add(new TreeInstance { position = new Vector3(nx, 0, nz), prototypeIndex = protoIndeks[t][tur], widthScale = s, heightScale = s * (0.9f + (float)rnd.NextDouble() * 0.2f), rotation = (float)(rnd.NextDouble() * Mathf.PI * 2), color = Color.Lerp(Color.white, new Color(.8f, .85f, .75f), (float)rnd.NextDouble()), lightmapColor = Color.white });
                    izgara.Add(Hucre(q.x, q.y)); kondu++;
                }
            }
            // çamur çevresi: 9-38 m halkada çok sık
            int halka = 0;
            for (int k = 0; k < 4000; k++)
            {
                float a = (float)(rnd.NextDouble() * Mathf.PI * 2), rr = Mathf.Lerp(9, 38, Mathf.Sqrt((float)rnd.NextDouble()));
                var q = CamurNokta + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                if (r.Any(p => (p - q).sqrMagnitude < 6.5f * 6.5f) || !Bos(q.x, q.y)) continue;
                var t = AraziBul(ts, q.x, q.y); if (!t) continue;
                var td = t.terrainData; var o = t.transform.position; float nx = (q.x - o.x) / td.size.x, nz = (q.y - o.z) / td.size.z;
                if (td.GetSteepness(nx, nz) > 35) continue;
                int tur = rnd.Next(turler.Length); float s = 0.9f + (float)rnd.NextDouble() * 0.6f;
                yeni[t].Add(new TreeInstance { position = new Vector3(nx, 0, nz), prototypeIndex = protoIndeks[t][tur], widthScale = s, heightScale = s, rotation = (float)(rnd.NextDouble() * Mathf.PI * 2), color = Color.Lerp(Color.white, new Color(.75f, .8f, .7f), (float)rnd.NextDouble()), lightmapColor = Color.white });
                izgara.Add(Hucre(q.x, q.y)); halka++;
            }
            sb.AppendLine($"camur halkasi: +{halka}");
            foreach (var t in ts)
            {
                var td = t.terrainData; var tum = td.treeInstances.Concat(yeni[t]).ToArray();
                td.SetTreeInstances(tum, true); EditorUtility.SetDirty(td);
                sb.AppendLine($"{t.name}: +{yeni[t].Count} agac, toplam {tum.Length}");
            }
            sb.AppendLine($"deneme {deneme}, kondu {kondu}, red {red}");
            AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(sc);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
