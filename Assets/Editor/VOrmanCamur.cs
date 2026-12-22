using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class VOrman
{
    const string Tas = "Assets/Pizza&Games/Realistic Rocks/";

    // Taş paketinin 8K dokularını 2K'ya indir
    public static void TasDoku()
    {
        int n = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var p in AssetDatabase.FindAssets("t:Texture2D", new[] { Tas + "Textures" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(p);
                int hedef = p.Contains("Metallic") ? 256 : 2048;
                if (ti.maxTextureSize != hedef) { ti.maxTextureSize = hedef; ti.SaveAndReimport(); n++; }
            }
        }
        finally { AssetDatabase.StopAssetEditing(); File.WriteAllText(D + "orman.txt", $"dokular: {n} degisti"); }
    }

    static float ZeminY(Terrain[] ts, Vector2 p) { var t = AraziBul(ts, p.x, p.y); return t ? t.SampleHeight(new Vector3(p.x, 0, p.y)) + t.transform.position.y : 0; }

    // Çamur alanı: vinç ağacı, taş öbeği, yosunlu kayalar, eğreltiotu, görünmez sınır
    public static void Camur()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        try
        {
            var ts = MerkezAraziler(sc); var r = Rota(); var yy = YolYukseklik(ts, r, out int ci);
            var c = r[ci]; var f = (r[Mathf.Min(ci + 3, r.Length - 1)] - r[Mathf.Max(ci - 3, 0)]).normalized; var sag = new Vector2(f.y, -f.x);
            foreach (var g in sc.GetRootGameObjects().Where(g => g.name == "CamurAlani")) Object.DestroyImmediate(g);
            var kok = new GameObject("CamurAlani"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(kok, sc);
            kok.transform.position = new Vector3(c.x, yy[ci], c.y); kok.transform.rotation = Quaternion.LookRotation(new Vector3(f.x, 0, f.y));
            var rnd = new System.Random(5);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            GameObject Koy(GameObject pf, Vector2 p, float olcek, float gom, Transform ebeveyn, string ad = null)
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, sc); g.transform.SetParent(ebeveyn, true);
                g.transform.position = new Vector3(p.x, ZeminY(ts, p) - gom, p.y);
                g.transform.rotation = Quaternion.Euler(R(-6, 6), R(0, 360), R(-6, 6)); g.transform.localScale = Vector3.one * olcek;
                if (ad != null) g.name = ad; return g;
            }
            // vinç ağacı: önde sağda, kalın
            var cam = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TerrainDemoScene_URP/Prefabs/Trees/Pines/Pine_C/Pine_C.prefab");
            var vincP = c + f * 19 + sag * 8.5f;
            var vinc = Koy(cam, vincP, 1.7f, 0.2f, kok.transform, "VincAgaci"); vinc.transform.rotation = Quaternion.Euler(0, R(0, 360), 0);
            // taş öbeği: arkada solda
            var tasKok = new GameObject("TasObegi").transform; tasKok.SetParent(kok.transform, false);
            var obek = c - f * 15 - sag * 10;
            var taslar = AssetDatabase.FindAssets("t:Prefab", new[] { Tas + "Prefabs" }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();
            foreach (var t in taslar) { var mf = t.GetComponentInChildren<MeshFilter>(); var b = mf ? mf.sharedMesh.bounds.size : Vector3.zero; sb.AppendLine($"tas {t.name} boyut={b} yassilik={(b.y / Mathf.Max(b.x, b.z)):F2}"); }
            var yassi = taslar.Where(t => !t.name.Contains("Moss")).OrderBy(t => { var b = t.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size; return b.y / Mathf.Max(b.x, b.z); }).First();
            for (int i = 0; i < 14; i++)
            {
                var pf = taslar[rnd.Next(taslar.Length)];
                var p = obek + new Vector2(R(-3.5f, 3.5f), R(-3, 3));
                Koy(pf, p, R(0.12f, 0.38f), R(0.02f, 0.08f), tasKok);
            }
            var tasinan = Koy(yassi, obek + f * 4.2f + sag * 1.5f, 0.12f, 0.0f, tasKok, "TasinacakTas");
            sb.AppendLine($"yassi tas: {yassi.name}");
            // yosunlu büyük kayalar halkada
            var kayaKok = new GameObject("Kayalar").transform; kayaKok.SetParent(kok.transform, false);
            var kayalar = new[] { "Rock_Overgrown_A", "Rock_Overgrown_B", "Rock_Overgrown_C", "Rock_Overgrown_D" }.Select(n => AssetDatabase.FindAssets(n + " t:Prefab", new[] { "Assets/TerrainDemoScene_URP/Prefabs/Rocks" }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault()).Where(p => p != null).Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();
            int kk = 0;
            for (int i = 0; i < 40 && kk < 7; i++)
            {
                float a = R(0, Mathf.PI * 2), rr = R(13, 28); var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                if (r.Any(q => (q - p).sqrMagnitude < 8 * 8) || (p - obek).sqrMagnitude < 25 || (p - vincP).sqrMagnitude < 16) continue;
                Koy(kayalar[rnd.Next(kayalar.Length)], p, R(0.35f, 0.7f), 0.3f, kayaKok); kk++;
            }
            // devrilmiş kütükler
            var kutuk = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Orman/Kutuk/Kutuk.gltf");
            if (kutuk)
            {
                var kb = new Bounds(); bool ilk = true; foreach (var mr in kutuk.GetComponentsInChildren<MeshRenderer>()) { var mb = mr.GetComponent<MeshFilter>().sharedMesh.bounds; if (ilk) { kb = mb; ilk = false; } else kb.Encapsulate(mb); }
                sb.AppendLine($"kutuk boyut {kb.size}");
                var kkok = new GameObject("Kutukler").transform; kkok.SetParent(kok.transform, false);
                foreach (var (p, aci, ol) in new[] { (c - f * 9 + sag * 8.5f, 70f, 1.1f), (c + f * 12 - sag * 9, -20f, 1.3f), (obek - sag * 3.5f + f * 1f, 15f, 0.9f), (c + f * 26 + sag * 10, 40f, 1.2f) })
                {
                    if (r.Any(q => (q - p).sqrMagnitude < 6 * 6)) continue;
                    var g = (GameObject)PrefabUtility.InstantiatePrefab(kutuk, sc); g.transform.SetParent(kkok, true);
                    g.transform.position = new Vector3(p.x, ZeminY(ts, p) - 0.15f, p.y);
                    g.transform.rotation = Quaternion.LookRotation(new Vector3(f.x, 0, f.y)) * Quaternion.Euler(0, aci, 0); g.transform.localScale = Vector3.one;
                    var wb = new Bounds(); bool i0 = true; foreach (var mr in g.GetComponentsInChildren<Renderer>()) { if (i0) { wb = mr.bounds; i0 = false; } else wb.Encapsulate(mr.bounds); }
                    float uz = Mathf.Max(wb.size.x, wb.size.z); g.transform.localScale = Vector3.one * (5.5f * ol / Mathf.Max(0.01f, uz));
                    wb = new Bounds(); i0 = true; foreach (var mr in g.GetComponentsInChildren<Renderer>()) { if (i0) { wb = mr.bounds; i0 = false; } else wb.Encapsulate(mr.bounds); }
                    g.transform.position += Vector3.up * (ZeminY(ts, p) - 0.25f - wb.min.y);
                    sb.AppendLine($"kutuk {g.name} olcek {g.transform.localScale.x:F3} boyut {wb.size}");
                    foreach (var mf in g.GetComponentsInChildren<MeshFilter>()) if (!mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>();
                }
            }
            else sb.AppendLine("kutuk modeli yok");
            // vinç ağacı ve taş öbeği çevresindeki arazi ağaçlarını aç
            foreach (var t in ts)
            {
                var td = t.terrainData; var o = t.transform.position;
                var liste = td.treeInstances.Where(ti => { var w = Vector3.Scale(ti.position, td.size) + o; var q = new Vector2(w.x, w.z); return (q - vincP).sqrMagnitude > 3.5f * 3.5f && (q - obek).sqrMagnitude > 5 * 5; }).ToArray();
                if (liste.Length != td.treeInstanceCount) { sb.AppendLine($"{t.name}: {td.treeInstanceCount - liste.Length} agac acildi"); td.SetTreeInstances(liste, true); }
                // eğreltiotu/çalı: halkada sıklaştır
                int dr = td.detailResolution; float ds = td.size.x / dr; int artan = 0;
                for (int l = 0; l < td.detailPrototypes.Length; l++)
                {
                    var pr = td.detailPrototypes[l]; string ad = pr.prototype ? pr.prototype.name : "";
                    if (!ad.Contains("Fern")) continue;
                    var M = td.GetDetailLayer(0, 0, dr, dr, l); bool degisti = false;
                    for (int z = 0; z < dr; z++) for (int x = 0; x < dr; x++)
                        {
                            float wx = o.x + (x + .5f) * ds, wz = o.z + (z + .5f) * ds; var q = new Vector2(wx, wz); float d = (q - c).magnitude;
                            if (d < 7 || d > 32) continue;
                            if (r.Any(p => (p - q).sqrMagnitude < 5.5f * 5.5f) || (q - obek).sqrMagnitude < 16) continue;
                            if (rnd.NextDouble() < 0.18) { M[z, x] = Mathf.Max(M[z, x], rnd.Next(1, 3)); artan++; degisti = true; }
                        }
                    if (degisti) td.SetDetailLayer(0, 0, l, M);
                }
                int acilan = 0;
                for (int l = 0; l < td.detailPrototypes.Length; l++)
                {
                    var M = td.GetDetailLayer(0, 0, dr, dr, l); bool dg = false;
                    for (int z = 0; z < dr; z++) for (int x = 0; x < dr; x++)
                        {
                            if (M[z, x] == 0) continue;
                            var q = new Vector2(o.x + (x + .5f) * ds, o.z + (z + .5f) * ds);
                            if ((q - obek).sqrMagnitude < 5.5f * 5.5f || (q - vincP).sqrMagnitude < 3 * 3) { M[z, x] = 0; dg = true; acilan++; }
                        }
                    if (dg) td.SetDetailLayer(0, 0, l, M);
                }
                if (acilan > 0) sb.AppendLine($"{t.name}: tas/vinc cevresi {acilan} cimen hucresi temizlendi");
                if (artan > 0) sb.AppendLine($"{t.name}: cali/egrelti +{artan} hucre");
                EditorUtility.SetDirty(td);
            }
            // görünmez sınır (70 x 45 m), yolu kesen iki duvar kapalı başlar
            var sinir = new GameObject("Sinir").transform; sinir.SetParent(kok.transform, false);
            void Duvar(string ad, Vector3 yerel, Vector3 boyut, bool acik)
            {
                var g = new GameObject(ad); g.transform.SetParent(sinir, false); g.transform.localPosition = yerel;
                var bc = g.AddComponent<BoxCollider>(); bc.size = boyut; g.SetActive(acik);
            }
            Duvar("Sinir_Sol", new Vector3(-22.5f, 3, 0), new Vector3(1, 12, 70), true);
            Duvar("Sinir_Sag", new Vector3(22.5f, 3, 0), new Vector3(1, 12, 70), true);
            Duvar("Sinir_On", new Vector3(0, 3, 35), new Vector3(45, 12, 1), false);
            Duvar("Sinir_Arka", new Vector3(0, 3, -35), new Vector3(45, 12, 1), false);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
            sb.AppendLine($"camur merkez {c} y={yy[ci]:F1}, vinc {vincP}, obek {obek}, kaya {kk}");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
