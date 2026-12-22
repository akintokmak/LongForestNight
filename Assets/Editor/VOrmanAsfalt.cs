using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Çıkış: toprak yolun ucunda T kavşakla bağlanan asfalt yol, çizgiler, reflektör direkleri, sokak lambaları, yön tabelası.
public static partial class VOrman
{
    const float AsfaltYari = 3.5f, AsfaltBoy = 160, AsfaltAdim = 2, Kavis = 1200;
    const string AsfaltKlasor = "Assets/Orman/Asfalt/";

    // asfalt ekseni: s = kavşaktan yol boyunca uzaklık (+ sola, Kütahya yönü)
    static Vector2 aJ, aD, aP; static float[] aS, aH;
    static Vector2 AC(float s) => aJ + aP * s + aD * (s * s / Kavis);
    static Vector2 AT(float s) => (aP + aD * (2 * s / Kavis)).normalized;
    static Vector2 AL(float s) { var t = AT(s); return new Vector2(-t.y, t.x); }   // yanal: + orman tarafı (-d)
    static float AH(float s) { float f = Mathf.Clamp((s + AsfaltBoy) / AsfaltAdim, 0, aS.Length - 1.001f); int i = (int)f; return Mathf.Lerp(aH[i], aH[i + 1], f - i); }
    static Vector3 AW(float s, float lat, float dy) { var q = AC(s) + AL(s) * lat; return new Vector3(q.x, AH(s) + dy, q.y); }

    static float AsfaltUzak(Vector2 q, out float h)
    {
        float en = 1e9f; h = 0;
        for (int i = 0; i < aS.Length - 1; i++)
        {
            var a = AC(aS[i]); var b = AC(aS[i + 1]); var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
            float dd = (q - (a + ab * t)).sqrMagnitude; if (dd < en) { en = dd; h = Mathf.Lerp(aH[i], aH[i + 1], t); }
        }
        return Mathf.Sqrt(en);
    }

    public static void AsfaltKur()
    {
        var sb = new StringBuilder(); var sc = AcOrman();
        try
        {
            var ts = MerkezAraziler(sc); var r = Rota(); int n = r.Length;
            var E = r[n - 1]; aD = (r[n - 1] - r[n - 9]).normalized; aP = new Vector2(-aD.y, aD.x); aJ = E + aD * 5f;
            System.Func<Vector2, float> H0 = q => { var t = AraziBul(ts, q.x, q.y); return t ? t.SampleHeight(new Vector3(q.x, 0, q.y)) + t.transform.position.y : float.NaN; };
            int N = Mathf.RoundToInt(2 * AsfaltBoy / AsfaltAdim) + 1; aS = new float[N];
            for (int i = 0; i < N; i++) aS[i] = -AsfaltBoy + i * AsfaltAdim;
            var h = aS.Select(s => H0(AC(s))).ToArray();
            if (h.Any(float.IsNaN)) { sb.AppendLine("HATA: asfalt merkez arazilerin dışına taşıyor"); return; }
            float hE = H0(E);
            aH = Yumusat(Yumusat(h, 8), 8);
            for (int i = 0; i < N; i++) aH[i] = Mathf.Lerp(aH[i], hE, Mathf.Exp(-aS[i] * aS[i] / (2 * 12f * 12f)));
            sb.AppendLine($"E={E} d={aD} J={aJ} hE={hE:F2} yukseklik {aH.Min():F1}..{aH.Max():F1} ham {h.Min():F1}..{h.Max():F1}");

            // --- arazi: düzle, omuzu çakılla, çimeni ve ağaçları temizle ---
            var cakil = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/TerrainDemoScene_URP/Terrain/Layers/Pebbles_B.terrainlayer");
            float tam = AsfaltYari + 1.6f, gecis = 15f;
            var kutu = aS.Select(s => AC(s)).ToArray(); float x0 = kutu.Min(q => q.x) - gecis - 2, x1 = kutu.Max(q => q.x) + gecis + 2, z0 = kutu.Min(q => q.y) - gecis - 2, z1 = kutu.Max(q => q.y) + gecis + 2;
            // lamba/tabela çevresi de ağaçsız
            foreach (var t in ts)
            {
                var td = t.terrainData; var o = t.transform.position; var S = td.size;
                if (x1 < o.x || x0 > o.x + S.x || z1 < o.z || z0 > o.z + S.z) continue;
                int hr = td.heightmapResolution; float hs = S.x / (hr - 1);
                int ax = Mathf.Clamp(Mathf.FloorToInt((x0 - o.x) / hs), 0, hr - 1), bx = Mathf.Clamp(Mathf.CeilToInt((x1 - o.x) / hs), 0, hr - 1), az = Mathf.Clamp(Mathf.FloorToInt((z0 - o.z) / hs), 0, hr - 1), bz = Mathf.Clamp(Mathf.CeilToInt((z1 - o.z) / hs), 0, hr - 1);
                int w = bx - ax + 1, hh = bz - az + 1; var H = td.GetHeights(ax, az, w, hh); int deg = 0;
                for (int z = 0; z < hh; z++) for (int x = 0; x < w; x++)
                    {
                        var q = new Vector2(o.x + (ax + x) * hs, o.z + (az + z) * hs); float dd = AsfaltUzak(q, out float hq); if (dd >= gecis) continue;
                        float k = dd <= tam ? 1 : 1 - Mathf.SmoothStep(0, 1, (dd - tam) / (gecis - tam));
                        H[z, x] = Mathf.Lerp(H[z, x], (hq - o.y) / S.y, k); deg++;
                    }
                td.SetHeights(ax, az, H);
                // çakıl omuz
                int ar = td.alphamapResolution; float asz = S.x / ar; int iC = System.Array.IndexOf(td.terrainLayers, cakil), boya = 0;
                if (iC >= 0)
                {
                    int px = Mathf.Clamp(Mathf.FloorToInt((x0 - o.x) / asz), 0, ar - 1), qx = Mathf.Clamp(Mathf.CeilToInt((x1 - o.x) / asz), 0, ar - 1), pz = Mathf.Clamp(Mathf.FloorToInt((z0 - o.z) / asz), 0, ar - 1), qz = Mathf.Clamp(Mathf.CeilToInt((z1 - o.z) / asz), 0, ar - 1);
                    int aw = qx - px + 1, ah = qz - pz + 1; var A = td.GetAlphamaps(px, pz, aw, ah); int L = A.GetLength(2);
                    for (int z = 0; z < ah; z++) for (int x = 0; x < aw; x++)
                        {
                            var q = new Vector2(o.x + (px + x + .5f) * asz, o.z + (pz + z + .5f) * asz); float dd = AsfaltUzak(q, out _);
                            float k = dd <= AsfaltYari + .7f ? 1 : 1 - Mathf.SmoothStep(0, 1, (dd - AsfaltYari - .7f) / 1.6f + ((x * 73 + z * 31) % 17) / 70f); if (k <= 0) continue;
                            for (int c = 0; c < L; c++) A[z, x, c] *= 1 - k; A[z, x, iC] += k; boya++;
                        }
                    td.SetAlphamaps(px, pz, A);
                }
                // çimen
                int dr = td.detailResolution; float ds = S.x / dr; int cim = 0;
                int dx0 = Mathf.Clamp(Mathf.FloorToInt((x0 - o.x) / ds), 0, dr - 1), dx1 = Mathf.Clamp(Mathf.CeilToInt((x1 - o.x) / ds), 0, dr - 1), dz0 = Mathf.Clamp(Mathf.FloorToInt((z0 - o.z) / ds), 0, dr - 1), dz1 = Mathf.Clamp(Mathf.CeilToInt((z1 - o.z) / ds), 0, dr - 1);
                for (int l = 0; l < td.detailPrototypes.Length; l++)
                {
                    var Dm = td.GetDetailLayer(dx0, dz0, dx1 - dx0 + 1, dz1 - dz0 + 1, l);
                    for (int z = 0; z < Dm.GetLength(0); z++) for (int x = 0; x < Dm.GetLength(1); x++)
                        { if (Dm[z, x] == 0) continue; var q = new Vector2(o.x + (dx0 + x + .5f) * ds, o.z + (dz0 + z + .5f) * ds); if (AsfaltUzak(q, out _) < AsfaltYari + 2.6f) { Dm[z, x] = 0; cim++; } }
                    td.SetDetailLayer(dx0, dz0, l, Dm);
                }
                // ağaçlar: yolun 10 m yakını
                var eski = td.treeInstances; var kalan = eski.Where(ti => { var wp = Vector3.Scale(ti.position, S) + o; return AsfaltUzak(new Vector2(wp.x, wp.z), out _) >= 10f; }).ToArray();
                td.treeInstances = kalan; EditorUtility.SetDirty(td);
                sb.AppendLine($"{t.name} hr={hr} duzlenen={deg} cakil={boya} cimen={cim} agac {eski.Length}->{kalan.Length}");
            }

            // --- nesneler ---
            foreach (var g in sc.GetRootGameObjects().Where(g => g.name == "Asfalt").ToArray()) Object.DestroyImmediate(g);
            var kok = new GameObject("Asfalt"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(kok, sc);

            // asfalt dokuları
            var nimp = (TextureImporter)AssetImporter.GetAtPath(AsfaltKlasor + "Asfalt_Normal.jpg"); if (nimp.textureType != TextureImporterType.NormalMap) { nimp.textureType = TextureImporterType.NormalMap; nimp.SaveAndReimport(); }
            var rimp = (TextureImporter)AssetImporter.GetAtPath(AsfaltKlasor + "Asfalt_Renk.png"); rimp.alphaSource = TextureImporterAlphaSource.FromInput; rimp.SaveAndReimport();
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var mAsfalt = MalzemeAl("Asfalt", lit, m =>
            {
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AsfaltKlasor + "Asfalt_Renk.png")); m.SetColor("_BaseColor", new Color(.78f, .78f, .8f));
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AsfaltKlasor + "Asfalt_Normal.jpg")); m.SetFloat("_BumpScale", 1.2f); m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_SmoothnessTextureChannel", 1); m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"); m.SetFloat("_Smoothness", .32f);
            });
            var mCizgi = MalzemeAl("AsfaltCizgi", lit, m => { m.SetColor("_BaseColor", new Color(.8f, .8f, .74f)); m.SetFloat("_Smoothness", .5f); });
            var mBeyaz = MalzemeAl("DirekBeyaz", lit, m => { m.SetColor("_BaseColor", new Color(.85f, .85f, .82f)); m.SetFloat("_Smoothness", .3f); });
            var mRefl = MalzemeAl("Reflektor", lit, m => { m.SetColor("_BaseColor", new Color(1, .55f, .1f)); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(1, .5f, .08f) * 1.4f); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; });
            var mMetal = MalzemeAl("LambaMetal", lit, m => { m.SetColor("_BaseColor", new Color(.22f, .23f, .24f)); m.SetFloat("_Metallic", .6f); m.SetFloat("_Smoothness", .45f); });
            var mKafa = MalzemeAl("LambaKafa", lit, m => { m.SetColor("_BaseColor", new Color(1, .85f, .6f)); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(1, .72f, .42f) * 6f); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; });
            var mTabela = MalzemeAl("TabelaMavi", lit, m => { m.SetColor("_BaseColor", new Color(.03f, .15f, .42f)); m.SetFloat("_Smoothness", .12f); });

            // yol şeridi (kenarlarda küçük etek, zemin boşluğu görünmesin)
            float[] lats = { -AsfaltYari - .06f, -AsfaltYari, -AsfaltYari / 2, 0, AsfaltYari / 2, AsfaltYari, AsfaltYari + .06f };
            float[] dys = { -.1f, .035f, .035f, .035f, .035f, .035f, -.1f };
            int K = lats.Length; var vs = new Vector3[N * K]; var uv = new Vector2[N * K]; var tri = new System.Collections.Generic.List<int>();
            for (int i = 0; i < N; i++) for (int k = 0; k < K; k++) { vs[i * K + k] = AW(aS[i], lats[k], dys[k]); uv[i * K + k] = new Vector2(lats[k] / 3f, aS[i] / 3f); }
            for (int i = 0; i < N - 1; i++) for (int k = 0; k < K - 1; k++) { int a = i * K + k, b = a + 1, c = a + K, e = c + 1; tri.AddRange(new[] { a, c, b, b, c, e }); }
            var yol = MeshNesne("Yol", kok.transform, vs, uv, tri, mAsfalt, "AsfaltYol");

            // çizgiler: kenar (kavşakta orman tarafı kesik) + kesik orta
            var cv = new System.Collections.Generic.List<Vector3>(); var ct = new System.Collections.Generic.List<int>(); var cu = new System.Collections.Generic.List<Vector2>();
            void Serit(float s0, float s1, float lat, float gen)
            {
                int m = Mathf.Max(1, Mathf.CeilToInt((s1 - s0) / 1f));
                for (int j = 0; j < m; j++)
                {
                    float a0 = Mathf.Lerp(s0, s1, (float)j / m), a1 = Mathf.Lerp(s0, s1, (float)(j + 1) / m); int b = cv.Count;
                    cv.Add(AW(a0, lat - gen / 2, .045f)); cv.Add(AW(a0, lat + gen / 2, .045f)); cv.Add(AW(a1, lat - gen / 2, .045f)); cv.Add(AW(a1, lat + gen / 2, .045f));
                    cu.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }); ct.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
                }
            }
            float kenar = AsfaltYari - .25f;
            Serit(-AsfaltBoy, AsfaltBoy, -kenar, .15f);
            Serit(-AsfaltBoy, -6.5f, kenar, .15f); Serit(6.5f, AsfaltBoy, kenar, .15f);
            for (float s = -AsfaltBoy + 1; s + 3 < AsfaltBoy; s += 9) Serit(s, s + 3, 0, .12f);
            MeshNesne("Cizgiler", kok.transform, cv.ToArray(), cu.ToArray(), ct, mCizgi, "AsfaltCizgi");

            // reflektör direkleri
            var dk = new GameObject("Direkler").transform; dk.SetParent(kok.transform, false); int dsay = 0;
            for (float s = -AsfaltBoy + 10; s < AsfaltBoy - 5; s += 25)
                foreach (float yan in new[] { -1f, 1f })
                {
                    if (yan > 0 && Mathf.Abs(s) < 12) continue;
                    var tp = AW(s, yan * (AsfaltYari + 1.1f), 0); var t3 = new Vector3(AT(s).x, 0, AT(s).y);
                    var d = Kutu("Direk", dk, tp + Vector3.up * .5f, Quaternion.LookRotation(t3), new Vector3(.1f, 1f, .1f), mBeyaz);
                    Kutu("Refl", d.transform, tp + Vector3.up * .85f, Quaternion.LookRotation(t3), new Vector3(.11f, .14f, .11f), mRefl).transform.SetParent(d.transform, true); dsay++;
                }

            // sokak lambaları: kavşakta iki (karşı taraf), orman tarafında yolun girişinde bir
            var lk = new GameObject("Lambalar").transform; lk.SetParent(kok.transform, false); Light titrek = null; Renderer titrekKafa = null;
            foreach (var (s, yan, tit) in new[] { (-13f, -1f, false), (15f, -1f, true), (9f, 1f, false) })
            {
                var tp = AW(s, yan * (AsfaltYari + 1.5f), 0); var ice = -new Vector3(AL(s).x, 0, AL(s).y) * yan;   // yola doğru
                var g = new GameObject("Lamba"); g.transform.SetParent(lk, false); g.transform.position = tp;
                var dir = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(dir.GetComponent<Collider>()); dir.name = "Direk"; dir.transform.SetParent(g.transform, false);
                dir.transform.position = tp + Vector3.up * 3.6f; dir.transform.localScale = new Vector3(.16f, 3.6f, .16f); dir.GetComponent<Renderer>().sharedMaterial = mMetal;
                var ust = tp + Vector3.up * 7.1f;
                Kutu("Kol", g.transform, ust + ice * .95f, Quaternion.LookRotation(ice), new Vector3(.08f, .08f, 1.9f), mMetal);
                var kafaP = ust + ice * 1.9f - Vector3.up * .06f;
                Kutu("Kafa", g.transform, kafaP, Quaternion.LookRotation(ice), new Vector3(.32f, .12f, .6f), mMetal);
                var cam = Kutu("Cam", g.transform, kafaP - Vector3.up * .07f, Quaternion.LookRotation(ice), new Vector3(.26f, .02f, .5f), mKafa);
                var lg = new GameObject("Isik"); lg.transform.SetParent(g.transform, false); lg.transform.position = kafaP - Vector3.up * .15f; lg.transform.rotation = Quaternion.LookRotation(Vector3.down, ice);
                var l = lg.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 125; l.innerSpotAngle = 70; l.range = 24; l.intensity = 900; l.color = new Color(1, .74f, .45f); l.shadows = LightShadows.None;
                if (tit) { titrek = l; titrekKafa = cam.GetComponent<Renderer>(); }
            }

            // yön tabelası: T'nin karşısında, gelen sürücüye dönük
            var tab = new GameObject("Tabela").transform; tab.SetParent(kok.transform, false);
            var tbp = AW(0, -(AsfaltYari + 2.6f), 0); var bak = new Vector3(aD.x, 0, aD.y); var sag = Vector3.Cross(Vector3.up, bak);
            foreach (float k in new[] { -.85f, .85f }) Kutu("Ayak", tab, tbp + sag * k + Vector3.up * 1.2f, Quaternion.LookRotation(bak), new Vector3(.08f, 2.4f, .08f), mMetal);
            Kutu("Cerceve", tab, tbp + Vector3.up * 2.05f + bak * .03f, Quaternion.LookRotation(bak), new Vector3(2.36f, 1.0f, .03f), mMetal);
            Kutu("Levha", tab, tbp + Vector3.up * 2.05f, Quaternion.LookRotation(bak), new Vector3(2.28f, .92f, .05f), mTabela);
            var yz = new GameObject("Yazi"); yz.transform.SetParent(tab, false); yz.transform.position = tbp + Vector3.up * 2.05f - bak * .03f; yz.transform.rotation = Quaternion.LookRotation(bak);
            var tmp = yz.AddComponent<TextMeshPro>(); tmp.rectTransform.sizeDelta = new Vector2(2.1f, .8f); tmp.enableAutoSizing = true; tmp.fontSizeMin = .5f; tmp.fontSizeMax = 4;
            tmp.text = "<b><  KÜTAHYA  18</b>\n<b>TAVŞANLI  26  ></b>"; tmp.alignment = TextAlignmentOptions.Center; tmp.color = new Color(.72f, .74f, .76f);

            var asf = kok.AddComponent<Asfalt>(); asf.islakOlanlar = new[] { yol.GetComponent<Renderer>() }; asf.titrekLamba = titrek; asf.titrekKafa = titrekKafa; var j3 = AW(0, 0, 0); asf.kavsak = new Vector3(j3.x, j3.y - .035f, j3.z); asf.ileri = new Vector3(aD.x, 0, aD.y); asf.yolYon = new Vector3(aP.x, 0, aP.y);
            sb.AppendLine($"direk={dsay} yol tepe={vs.Length} cizgi tepe={cv.Count}");
            EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); AssetDatabase.SaveAssets();
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }

    static Material MalzemeAl(string ad, Shader sh, System.Action<Material> kur)
    {
        var yol = AsfaltKlasor + ad + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, yol); }
        m.shader = sh; kur(m); EditorUtility.SetDirty(m); return m;
    }
    static GameObject MeshNesne(string ad, Transform ust, Vector3[] v, Vector2[] uv, System.Collections.Generic.List<int> t, Material mat, string varlik)
    {
        var mesh = new Mesh { name = varlik, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.vertices = v; mesh.uv = uv; mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals(); if (mesh.normals.Average(nn => nn.y) < 0) { t.Reverse(); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); }
        mesh.RecalculateTangents(); mesh.RecalculateBounds();
        var yol = AsfaltKlasor + varlik + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(yol)) AssetDatabase.DeleteAsset(yol); AssetDatabase.CreateAsset(mesh, yol);
        var g = new GameObject(ad); g.transform.SetParent(ust, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        return g;
    }
    static GameObject Kutu(string ad, Transform ust, Vector3 p, Quaternion q, Vector3 olcek, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = ad; Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(ust, false); g.transform.SetPositionAndRotation(p, q); g.transform.localScale = olcek; g.GetComponent<Renderer>().sharedMaterial = m; return g;
    }
}
public static partial class VOrman
{
    public static void AsfaltBak()
    {
        var sb = new StringBuilder(); var sc = AcOrman(); GameObject go = null; RenderTexture rt = null;
        try
        {
            var r = Rota(); int n = r.Length; var E = r[n - 1]; var d = (r[n - 1] - r[n - 9]).normalized; var d3 = new Vector3(d.x, 0, d.y); var p3 = new Vector3(-d.y, 0, d.x);
            var ts = MerkezAraziler(sc); System.Func<Vector3, Vector3> Y = q => { var t = AraziBul(ts, q.x, q.z); return new Vector3(q.x, t.SampleHeight(q) + t.transform.position.y, q.z); };
            var e3 = Y(new Vector3(E.x, 0, E.y));
            go = new GameObject("VCek"); var cam = go.AddComponent<Camera>(); cam.fieldOfView = 60; cam.farClipPlane = 1500; rt = new RenderTexture(960, 540, 24); cam.targetTexture = rt; var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            int i = 0;
            foreach (var (pos, hedef) in new[] { (Y(e3 - d3 * 28) + Vector3.up * 1.8f, e3 + d3 * 10), (e3 + d3 * 4 + Vector3.up * 1.6f + p3 * 2, e3 + d3 * 5 + p3 * 40), (e3 + Vector3.up * 35 - d3 * 30, e3 + d3 * 8), (e3 + d3 * 5 - p3 * 25 + Vector3.up * 1.5f, e3 + d3 * 5 + p3 * 10 + Vector3.up * 1) })
            {
                go.transform.position = pos; go.transform.LookAt(hedef); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + $"asfalt_{i++}.png", tex.EncodeToPNG());
            }
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (go) Object.DestroyImmediate(go); if (rt) rt.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    // ufukta kasaba ışıkları: Kütahya yönünde, ~650 m ötede; tek mesh, kameraya dönük noktalar
    public static void KasabaKur()
    {
        var sb = new StringBuilder(); var sc = AcOrman();
        try
        {
            var asf = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Asfalt>(true)).First();
            foreach (var g in sc.GetRootGameObjects().Where(g => g.name == "Kasaba").ToArray()) Object.DestroyImmediate(g);
            var kok = new GameObject("Kasaba"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(kok, sc);
            var ters = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Terrain>(true)).ToArray();
            float Yuk(Vector3 q) { var t = AraziBul(ters, q.x, q.z); return t ? t.SampleHeight(q) + t.transform.position.y : asf.kavsak.y; }
            var gid = (asf.yolYon + asf.ileri * (2 * 110f / Kavis)).normalized; var merkez = asf.kavsak + asf.yolYon * 110 + asf.ileri * 10 + gid * 1280; var sag = Vector3.Cross(Vector3.up, (merkez - asf.kavsak).normalized);   // bitişte aracın gittiği yönde ufuk
            var rnd = new System.Random(11); float R() => (float)rnd.NextDouble();
            var v = new System.Collections.Generic.List<Vector3>(); var uv = new System.Collections.Generic.List<Vector2>(); var uv2 = new System.Collections.Generic.List<Vector2>(); var col = new System.Collections.Generic.List<Color>(); var tri = new System.Collections.Generic.List<int>();
            Color[] renk = { new Color(1, .62f, .28f), new Color(1, .72f, .4f), new Color(1, .85f, .65f), new Color(.85f, .9f, 1f) };
            // yalnızca bitiş kamerasından (kavşağın ilerisi, ~12 m yukarı) görünen noktalar
            var goz = asf.kavsak + asf.yolYon * 80 + Vector3.up * 12; int dene = 0;
            bool Gorunur(Vector3 q) { for (int k = 1; k < 60; k++) { var z = Vector3.Lerp(goz, q, k / 60f); if (Yuk(z) > z.y - 1) return false; } return true; }
            for (int i = 0; i < 110 && dene < 20000; dene++)
            {
                // birkaç mahalle kümesi + yol boyunca dizi
                Vector3 q = i < 80 ? merkez + sag * ((R() - .5f) * 800) + (merkez - asf.kavsak).normalized * (R() * 600 - 300) : merkez + sag * ((i - 95) * 22f) - (merkez - asf.kavsak).normalized * 150;
                q.y = Yuk(q) + 2 + R() * 6; float boy = 16f + R() * 22f; var c = renk[rnd.Next(renk.Length)] * (.6f + R() * .7f);
                if (!Gorunur(q)) continue; i++;
                int b = v.Count; var bk = (asf.kavsak - q); bk.y = 0; bk.Normalize(); var yx = Vector3.Cross(Vector3.up, bk) * boy * .5f; var yy = Vector3.up * boy * .5f;
                foreach (var o2 in new[] { -yx - yy, yx - yy, -yx + yy, yx + yy }) { v.Add(q + o2); uv2.Add(Vector2.zero); col.Add(c); }
                uv.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) }); tri.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
            }
            var mesh = new Mesh { name = "Kasaba" }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, uv2); mesh.SetColors(col); mesh.SetTriangles(tri, 0); mesh.bounds = new Bounds(merkez, Vector3.one * 600);
            var yol = AsfaltKlasor + "Kasaba.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(yol)) AssetDatabase.DeleteAsset(yol); AssetDatabase.CreateAsset(mesh, yol);
            var mat = MalzemeAl("KasabaIsik", Shader.Find("Orman/KasabaIsik"), m => m.SetColor("_Color", new Color(1, 1, 1) * 3.5f));
            kok.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = kok.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sb.AppendLine($"nokta={v.Count / 4} deneme={dene} goz={goz:F0} kasaba merkez={merkez:F0} uzaklik={(merkez - asf.kavsak).magnitude:F0} kavsakY={asf.kavsak.y:F1} merkezY={Yuk(merkez):F1} shader={(mat.shader ? mat.shader.name : "-")}");
            EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void KasabaBak()
    {
        var sb = new StringBuilder(); var sc = AcOrman(); GameObject go = null; RenderTexture rt = null;
        try
        {
            var kas = sc.GetRootGameObjects().First(g => g.name == "Kasaba"); var mb = kas.GetComponent<MeshFilter>().sharedMesh.bounds.center;
            var p = System.IO.File.Exists(D + "yakin.txt") ? mb + new Vector3(80, 40, -90) : new Vector3(130, 16, -170);
            sb.AppendLine("kasaba merkez=" + mb.ToString("F0"));
            // görüş hattı: kameradan kasabaya araziyle çakışma
            var ters = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Terrain>(true)).ToArray();
            for (int i = 1; i <= 20; i++) { var q = Vector3.Lerp(p, new Vector3(mb.x, mb.y, mb.z), i / 20f); var t = AraziBul(ters, q.x, q.z); float h = t ? t.SampleHeight(q) + t.transform.position.y : float.NaN; sb.AppendLine($"%{i * 5} hat y={q.y:F0} arazi={h:F0} {(t ? t.name : "-")}"); }
            go = new GameObject("VCek"); var cam = go.AddComponent<Camera>(); cam.fieldOfView = 40; cam.farClipPlane = 3000; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            rt = new RenderTexture(960, 540, 24); cam.targetTexture = rt; var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            go.transform.position = p; go.transform.LookAt(mb); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + "kasaba.png", tex.EncodeToPNG());
            sb.AppendLine("kamera far=" + Camera.main?.farClipPlane);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (go) Object.DestroyImmediate(go); if (rt) rt.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    // kasaba ışıkları sahneden kaldırılır (dosyalar duruyor)
    public static void KasabaKaldir()
    {
        var sc = AcOrman(); int n = 0;
        foreach (var g in sc.GetRootGameObjects().Where(g => g.name == "Kasaba").ToArray()) { Object.DestroyImmediate(g); n++; }
        EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); File.WriteAllText(D + "orman.txt", "kaldirilan=" + n);
    }
}
public static partial class VOrman
{
    public static void KasabaCop()
    {
        var sb = new StringBuilder();
        foreach (var y in new[] { "Kasaba.asset", "KasabaIsik.mat", "KasabaIsik.shader" }) sb.AppendLine(y + " -> " + AssetDatabase.MoveAssetToTrash(AsfaltKlasor + y));
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
