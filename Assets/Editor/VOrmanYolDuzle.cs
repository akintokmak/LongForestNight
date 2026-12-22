using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Yol düzeltme (12-17): eski Yol() her pikselin yüksekliğini rotanın EN YAKIN noktasından alıyordu,
// noktalar 2 m arayla olduğu için eğimde basamak oluşuyordu. Burada en yakın DOĞRU PARÇASI bulunur,
// yükseklik iki nokta arasında enterpole edilir. Merkez yükseklikleri mevcut araziden okunur
// (çamur çukuru zaten içinde), bu yüzden tekrar çalıştırmak güvenli.
// Doku: alphamap 2048'e çıkarılır (yol kenarı tırtığı), yol içi Forest Ground 06 (Yol_Orman).
public static partial class VOrman
{
    // Poly Haven forest_ground_06 -> Yol_Orman.terrainlayer
    public static void YolKatman()
    {
        var sb = new StringBuilder();
        try
        {
            const string ad = "forest_ground_06";
            string diff = Dok + ad + "_diff_2k.jpg", nor = Dok + ad + "_nor_gl_2k.jpg", rough = Dok + ad + "_rough_2k.jpg", disp = Dok + ad + "_disp_2k.jpg", ao = Dok + ad + "_ao_2k.jpg", mask = Dok + ad + "_maske.png";
            var ni = (TextureImporter)AssetImporter.GetAtPath(nor); if (ni.textureType != TextureImporterType.NormalMap) { ni.textureType = TextureImporterType.NormalMap; ni.SaveAndReimport(); }
            foreach (var p in new[] { rough, disp, ao }) { var ti = (TextureImporter)AssetImporter.GetAtPath(p); if (!ti.isReadable || ti.sRGBTexture) { ti.isReadable = true; ti.sRGBTexture = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.SaveAndReimport(); } }
            var rp = AssetDatabase.LoadAssetAtPath<Texture2D>(rough).GetPixels(); var dp = AssetDatabase.LoadAssetAtPath<Texture2D>(disp).GetPixels(); var ap = AssetDatabase.LoadAssetAtPath<Texture2D>(ao).GetPixels();
            int w = 2048; var m = new Texture2D(w, w, TextureFormat.RGBA32, false, true); var px = new Color[w * w];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0, ap[i].r, dp[i].r, 1 - rp[i].r);   // R metal 0, G AO, B yükseklik, A pürüzsüzlük
            m.SetPixels(px); m.Apply(); File.WriteAllBytes(mask, m.EncodeToPNG()); Object.DestroyImmediate(m);
            AssetDatabase.ImportAsset(mask); var mi = (TextureImporter)AssetImporter.GetAtPath(mask); mi.sRGBTexture = false; mi.SaveAndReimport();
            const string yol = "Assets/Orman/Yol_Orman.terrainlayer";
            var tl = AssetDatabase.LoadAssetAtPath<TerrainLayer>(yol); bool yeni = tl == null; if (yeni) tl = new TerrainLayer();
            tl.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(diff);
            tl.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(nor); tl.normalScale = 1.1f;
            tl.maskMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(mask);
            tl.tileSize = new Vector2(3.5f, 3.5f); tl.smoothness = 0.5f; tl.metallic = 0;
            tl.diffuseRemapMax = new Vector4(0.85f, 0.8f, 0.72f, 1);                 // gece/yağmur: biraz koyu
            tl.maskMapRemapMin = new Vector4(0, 0, 0, 0.15f); tl.maskMapRemapMax = new Vector4(0, 1, 1, 0.55f);  // ıslak parlaklık
            if (yeni) AssetDatabase.CreateAsset(tl, yol); else EditorUtility.SetDirty(tl);
            AssetDatabase.SaveAssets();
            sb.AppendLine("Yol_Orman katmani hazir");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }

    // Merkez arazilerin katman listesi, çözünürlükler
    public static void YolBilgi()
    {
        var sb = new StringBuilder(); var sc = AcOrman();
        foreach (var t in MerkezAraziler(sc))
        {
            var td = t.terrainData;
            sb.AppendLine($"{t.name} hm={td.heightmapResolution} alfa={td.alphamapResolution} temel={td.baseMapResolution} katman={td.terrainLayers.Length}: " + string.Join(", ", td.terrainLayers.Select(l => l ? l.name : "null")));
            { int ar = td.alphamapResolution; var A = td.GetAlphamaps(0, 0, ar, ar); var top = new double[A.GetLength(2)]; for (int z = 0; z < ar; z += 2) for (int x = 0; x < ar; x += 2) for (int c = 0; c < top.Length; c++) top[c] += A[z, x, c]; double T = top.Sum(); sb.AppendLine("   kullanim%: " + string.Join(", ", top.Select((v, i) => $"{td.terrainLayers[i].name}={100 * v / T:F1}"))); }
            sb.AppendLine($"   pikselHata={t.heightmapPixelError} basemapMes={t.basemapDistance} detayMes={t.detailObjectDistance} detayYog={t.detailObjectDensity} agacMes={t.treeDistance} billboard={t.treeBillboardDistance} capraz={t.treeCrossFadeLength} maxMesh={t.treeMaximumFullLODCount}");
        }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }

    // Arazi verisini yedekle (scratch), geri dönüş için
    public static void AraziYedek()
    {
        var hedef = @"D:\AkinOs\scratch\arazi_yedek_" + System.DateTime.Now.ToString("MMdd_HHmm") + @"\";
        Directory.CreateDirectory(hedef);
        foreach (var f in Directory.GetFiles("Assets/Orman/Arazi", "*.asset")) File.Copy(f, hedef + Path.GetFileName(f), true);
        File.WriteAllText(D + "orman.txt", "yedek: " + hedef);
    }

    // p noktasının rotaya uzaklığı ve en yakın parçadaki enterpole merkez yüksekliği
    static void ParcaUzak(Vector2[] r, float[] yc, int i, Vector2 p, ref float enD, ref float enH)
    {
        var a = r[i]; var ab = r[i + 1] - a; float l2 = ab.sqrMagnitude; float t = l2 > 0 ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2) : 0;
        float d = (a + ab * t - p).magnitude; if (d < enD) { enD = d; enH = Mathf.Lerp(yc[i], yc[i + 1], t); }
    }

    public static void YolDuzle()
    {
        var sb = new StringBuilder(); var sc = AcOrman();
        try
        {
            var ts = MerkezAraziler(sc); var r = Rota();
            // merkez yükseklikleri: mevcut araziden (çamur çukuru dahil), hafif yumuşatma
            var h0 = r.Select(p => { var t = AraziBul(ts, p.x, p.y); return t ? t.SampleHeight(new Vector3(p.x, 0, p.y)) + t.transform.position.y : 0; }).ToArray();
            var yc = Yumusat(h0, 2);
            var yolK = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/Orman/Yol_Orman.terrainlayer");
            var toprak = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/TerrainDemoScene_URP/Terrain/Layers/Grass_Soil_A.terrainlayer");
            var camur = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/Orman/Camur_Islak.terrainlayer");
            if (!yolK) { sb.AppendLine("DUR: once YolKatman"); return; }
            foreach (var t in ts)
            {
                var td = t.terrainData; var o = t.transform.position; var S = td.size;
                if (!AssetDatabase.GetAssetPath(td).StartsWith("Assets/Orman/")) { sb.AppendLine($"DUR: {t.name} demo verisi"); return; }
                // ---- yükseklik ----
                int hr = td.heightmapResolution; float hs = S.x / (hr - 1); var H = td.GetHeights(0, 0, hr, hr);
                int deg = 0; float enFark = 0;
                for (int z = 0; z < hr; z++)
                {
                    float wz = o.z + z * hs; if (wz < -1500) continue;
                    for (int x = 0; x < hr; x++)
                    {
                        float wx = o.x + x * hs; var p = new Vector2(wx, wz);
                        float enD = 1e9f, enH = 0;
                        // hızlı ön eleme: 4 noktada bir kaba bak
                        float kaba = 1e9f; for (int i = 0; i < r.Length; i += 4) { float q = (r[i] - p).sqrMagnitude; if (q < kaba) kaba = q; }
                        if (kaba > (Omuz + 10) * (Omuz + 10)) { x += 8; continue; }
                        for (int i = 0; i < r.Length - 1; i++) if ((r[i] - p).sqrMagnitude < (Omuz + 4) * (Omuz + 4)) ParcaUzak(r, yc, i, p, ref enD, ref enH);
                        if (enD >= Omuz) continue;
                        float w = enD <= YolYari + 0.8f ? 1 : 1 - Mathf.SmoothStep(0, 1, (enD - YolYari - 0.8f) / (Omuz - YolYari - 0.8f));
                        float hn = (enH - o.y) / S.y; float yeni = Mathf.Lerp(H[z, x], hn, w);
                        enFark = Mathf.Max(enFark, Mathf.Abs(yeni - H[z, x]) * S.y); H[z, x] = yeni; deg++;
                    }
                }
                td.SetHeights(0, 0, H);
                // ---- doku: 2048 çözünürlük, Forest Ground yol içi ----
                int ar0 = td.alphamapResolution; var A0 = td.GetAlphamaps(0, 0, ar0, ar0); var kat = td.terrainLayers.ToList();
                // ek geçiş olmasın diye yeni katman EKLENMEZ: toprak katmanının yerine geçer; kullanılmayan Grass_Moss_A çıkar
                int iTo = kat.IndexOf(toprak); if (iTo >= 0) kat[iTo] = yolK; else if (!kat.Contains(yolK)) kat.Add(yolK);
                int iGM = kat.FindIndex(l => l && l.name == "Grass_Moss_A"), iGA = kat.FindIndex(l => l && l.name == "Grass_A");
                if (iGM >= 0 && iGA >= 0)
                {
                    int n1 = A0.GetLength(2); var B = new float[ar0, ar0, n1 - 1];
                    for (int z = 0; z < ar0; z++) for (int x = 0; x < ar0; x++) for (int c = 0, j = 0; c < n1; c++) { if (c == iGM) { B[z, x, iGA < iGM ? iGA : iGA - 1] += A0[z, x, c]; continue; } B[z, x, j++] += A0[z, x, c]; }
                    A0 = B; kat.RemoveAt(iGM);
                }
                int n = kat.Count, n0 = A0.GetLength(2); const int ar = 2048;
                td.terrainLayers = kat.ToArray();
                if (td.alphamapResolution != ar) td.alphamapResolution = ar;
                var A = new float[ar, ar, n]; float k = (float)(ar0 - 1) / (ar - 1);
                for (int z = 0; z < ar; z++) for (int x = 0; x < ar; x++)
                    {   // çift doğrusal büyütme
                        float fz = z * k, fx = x * k; int z0 = (int)fz, x0 = (int)fx, z1 = Mathf.Min(z0 + 1, ar0 - 1), x1 = Mathf.Min(x0 + 1, ar0 - 1); float tz = fz - z0, tx = fx - x0;
                        for (int c = 0; c < n0; c++) A[z, x, c] = Mathf.Lerp(Mathf.Lerp(A0[z0, x0, c], A0[z0, x1, c], tx), Mathf.Lerp(A0[z1, x0, c], A0[z1, x1, c], tx), tz);
                    }
                int iY = kat.IndexOf(yolK), iT = -1, iM = kat.IndexOf(camur); float as_ = S.x / ar; int boyandi = 0;
                for (int z = 0; z < ar; z++)
                {
                    float wz = o.z + (z + .5f) * as_;
                    for (int x = 0; x < ar; x++)
                    {
                        float wx = o.x + (x + .5f) * as_; var p = new Vector2(wx, wz);
                        float kaba = 1e9f; for (int i = 0; i < r.Length; i += 4) { float q = (r[i] - p).sqrMagnitude; if (q < kaba) kaba = q; }
                        if (kaba > 18 * 18) { x += 8; continue; }
                        float enD = 1e9f, dum = 0; for (int i = 0; i < r.Length - 1; i++) if ((r[i] - p).sqrMagnitude < 12 * 12) ParcaUzak(r, yc, i, p, ref enD, ref dum);
                        if (enD > 7f) continue;
                        // yumuşak, doğal kenar: Perlin ile kenar dalgalanır (piksel gürültüsü yok)
                        float dal = (Mathf.PerlinNoise(wx * 0.35f, wz * 0.35f) - 0.5f) * 1.1f;
                        float wy = 1 - Mathf.SmoothStep(0, 1, (enD - (YolYari - 0.3f) - dal) / 1.8f);
                        float mud = iM >= 0 ? A[z, x, iM] : 0;
                        wy *= 1 - Mathf.Clamp01(mud * 1.4f);           // çamur alanı aynı kalır
                        if (iT >= 0 && enD < YolYari + 3) { float tp = A[z, x, iT]; A[z, x, iT] = 0; A[z, x, iY] += tp; }   // eski yol toprağı -> orman yolu
                        for (int c = 0; c < n; c++) A[z, x, c] *= 1 - wy;
                        A[z, x, iY] += wy;
                        float top = 0; for (int c = 0; c < n; c++) top += A[z, x, c]; if (top > 0) for (int c = 0; c < n; c++) A[z, x, c] /= top;
                        boyandi++;
                    }
                }
                td.SetAlphamaps(0, 0, A);
                EditorUtility.SetDirty(td);
                sb.AppendLine($"{t.name}: yukseklik {deg} px (en buyuk duzeltme {enFark:F2} m), alfa {ar0}->{ar}, katman {n0}->{n}, boyanan {boyandi}");
            }
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }

    // Yol pürüzü: merkez hat ve tekerlek izleri (±0.8 m) boyunca 0.25 m adımla ikinci fark (m) + yol kareleri
    public static void YolOlc()
    {
        var sb = new StringBuilder(); var sc = AcOrman(); var ts = MerkezAraziler(sc); var r = Rota();
        float Y(Vector2 p) { var t = AraziBul(ts, p.x, p.y); return t ? t.SampleHeight(new Vector3(p.x, 0, p.y)) + t.transform.position.y : 0; }
        foreach (float yan in new[] { -0.8f, 0f, 0.8f })
        {
            var hs = new System.Collections.Generic.List<float>(); var km = new System.Collections.Generic.List<int>();
            for (int i = 0; i < r.Length - 1; i++) { var a = r[i]; var b = r[i + 1]; var f = (b - a).normalized; var d = new Vector2(-f.y, f.x); int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 0.25f)); for (int k = 0; k < n; k++) { hs.Add(Y(Vector2.Lerp(a, b, (float)k / n) + d * yan)); km.Add(i); } }
            float en = 0; int enI = 0; int buyuk = 0; for (int i = 1; i < hs.Count - 1; i++) { float c = Mathf.Abs(hs[i + 1] - 2 * hs[i] + hs[i - 1]); if (c > en) { en = c; enI = km[i]; } if (c > 0.02f) buyuk++; }
            sb.AppendLine($"yan {yan:+0.0;-0.0}: en buyuk ikinci fark {en * 100:F1} cm (rota {enI}), >2cm olan {buyuk} / {hs.Count}");
        }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
