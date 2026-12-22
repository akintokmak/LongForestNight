using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Demo arazisinin kuşbakışı haritası: yükseklik + gölge + su + ağaç yoğunluğu
public static class VHarita
{
    const string D = @"D:\AkinOs\scratch\kopru2\";
    const string Sahne = "Assets/TerrainDemoScene_URP/Scenes/TerrainDemoScene.unity";

    public static void Ciz()
    {
        var sb = new StringBuilder();
        var sc = EditorSceneManager.OpenScene(Sahne, OpenSceneMode.Additive);
        try
        {
            var kok = sc.GetRootGameObjects();
            var ter = kok.SelectMany(g => g.GetComponentsInChildren<Terrain>(true)).ToArray();
            var b = new Bounds();
            for (int i = 0; i < ter.Length; i++)
            {
                var t = ter[i]; var td = t.terrainData;
                var tb = new Bounds(t.transform.position + td.size / 2, td.size);
                if (i == 0) b = tb; else b.Encapsulate(tb);
                sb.AppendLine($"arazi {t.name} poz={t.transform.position} boyut={td.size} hm={td.heightmapResolution} agac={td.treeInstanceCount} detay={td.detailResolution} aktif={t.gameObject.activeInHierarchy} cimenYog={t.detailObjectDensity} cimenMes={t.detailObjectDistance} agacMes={t.treeDistance}");
            }
            sb.AppendLine($"toplam sinir min={b.min} max={b.max}");
            float su = float.NaN;
            foreach (var r in kok.SelectMany(g => g.GetComponentsInChildren<Renderer>(true)).Where(r => r.name.ToLower().Contains("water") || r.name.ToLower().Contains("lake") || r.name.ToLower().Contains("river")))
            {
                sb.AppendLine($"su {r.name} sinir min={r.bounds.min} max={r.bounds.max} mat={(r.sharedMaterial ? r.sharedMaterial.shader.name : "-")}");
                if (float.IsNaN(su) || r.bounds.center.y > su) su = r.bounds.center.y;
            }
            var kam = kok.SelectMany(g => g.GetComponentsInChildren<Camera>(true)).FirstOrDefault();
            if (kam) sb.AppendLine($"kamera {kam.name} poz={kam.transform.position} yon={kam.transform.forward}");

            int W = 1024; float mpp = b.size.x / W; int H = Mathf.RoundToInt(b.size.z / mpp);
            var hy = new float[W * H]; float mn = float.MaxValue, mx = float.MinValue;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var p = new Vector3(b.min.x + (x + .5f) * mpp, 0, b.min.z + (y + .5f) * mpp);
                    var t = ter.FirstOrDefault(q => { var o = q.transform.position; var s = q.terrainData.size; return p.x >= o.x && p.x < o.x + s.x && p.z >= o.z && p.z < o.z + s.z; });
                    float h = t ? t.SampleHeight(p) + t.transform.position.y : float.NaN;
                    hy[y * W + x] = h; if (!float.IsNaN(h)) { mn = Mathf.Min(mn, h); mx = Mathf.Max(mx, h); }
                }
            var yog = new float[W * H];
            foreach (var t in ter)
            {
                var td = t.terrainData; var o = t.transform.position;
                foreach (var ti in td.treeInstances)
                {
                    var w = Vector3.Scale(ti.position, td.size) + o;
                    int x = (int)((w.x - b.min.x) / mpp), y = (int)((w.z - b.min.z) / mpp);
                    if (x >= 0 && y >= 0 && x < W && y < H) yog[y * W + x] += 1;
                }
            }
            sb.AppendLine($"yukseklik min={mn:F1} max={mx:F1} su={su:F1} m_piksel={mpp:F2} W={W} H={H}");
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            var px = new Color[W * H];
            var isik = new Vector3(-1, 1.4f, 1).normalized;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x; float h = hy[i];
                    if (float.IsNaN(h)) { px[i] = Color.black; continue; }
                    float hx = hy[y * W + Mathf.Min(x + 1, W - 1)] - hy[y * W + Mathf.Max(x - 1, 0)];
                    float hz = hy[Mathf.Min(y + 1, H - 1) * W + x] - hy[Mathf.Max(y - 1, 0) * W + x];
                    var n = new Vector3(-hx, 2 * mpp, -hz).normalized;
                    float g = Mathf.Clamp01(Vector3.Dot(n, isik)) * .75f + .25f;
                    float e = (h - mn) / Mathf.Max(1, mx - mn);
                    Color c = Color.Lerp(new Color(.78f, .74f, .55f), new Color(.55f, .5f, .45f), e);
                    if (e > .75f) c = Color.Lerp(c, Color.white, (e - .75f) * 2);
                    float d = 0; for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) { int xx = x + dx, yy = y + dy; if (xx >= 0 && yy >= 0 && xx < W && yy < H) d += yog[yy * W + xx]; }
                    c = Color.Lerp(c, new Color(.12f, .35f, .15f), Mathf.Clamp01(d / 12f));
                    c *= g;
                    if (!float.IsNaN(su) && h < su) c = Color.Lerp(new Color(.15f, .35f, .6f), c, .25f);
                    if (x % Mathf.RoundToInt(250 / mpp) == 0 || y % Mathf.RoundToInt(250 / mpp) == 0) c = Color.Lerp(c, Color.black, .35f);
                    px[i] = c;
                }
            tex.SetPixels(px); tex.Apply();
            File.WriteAllBytes(D + "harita.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            // ham yükseklik (rota hesabı için)
            using (var bw = new BinaryWriter(File.Create(D + "harita_yukseklik.bin"))) { bw.Write(W); bw.Write(H); bw.Write(b.min.x); bw.Write(b.min.z); bw.Write(mpp); foreach (var v in hy) bw.Write(v); foreach (var v in yog) bw.Write(v); }
        }
        finally
        {
            EditorSceneManager.CloseScene(sc, true);
            File.WriteAllText(D + "harita.txt", sb.ToString());
        }
    }
}
