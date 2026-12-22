using System.IO; using System.Linq; using UnityEditor; using UnityEngine; using UnityEngine.Rendering;
public static partial class VOrman
{
    public static void AracSesKur()
    {
        var sb = new System.Text.StringBuilder(); const string k = "Assets/Orman/AracSes/";
        foreach (var ad in new[] { "Dortlu", "Carpma", "Mars", "Rolanti", "MotorSeyir", "MotorIleri", "MotorGeri", "CamurPatinaj", "KabinYagmur" })
        {
            var ai = (AudioImporter)AssetImporter.GetAtPath(k + ad + ".wav"); var ss = ai.defaultSampleSettings;
            ss.loadType = ad == "KabinYagmur" ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory; ss.compressionFormat = AudioCompressionFormat.Vorbis; ss.quality = .6f; ai.defaultSampleSettings = ss; ai.SaveAndReimport();
        }
        var kok = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var eski = kok.transform.Find("Sesler"); if (eski) Object.DestroyImmediate(eski.gameObject);
            var sk = new GameObject("Sesler").transform; sk.SetParent(kok.transform, false);
            AudioSource S(string ad, string klip, Vector3 p, float blend, float max)
            {
                var g = new GameObject(ad); g.transform.SetParent(sk, false); g.transform.localPosition = p; var a = g.AddComponent<AudioSource>();
                a.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(k + klip + ".wav"); a.playOnAwake = false; a.spatialBlend = blend; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 3; a.maxDistance = max; a.dopplerLevel = 0; if (ad == "Dortlu") { a.spatialBlend = 1; a.minDistance = 1; a.maxDistance = 16; } else if (blend > 0) { a.minDistance = 2.5f; a.maxDistance = Mathf.Min(max, 45); } return a;
            }
            AudioSource ai_ses = null;
            var asr = kok.GetComponent<AracSes>(); if (!asr) asr = kok.AddComponent<AracSes>();
            asr.arac = kok.GetComponent<AracKontrol>();
            ai_ses = S("Dortlu", "Dortlu", new Vector3(-.3f, .9f, .6f), 0, 15);
            asr.carpma = S("Carpma", "Carpma", new Vector3(0, .8f, 0), .8f, 50);
            asr.mars = S("Mars", "Mars", new Vector3(0, .8f, 1.8f), .7f, 40);
            asr.rolanti = S("Rolanti", "Rolanti", new Vector3(0, .8f, 1.8f), .7f, 40);
            asr.motorSeyir = S("MotorSeyir", "MotorSeyir", new Vector3(0, .8f, 1.8f), .7f, 60);
            asr.motorIleri = S("MotorIleri", "MotorIleri", new Vector3(0, .8f, 1.8f), .7f, 60);
            asr.motorGeri = S("MotorGeri", "MotorGeri", new Vector3(0, .8f, 1.8f), .7f, 60);
            asr.camur = S("CamurPatinaj", "CamurPatinaj", new Vector3(0, .3f, -.5f), .7f, 60);
            asr.kabinYagmur = S("KabinYagmur", "KabinYagmur", new Vector3(0, 1.2f, 0), 0, 10);
            // farlar ve stop lambaları
            var ik = kok.transform.Find("Isiklar"); if (ik) Object.DestroyImmediate(ik.gameObject); ik = new GameObject("Isiklar").transform; ik.SetParent(kok.transform, false);
            Light L(string ad, Vector3 p, LightType tip, Color c, float menzil, float aci)
            {
                var g = new GameObject(ad); g.transform.SetParent(ik, false); g.transform.localPosition = p; g.transform.localRotation = Quaternion.Euler(tip == LightType.Spot ? 6 : 0, 0, 0);
                var l = g.AddComponent<Light>(); l.type = tip; l.color = c; l.range = menzil; if (tip == LightType.Spot) { l.spotAngle = aci; l.innerSpotAngle = aci * .45f; } l.shadows = LightShadows.None; l.enabled = false; return l;
            }
            var ai = kok.GetComponent<AracIsik>(); if (!ai) ai = kok.AddComponent<AracIsik>(); ai.arac = kok.GetComponent<AracKontrol>(); ai.dortluSes = ai_ses; ai.kisaYogunluk = 1400; ai.kisaMenzil = 45; ai.kisaAci = 84; ai.kisaEgim = 9; ai.icOran = .4f; ai.uzunYogunluk = 2600; ai.uzunMenzil = 120; ai.uzunAci = 58; ai.uzunEgim = 2.5f; ai.dortluSesDuzey = .25f; ai.stopKisik = 3f; ai.stopParlak = 9f; ai.stopIsikKisik = 30f; ai.stopIsikParlak = 80f; ai.farLambaKisa = 14; ai.farLambaUzun = 24;
            ai.farSol = L("FarSol", new Vector3(-.77f, .46f, 2.5f), LightType.Spot, new Color(1f, .96f, .88f), 55, 62);
            ai.farSag = L("FarSag", new Vector3(.78f, .46f, 2.5f), LightType.Spot, new Color(1f, .96f, .88f), 55, 62);
            // stop lambası ve gösterge malzemeleri: URP Lit kopya, emission açık (parlaklığı AracIsik verir)
            Material Isikli(string ad, Material kaynak, Texture tex, bool emisTex)
            {
                var yol = "Assets/Orman/Arac/Malzeme/" + ad + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(yol); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, yol); }
                m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", .6f); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                m.SetTexture("_EmissionMap", emisTex ? tex : null); m.SetColor("_EmissionColor", Color.black); EditorUtility.SetDirty(m); return m;
            }
            Texture T(Material m) => m.HasProperty("baseColorTexture") ? m.GetTexture("baseColorTexture") : m.mainTexture;
            var stopR = new System.Collections.Generic.List<Renderer>(); var gostR = new System.Collections.Generic.List<Renderer>(); var sinR = new System.Collections.Generic.List<Renderer>(); var farR = new System.Collections.Generic.List<Renderer>();
            foreach (var r in kok.GetComponentsInChildren<MeshRenderer>(true))
            {
                var ms = r.sharedMaterials; bool d = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (!ms[i]) continue;
                    if ((r.transform.parent && (r.transform.parent.name.StartsWith("brakelight") || r.transform.parent.name.StartsWith("taillight"))) && (ms[i].name.StartsWith("vehiclelights") || ms[i].name.StartsWith("StopLamba"))) { ms[i] = Isikli("StopLamba", ms[i], ms[i].name.StartsWith("StopLamba") ? ms[i].GetTexture("_BaseMap") : T(ms[i]), true); d = true; stopR.Add(r); }
                    else if (r.transform.parent && r.transform.parent.name.StartsWith("headlight_")) { var adm = "FarLamba_" + r.name; ms[i] = Isikli(adm, ms[i], ms[i].name.StartsWith("FarLamba") ? ms[i].GetTexture("_BaseMap") : T(ms[i]), false); d = true; if (!farR.Contains(r)) farR.Add(r); }
                    else if (r.transform.parent && r.transform.parent.name.StartsWith("indicator_")) { var adm = "Sinyal_" + r.name; ms[i] = Isikli(adm, ms[i], ms[i].name.StartsWith("Sinyal") ? ms[i].GetTexture("_BaseMap") : T(ms[i]), true); d = true; if (!sinR.Contains(r)) sinR.Add(r); }
                    else if (ms[i].name.Contains("readable gauges") || ms[i].name == "Gosterge") { ms[i] = Isikli("Gosterge", ms[i], ms[i].name == "Gosterge" ? ms[i].GetTexture("_BaseMap") : T(ms[i]), true); d = true; gostR.Add(r); }
                }
                if (d) r.sharedMaterials = ms;
            }
            sb.AppendLine($"stop renderer {stopR.Count}, gosterge renderer {gostR.Count}");
            ai.sinyaller = sinR.ToArray(); sb.AppendLine("sinyal renderer " + sinR.Count); ai.farLambalar = farR.ToArray(); sb.AppendLine("far renderer " + farR.Count);
            var tur = new Color(1f, .5f, .05f);   // sinyal lambalarının hemen önü/arkası
            ai.dortluIsiklar = new[] {
                L("DortluOnSol", new Vector3(-.84f, .46f, 2.62f), LightType.Point, tur, 2.2f, 0), L("DortluOnSag", new Vector3(.85f, .46f, 2.62f), LightType.Point, tur, 2.2f, 0),
                L("DortluArkaSol", new Vector3(-.91f, .42f, -3.2f), LightType.Point, tur, 2.2f, 0), L("DortluArkaSag", new Vector3(.90f, .42f, -3.2f), LightType.Point, tur, 2.2f, 0) };
            ai.stopLambalar = stopR.ToArray(); ai.gostergeler = gostR.ToArray();
            ai.gostergeIsik = L("GostergeIsik", new Vector3(-.45f, .85f, .85f), LightType.Point, new Color(.7f, .85f, 1f), .8f, 0);
            // stop: geriye-aşağı bakan geniş spot, zemine ve arkadaki ağaçlara kırmızı yayar
            ai.stopSol = L("StopSol", new Vector3(-.89f, .5f, -3.3f), LightType.Spot, new Color(1f, .06f, .03f), 9, 140);
            ai.stopSag = L("StopSag", new Vector3(.88f, .5f, -3.3f), LightType.Spot, new Color(1f, .06f, .03f), 9, 140);
            foreach (var sl in new[] { ai.stopSol, ai.stopSag }) { sl.transform.localRotation = Quaternion.Euler(28, 180, 0); sl.renderMode = LightRenderMode.ForcePixel; sl.innerSpotAngle = 40; }
            var mats = Directory.GetFiles("Assets/Orman/Arac/Malzeme", "*.mat").Select(f => AssetDatabase.LoadAssetAtPath<Material>(f.Replace('\\', '/'))).Where(m => m && (m.name.StartsWith("PAİNT HUH") || m.name.StartsWith("b55.004"))).ToArray();
            var ar = kok.GetComponent<AracRenk>(); if (!ar) ar = kok.AddComponent<AracRenk>(); ar.boyaMalzemeleri = mats;
            sb.AppendLine("boya malzeme: " + string.Join(", ", mats.Select(m => m.name)));
            PrefabUtility.SaveAsPrefabAsset(kok, AracPrefab);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { PrefabUtility.UnloadPrefabContents(kok); }

        // Bob malzemeleri: kendi ışığı (emission) kapalı, plastik parlaklık düşük → orman ışığına uysun
        const string bk = "Assets/Orman/Bob/"; if (!AssetDatabase.IsValidFolder("Assets/Orman/Bob")) AssetDatabase.CreateFolder("Assets/Orman", "Bob");
        var esle = new System.Collections.Generic.Dictionary<Material, Material>();
        Material Kopya(Material m)
        {
            if (esle.TryGetValue(m, out var c)) return c;
            var yol = bk + m.name + ".mat"; c = AssetDatabase.LoadAssetAtPath<Material>(yol); if (!c) { c = new Material(m); AssetDatabase.CreateAsset(c, yol); }
            c.CopyPropertiesFromMaterial(m); c.DisableKeyword("_EMISSION"); c.SetColor("_EmissionColor", Color.black); c.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            c.SetFloat("_Smoothness", m.name.Contains("Eye") || m.name.Contains("Cornea") ? .8f : .28f); EditorUtility.SetDirty(c); esle[m] = c; return c;
        }
        void Boya(GameObject g) { foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(m => m && !AssetDatabase.GetAssetPath(m).StartsWith(bk) ? Kopya(m) : m).ToArray(); }
        var pk = PrefabUtility.LoadPrefabContents(AracPrefab); try { var su = pk.transform.Find("Surucu"); if (su) Boya(su.gameObject); PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab); } finally { PrefabUtility.UnloadPrefabContents(pk); }
        var sc = AcOrman();
        foreach (var g in sc.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Transform>(true)).Where(t => t.name == "Player").Select(t => t.gameObject).ToArray()) { Boya(g); sb.AppendLine("player boyandi"); }
        // atmosfer profili: demo profilinin kopyası (demo dosyasına dokunmadan) → Akin buradan ayarlar
        const string ap = "Assets/Orman/AtmosferProfil.asset";
        var vol = sc.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Volume>(true)).FirstOrDefault(v => v.isGlobal && v.sharedProfile && AssetDatabase.GetAssetPath(v.sharedProfile).Contains("TerrainDemoScene"));
        if (vol)
        {
            if (!AssetDatabase.LoadAssetAtPath<VolumeProfile>(ap)) AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(vol.sharedProfile), ap);
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ap); vol.gameObject.name = "Atmosfer"; sb.AppendLine("atmosfer volume: " + vol.name + " -> " + ap + " bilesenler: " + string.Join(", ", vol.sharedProfile.components.Select(c => c.name + (c.active ? "" : "(kapali)"))));
        }
        else sb.AppendLine("atmosfer volume bulunamadi (zaten kopya olabilir): " + string.Join(", ", sc.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Volume>(true)).Select(v => v.name + ":" + AssetDatabase.GetAssetPath(v.sharedProfile))));
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc); AssetDatabase.SaveAssets();
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void BobCek()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); GameObject go = null; RenderTexture rt = null;
        try
        {
            var pl = sc.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Transform>(true)).First(t => t.name == "Player");
            var hk = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HavaKontrol>()).First();
            go = new GameObject("VCek"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sc); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = .05f; cam.farClipPlane = 300; cam.fieldOfView = 45; go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            rt = new RenderTexture(960, 540, 24); cam.targetTexture = rt; var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            var c = pl.position + Vector3.up * 1f; var p = c + pl.forward * 3.2f + pl.right * 1.2f + Vector3.up * .3f;
            foreach (var kar in new[] { 0f, .5f })
            {
                hk.karanlik = kar; hk.FlasAyarla(0); go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(c - p));
                cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + $"bob_{kar:F1}.png", tex.EncodeToPNG());
            }
            hk.karanlik = 0; hk.FlasAyarla(0); sb.AppendLine("tamam");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (go) Object.DestroyImmediate(go); if (rt) rt.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    // Arayüz yazılarını sahnede kalıcı oluştur (Play'e basmadan görünsün, elle düzenlenebilsin)
    public static void ArayuzKur()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var ip = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true)).First(t => t.name == "Ipucu");
        TMPro.TextMeshProUGUI Y(string ad, Vector2 capa, Vector2 pivot, Vector2 konum, TMPro.TextAlignmentOptions hiza, string ornek)
        {
            var e = ip.canvas.transform.Find(ad); if (e) Object.DestroyImmediate(e.gameObject);
            var g = new GameObject(ad, typeof(RectTransform)); g.transform.SetParent(ip.canvas.transform, false);
            var rt = (RectTransform)g.transform; rt.anchorMin = rt.anchorMax = capa; rt.pivot = pivot; rt.anchoredPosition = konum; rt.sizeDelta = new Vector2(420, 400);
            var t = g.AddComponent<TMPro.TextMeshProUGUI>(); t.font = ip.font; t.fontSize = 28; t.alignment = hiza; t.color = new Color(1, 1, 1, .92f); t.text = ornek;
            t.outlineWidth = .18f; t.outlineColor = new Color32(0, 0, 0, 200); return t;
        }
        Y("KontrolPanel", new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-30, 0), TMPro.TextAlignmentOptions.Right, "<b>E</b>  Motor\n<b>W</b>  Gaz\n(oyunda dolar)");
        Y("Gorev", new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -60), TMPro.TextAlignmentOptions.TopLeft, "<b>Görev</b>\n(oyunda dolar)");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
        sb.AppendLine("arayuz: " + ip.canvas.name + " kok=" + ip.canvas.transform.root.name + " mod=" + ip.canvas.renderMode);
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void BobSustur()
    {
        var sc = AcOrman(); int n = 0;
        foreach (var dm in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<FlipGameDev.BobCharacterFramework.Dialogue.DialogueManager>(true)).ToArray()) { Object.DestroyImmediate(dm); n++; }
        var ai = (AudioImporter)AssetImporter.GetAtPath("Assets/Orman/AracSes/FenerKlik.wav"); var ss = ai.defaultSampleSettings; ss.loadType = AudioClipLoadType.DecompressOnLoad; ai.defaultSampleSettings = ss; ai.SaveAndReimport();
        foreach (var oa in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<OyunAkisi>(true))) oa.fenerKlik = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Orman/AracSes/FenerKlik.wav");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
        File.WriteAllText(D + "orman.txt", "kaldirilan DialogueManager " + n);
    }
}
public static partial class VOrman
{
    public static void FarCek()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); GameObject go = null; RenderTexture rt = null;
        try
        {
            var arac = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First(); var hk = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HavaKontrol>()).First();
            var t = arac.transform; go = new GameObject("VCek"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sc); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = .05f; cam.farClipPlane = 300; cam.fieldOfView = 62; go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            rt = new RenderTexture(800, 450, 24); cam.targetTexture = rt; var tex = new Texture2D(800, 450, TextureFormat.RGB24, false);
            arac.arac = t.GetComponent<AracKontrol>(); var ak = arac.arac; ak.motorAcik = true; var su = t.Find("Surucu"); if (su) su.gameObject.SetActive(false);
            var tst = File.Exists(D + "far_test.txt") ? File.ReadAllText(D + "far_test.txt").Split(' ').Select(float.Parse).ToArray() : null; if (tst != null) { arac.kisaYogunluk = tst[0]; arac.uzunYogunluk = tst[1]; arac.icOran = tst[2]; }
            var mi = typeof(AracIsik).GetMethod("Uygula", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            void Cek(string ad, AracIsik.Far f, Vector3 kp, Vector3 bak) { hk.karanlik = .9f; hk.FlasAyarla(0); arac.far = f; mi.Invoke(arac, null); var p = t.TransformPoint(kp); go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(t.TransformPoint(bak) - p)); cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 800, 450), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + "far_" + ad + ".png", tex.EncodeToPNG()); }
            Cek("0_kapali", AracIsik.Far.Kapali, new Vector3(0, 2.6f, -2.5f), new Vector3(0, .3f, 25)); Cek("1_kisa", AracIsik.Far.Kisa, new Vector3(0, 2.6f, -2.5f), new Vector3(0, .3f, 25)); Cek("2_uzun", AracIsik.Far.Uzun, new Vector3(0, 2.6f, -2.5f), new Vector3(0, .3f, 25));
            Cek("3_arka", AracIsik.Far.Kisa, new Vector3(1.5f, 2.2f, -9), new Vector3(0, .6f, 0));
            if (su) su.gameObject.SetActive(true); arac.far = AracIsik.Far.Kapali; ak.motorAcik = false; mi.Invoke(arac, null); hk.karanlik = 0; hk.FlasAyarla(0); sb.AppendLine("tamam");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (go) Object.DestroyImmediate(go); if (rt) rt.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void AynaBul()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var kok = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
        foreach (var r in kok.GetComponentsInChildren<Renderer>(true))
        {
            var n = r.name.ToLower() + "/" + (r.transform.parent ? r.transform.parent.name.ToLower() : "");
            var mats = string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "-"));
            if (n.Contains("mirr") || n.Contains("ayna") || n.Contains("rear") || mats.ToLower().Contains("mirr") || mats.ToLower().Contains("chrome"))
            { var b = r.bounds; sb.AppendLine($"{r.transform.parent?.name}/{r.name} mats={mats} merkez={kok.InverseTransformPoint(b.center):F2} boyut={b.size:F2}"); }
        }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    // Aynalar: dikiz (ön cam üstü), sol ve sağ yan ayna. Ekran = URP Unlit quad, kamera = arkaya bakan küçük kamera.
    public static void AynaKur()
    {
        var sb = new System.Text.StringBuilder(); var pk = PrefabUtility.LoadPrefabContents(AracPrefab); var kok = pk.transform; AracKamera ak = null;
        try {
        var eski = kok.Find("Aynalar"); if (eski) Object.DestroyImmediate(eski.gameObject);
        foreach (var t in kok.GetComponentsInChildren<Transform>(true)) if (t && t.name == "SolAyna") Object.DestroyImmediate(t.gameObject);   // kapıya bağlı eskisi
        var ust = new GameObject("Aynalar").transform; ust.SetParent(kok, false);
        var goz = new Vector3(-.49f, .99f, .26f);
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Orman/Arac/Ayna.mat"); if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(mat, "Assets/Orman/Arac/Ayna.mat"); }
        void Kur(string ad, Vector3 p, Vector2 olcu, Vector2Int px, float yaw, float pitch, float fov, int sira)
        {
            var g = new GameObject(ad).transform; g.SetParent(ust, false); g.localPosition = p;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>()); q.name = "Ekran"; q.transform.SetParent(g, false);
            // ekran sürücünün gözüne bakar (quad'ın ön yüzü -Z yönünde görünür)
            q.transform.rotation = Quaternion.LookRotation(q.transform.position - kok.TransformPoint(goz), kok.up); q.transform.localScale = new Vector3(olcu.x, olcu.y, 1);
            var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var cg = new GameObject("Kamera"); cg.transform.SetParent(g, false); cg.transform.localRotation = Quaternion.Euler(pitch, 180 + yaw, 0);
            var c = cg.AddComponent<Camera>(); c.fieldOfView = fov; c.nearClipPlane = .05f; c.farClipPlane = 140; c.enabled = false; c.allowHDR = false; c.allowMSAA = false;
            cg.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            var a = g.gameObject.AddComponent<Ayna>(); a.cam = c; a.ekran = r; a.aracKamera = ak; a.boyut = px; a.sira = sira;
        }
        Kur("Dikiz", new Vector3(-.01f, 1.12f, .77f), new Vector2(.23f, .062f), new Vector2Int(320, 86), 0, 2, 22, 0);
        Kur("SolAyna", new Vector3(-1.14f, .84f, .80f), new Vector2(.15f, .105f), new Vector2Int(176, 124), 14, 3, 26, 1);
        Kur("SagAyna", new Vector3(1.14f, .84f, .80f), new Vector2(.15f, .105f), new Vector2Int(176, 124), -14, 3, 26, 1);
        AynaYerles(kok, ust, goz);
        sb.AppendLine(SolAynaKapiya(kok));
        // dörtlü düğmesi: orta konsol, ekranın altı; kırmızı yanıp söner (AracIsik)
        var eskiD = kok.Find("DortluDugme"); if (eskiD) Object.DestroyImmediate(eskiD.gameObject);
        var dd = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(dd.GetComponent<Collider>()); dd.name = "DortluDugme"; dd.transform.SetParent(kok, false);
        dd.transform.localPosition = new Vector3(.043f, .721f, .925f); dd.transform.rotation = Quaternion.LookRotation(dd.transform.position - kok.TransformPoint(goz), kok.up); dd.transform.localScale = new Vector3(.034f, .017f, .008f);
        var dm = AssetDatabase.LoadAssetAtPath<Material>("Assets/Orman/Arac/DortluDugme.mat"); if (!dm) { dm = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(dm, "Assets/Orman/Arac/DortluDugme.mat"); }
        dm.SetColor("_BaseColor", new Color(.35f, .02f, .02f)); dm.SetFloat("_Smoothness", .7f); dm.EnableKeyword("_EMISSION"); dm.SetColor("_EmissionColor", Color.black); dm.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; EditorUtility.SetDirty(dm);
        var ddr = dd.GetComponent<MeshRenderer>(); ddr.sharedMaterial = dm; ddr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var aiK = kok.GetComponent<AracIsik>(); if (aiK) aiK.dortluDugme = ddr;
        PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab); sb.AppendLine("aynalar + dortlu dugmesi kuruldu");
        } catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { PrefabUtility.UnloadPrefabContents(pk); }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void AynaCek()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); GameObject go = null; RenderTexture rt = null; var rts = new System.Collections.Generic.List<RenderTexture>();
        try
        {
            var arac = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First(); var t = arac.transform;
            var hk = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HavaKontrol>()).First(); hk.karanlik = .25f; hk.FlasAyarla(0);
            var su = t.Find("Surucu");
            foreach (var a in t.GetComponentsInChildren<Ayna>(true))
            {
                var r = new RenderTexture(a.boyut.x, a.boyut.y, 16); rts.Add(r); a.cam.targetTexture = r; var m = new Material(a.ekran.sharedMaterial); m.SetTexture("_BaseMap", r); m.SetTextureScale("_BaseMap", new Vector2(-1, 1)); m.SetTextureOffset("_BaseMap", new Vector2(1, 0)); a.ekran.sharedMaterial = m;
                if (su) su.gameObject.SetActive(false); a.cam.Render(); if (su) su.gameObject.SetActive(true);
                RenderTexture.active = r; var tx = new Texture2D(r.width, r.height, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, r.width, r.height), 0, 0); tx.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + "aynart_" + a.name + ".png", tx.EncodeToPNG());
            }
            go = new GameObject("VCek"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sc); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = .02f; cam.farClipPlane = 300; cam.fieldOfView = 60; go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            rt = new RenderTexture(800, 450, 24); cam.targetTexture = rt; var tex = new Texture2D(800, 450, TextureFormat.RGB24, false);
            var goz = t.TransformPoint(new Vector3(-.49f, .99f, .26f));
            void Cek(string ad, Vector3 hedefYerel) { var h = t.TransformPoint(hedefYerel); go.transform.SetPositionAndRotation(goz, Quaternion.LookRotation(h - goz, t.up)); cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 800, 450), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + "ayna_" + ad + ".png", tex.EncodeToPNG()); }
            if (su) su.gameObject.SetActive(false);
            Cek("0_dikiz", new Vector3(-.01f, 1.12f, .77f)); Cek("1_sol", new Vector3(-1.14f, .84f, .80f)); Cek("2_sag", new Vector3(1.14f, .84f, .80f));
            if (su) su.gameObject.SetActive(true);
            foreach (var a in t.GetComponentsInChildren<Ayna>(true)) { a.cam.targetTexture = null; a.ekran.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Orman/Arac/Ayna.mat"); }
            hk.karanlik = 0; hk.FlasAyarla(0); sb.AppendLine("tamam");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (go) Object.DestroyImmediate(go); if (rt) rt.Release(); foreach (var r in rts) r.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void FarParcaBul()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var kok = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
        foreach (var r in kok.GetComponentsInChildren<Renderer>(true))
        {
            var lp = kok.InverseTransformPoint(r.bounds.center); if (lp.z < 1.9f) continue;
            sb.AppendLine($"{r.transform.parent?.name}/{r.name} mats={string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "-"))} merkez={lp:F2} boyut={r.bounds.size:F2}");
        }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void KonsolBul()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var kok = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
        foreach (var r in kok.GetComponentsInChildren<Renderer>(true))
        {
            var lp = kok.InverseTransformPoint(r.bounds.center); var bs = r.bounds.size;
            var n = (r.transform.parent ? r.transform.parent.name : "") + "/" + r.name; var mats = string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "-"));
            if ((Mathf.Abs(lp.x) < .5f && lp.z > .3f && lp.z < 1.3f && lp.y > .3f && lp.y < 1.1f && bs.magnitude < .6f) || (n + mats).ToLower().Contains("hazard") || (n + mats).ToLower().Contains("button") || (n + mats).ToLower().Contains("seat"))
                sb.AppendLine($"{n} mats={mats} merkez={lp:F2} boyut={bs:F2}");
        }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    // gözden iki görüntü: orta konsol ve yolcu koltuğu (üzerinde ölçek ızgarası için küçük işaret küreleri)
    public static void KonsolCek()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); GameObject go = null; RenderTexture rt = null; var gecici = new System.Collections.Generic.List<Object>();
        try
        {
            var t = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform; var su = t.Find("Surucu");
            if (su) su.gameObject.SetActive(false);
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh && !mf.GetComponent<Collider>()) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; gecici.Add(mc); }
            Physics.SyncTransforms();
            go = new GameObject("VCek"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sc); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = .02f; cam.fieldOfView = 60; go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            rt = new RenderTexture(800, 450, 24); cam.targetTexture = rt; var tex = new Texture2D(800, 450, TextureFormat.RGB24, false);
            var goz = t.TransformPoint(new Vector3(-.49f, .99f, .26f));
            void Bak(Vector3 h) { go.transform.SetPositionAndRotation(goz, Quaternion.LookRotation(t.TransformPoint(h) - goz, t.up)); }
            void Vur(string ad, float px, float py)
            {
                // ışın boyunca farklı derinliklerde renkli küreler: görünen en derin küre = yüzey
                for (int k = 0; k < 8; k++)
                {
                    float dd = .45f + k * .07f; var ray = cam.ScreenPointToRay(new Vector3(px + k * 9, 450 - py, 0)); var p = ray.GetPoint(dd);
                    var s = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(s.GetComponent<Collider>()); s.transform.position = p; s.transform.localScale = Vector3.one * .012f * dd;
                    var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor", Color.HSVToRGB(k / 8f, 1, 1)); s.GetComponent<Renderer>().sharedMaterial = m; gecici.Add(s);
                    var lp = t.InverseTransformPoint(p); sb.AppendLine($"{ad} k={k} d={dd:F2} yerel={lp.x:F3},{lp.y:F3},{lp.z:F3}");
                }
            }
            void Cek(string ad) { cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 800, 450), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + "konsol_" + ad + ".png", tex.EncodeToPNG()); }
            Bak(new Vector3(0, .7f, .95f)); Vur("konsol", 420, 215); Cek("0_orta");
            Bak(new Vector3(.45f, .3f, .15f)); for (int k = 0; k < 8; k++) { var s = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(s.GetComponent<Collider>()); s.transform.position = t.TransformPoint(new Vector3(.45f + (k % 2) * .06f, .05f + k * .06f, .2f)); s.transform.localScale = Vector3.one * .025f; var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor", Color.HSVToRGB(k / 8f, 1, 1)); s.GetComponent<Renderer>().sharedMaterial = m; gecici.Add(s); }
            Bak(new Vector3(.48f, .25f, .2f)); Cek("1_koltuk");
            sb.AppendLine("tamam");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { foreach (var o in gecici) if (o is Component c) Object.DestroyImmediate(c); else if (o is GameObject g) Object.DestroyImmediate(g);
            var tt = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).FirstOrDefault(); var su2 = tt ? tt.transform.Find("Surucu") : null; if (su2) su2.gameObject.SetActive(true);
            if (go) Object.DestroyImmediate(go); if (rt) rt.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void AynaOku()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var kok = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
        foreach (var a in kok.GetComponentsInChildren<Ayna>(true))
        {
            var e = a.ekran.transform; var c = a.cam.transform;
            sb.AppendLine($"SAHNE {a.name}: kok lp={a.transform.localPosition:F4} lr={a.transform.localEulerAngles:F2} ls={a.transform.localScale:F3} | ekran lp={e.localPosition:F4} lr={e.localEulerAngles:F2} ls={e.localScale:F4} | kamera lp={c.localPosition:F4} lr={c.localEulerAngles:F2} fov={a.cam.fieldOfView} boyut={a.boyut}");
        }
        var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        foreach (var a in pk.GetComponentsInChildren<Ayna>(true)) { var e = a.ekran.transform; sb.AppendLine($"PREFAB {a.name}: kok lp={a.transform.localPosition:F4} ekran lp={e.localPosition:F4} lr={e.localEulerAngles:F2} ls={e.localScale:F4} kamera lr={a.cam.transform.localEulerAngles:F2}"); }
        PrefabUtility.UnloadPrefabContents(pk);
        var mods = PrefabUtility.GetPropertyModifications(kok.gameObject); if (mods != null) foreach (var m in mods.Where(m => m.target && (m.target.name.Contains("Ayna") || m.target.name == "Dikiz" || m.target.name == "Ekran" || m.target.name == "Kamera"))) sb.AppendLine($"OVERRIDE {m.target.name} {m.propertyPath}={m.value}");
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    // yan ayna gövdesi: |x|>0.95, y .6-1.1, z .5-1.2 bölgesindeki köşeler; alt mesh/malzeme başına sınırlar
    public static void AynaCamOlc()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var kok = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
        foreach (var mf in kok.GetComponentsInChildren<MeshFilter>(true))
        {
            var m = mf.sharedMesh; if (!m || mf.transform.IsChildOf(kok.Find("Aynalar") ?? mf.transform.parent) && mf.name == "Ekran") continue;
            if (!m.isReadable) { sb.AppendLine("okunamaz " + mf.name); continue; }
            var v = m.vertices; var r = mf.GetComponent<Renderer>(); var mats = r ? r.sharedMaterials : new Material[0];
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var idx = m.GetTriangles(s); var mn = Vector3.one * 99; var mx = -mn; int n = 0; Vector3 nt = Vector3.zero;
                for (int i = 0; i < idx.Length; i += 3)
                {
                    var a = kok.InverseTransformPoint(mf.transform.TransformPoint(v[idx[i]])); var b = kok.InverseTransformPoint(mf.transform.TransformPoint(v[idx[i + 1]])); var c = kok.InverseTransformPoint(mf.transform.TransformPoint(v[idx[i + 2]]));
                    var o = (a + b + c) / 3; if (Mathf.Abs(o.x) < .95f || o.y < .6f || o.y > 1.15f || o.z < .45f || o.z > 1.25f) continue;
                    mn = Vector3.Min(mn, Vector3.Min(a, Vector3.Min(b, c))); mx = Vector3.Max(mx, Vector3.Max(a, Vector3.Max(b, c))); n++; nt += Vector3.Cross(b - a, c - a);
                }
                if (n > 0) sb.AppendLine($"{mf.transform.parent?.name}/{mf.name} sub{s} {(s < mats.Length && mats[s] ? mats[s].name : "-")} ucgen={n} min={mn:F3} max={mx:F3} ortNormal={nt.normalized:F2}");
            }
        }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}

public static partial class VOrman
{
    // Dikiz: Akin'in sahnede verdiği yer/açı. Yan aynalar: modeldeki ayna camı (chrome alt mesh) ölçüsüne oturur,
    // kamera sürücünün bakışının camdan yansıdığı yöne bakar.
    static void AynaYerles(Transform kok, Transform ust, Vector3 goz)
    {
        var dk = ust.Find("Dikiz");
        if (dk) { dk.localPosition = new Vector3(-.0127f, 1.135f, .8082f); dk.localRotation = new Quaternion(.10106946f, -.2000006f, -.063535824f, .9724957f); dk.localScale = new Vector3(1.3f, 1f, 1.25f); }
        void Yan(string ad, Vector3 mn, Vector3 mx, Vector3 n)
        {
            var g = ust.Find(ad); if (!g) return; var a = g.GetComponent<Ayna>();
            n = n.normalized; var mer = (mn + mx) / 2 + n * .004f;
            g.localPosition = mer; g.localRotation = Quaternion.identity; g.localScale = Vector3.one;
            var e = a.ekran.transform; e.localPosition = Vector3.zero; e.localRotation = Quaternion.LookRotation(-n, Vector3.up);
            float gen = new Vector2(mx.x - mn.x, mx.z - mn.z).magnitude * .93f, yuk = (mx.y - mn.y) * .9f; e.localScale = new Vector3(gen, yuk, 1);
            var d = (mer - goz).normalized; var r = d - 2 * Vector3.Dot(d, n) * n;
            a.cam.transform.localPosition = n * .02f; a.cam.transform.localRotation = Quaternion.LookRotation(r, Vector3.up);
            a.cam.fieldOfView = 30; a.boyut = new Vector2Int(Mathf.RoundToInt(150 * gen / yuk), 150);
        }
        Yan("SolAyna", new Vector3(-1.209f, .722f, .822f), new Vector3(-1.029f, .931f, .886f), new Vector3(.31f, .04f, -.95f));
        Yan("SagAyna", new Vector3(1.038f, .722f, .816f), new Vector3(1.218f, .931f, .881f), new Vector3(-.31f, .04f, -.95f));
        DikizKamera(kok); YanAynaYon(kok);
    }
    // sahnedeki ayna override'larını geri al (prefab artık doğru değerleri taşıyor)
    public static void AynaOverrideTemizle()
    {
        var sc = AcOrman(); var kok = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform; int n = 0;
        foreach (var a in kok.GetComponentsInChildren<Ayna>(true)) { foreach (var t in new Transform[] { a.transform, a.ekran.transform, a.cam.transform }) { PrefabUtility.RevertObjectOverride(t, InteractionMode.AutomatedAction); n++; } }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
        File.WriteAllText(D + "orman.txt", "override temizlendi " + n);
    }
}
public static partial class VOrman
{
    public static void StopCek()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); GameObject go = null; RenderTexture rt = null;
        try
        {
            var ai = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First(); var t = ai.transform;
            var hk = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HavaKontrol>()).First(); hk.karanlik = .9f; hk.FlasAyarla(0);
            sb.AppendLine($"stopSol={(ai.stopSol ? ai.stopSol.name : "YOK")} tip={ai.stopSol?.type} menzil={ai.stopSol?.range} aci={ai.stopSol?.spotAngle} rot={ai.stopSol?.transform.localEulerAngles} kisik={ai.stopIsikKisik} parlak={ai.stopIsikParlak} renderMode={ai.stopSol?.renderMode} cullingMask={ai.stopSol?.cullingMask}");
            sb.AppendLine("stopLambalar=" + (ai.stopLambalar == null ? "null" : ai.stopLambalar.Length.ToString()));
            go = new GameObject("VCek"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sc); var cam = go.AddComponent<Camera>(); cam.farClipPlane = 200; go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            rt = new RenderTexture(800, 450, 24); cam.targetTexture = rt; var tex = new Texture2D(800, 450, TextureFormat.RGB24, false);
            var p = t.TransformPoint(new Vector3(1.8f, 2.4f, -8)); go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(t.TransformPoint(new Vector3(0, 0, -2)) - p));
            void Cek(string ad) { cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 800, 450), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + "stop_" + ad + ".png", tex.EncodeToPNG()); }
            foreach (var l in t.GetComponentsInChildren<Light>(true)) l.enabled = false;
            Cek("0_hepsi_kapali");
            foreach (var l in new[] { ai.stopSol, ai.stopSag }) { l.enabled = true; l.intensity = ai.stopIsikParlak; }
            Cek("1_stop_parlak");
            foreach (var l in new[] { ai.farSol, ai.farSag }) { l.enabled = true; l.intensity = 1400; }
            Cek("2_stop_ve_far");
            foreach (var l in t.GetComponentsInChildren<Light>(true)) l.enabled = false;
            hk.karanlik = 0; hk.FlasAyarla(0); sb.AppendLine("tamam");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (go) Object.DestroyImmediate(go); if (rt) rt.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    // Sol ayna sürücü kapısının üstünde: kapı açılınca ekran + kamera kapıyla birlikte döner
    static string SolAynaKapiya(Transform kok)
    {
        var sa = kok.GetComponentInChildren<SurucuAnim>(true); var sol = kok.Find("Aynalar/SolAyna");
        if (!sa || !sa.kapi || !sol) return "sol ayna/kapi bulunamadi";
        sol.SetParent(sa.kapi, true); return "SolAyna -> " + sa.kapi.name;
    }
    // Kapı sesleri (sürücü kapısı) + sol aynayı kapıya bağla
    public static void KapiKur()
    {
        var sb = new System.Text.StringBuilder(); var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var kok = pk.transform; var sa = kok.GetComponentInChildren<SurucuAnim>(true);
            if (!sa || !sa.kapi) { sb.AppendLine("SurucuAnim/kapi yok"); return; }
            var eskiS = sa.kapi.Find("KapiSes"); if (eskiS) Object.DestroyImmediate(eskiS.gameObject);
            var g = new GameObject("KapiSes"); g.transform.SetParent(sa.kapi, false);
            // kapı kilidi kapının arka ucunda: menteşeden ~0.9 m geri
            g.transform.position = kok.TransformPoint(new Vector3(-.95f, .9f, -.3f));
            var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = .85f; a.rolloffMode = AudioRolloffMode.Logarithmic; a.minDistance = 1.5f; a.maxDistance = 25; a.dopplerLevel = 0;
            sa.kapiSes = a;
            sa.kapiAcKlip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Orman/AracSes/KapiAc.wav");
            sa.kapiKapaKlip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Orman/AracSes/KapiKapa.wav");
            sb.AppendLine($"kapi: {sa.kapi.name}, ac={(sa.kapiAcKlip ? "ok" : "YOK")}, kapa={(sa.kapiKapaKlip ? "ok" : "YOK")}");
            if (!kok.Find("Aynalar/SolAyna") && sa.kapi.Find("SolAyna")) sb.AppendLine("SolAyna zaten kapida"); else sb.AppendLine(SolAynaKapiya(kok));
            PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { PrefabUtility.UnloadPrefabContents(pk); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    // Kapı kapalı / açık: sol ayna dışarıdan, kapıyla birlikte mi?
    public static void KapiCek()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); GameObject go = null; RenderTexture rt = null; var rts = new System.Collections.Generic.List<RenderTexture>(); SurucuAnim sa = null;
        try
        {
            var t = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
            var hk = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HavaKontrol>()).First(); hk.karanlik = .25f; hk.FlasAyarla(0);
            sa = t.GetComponentInChildren<SurucuAnim>(true); var sesS = sa.kapiSes; sa.kapiSes = null;
            if (PrefabUtility.IsPartOfPrefabInstance(sa.kapi)) PrefabUtility.RevertObjectOverride(sa.kapi, InteractionMode.AutomatedAction);
            sb.AppendLine("kapi yerel donus " + sa.kapi.localRotation + " gecerli=" + (Quaternion.Dot(sa.kapi.localRotation, sa.kapi.localRotation) > .9f));
            foreach (var a in t.GetComponentsInChildren<Ayna>(true)) { var r = new RenderTexture(a.boyut.x, a.boyut.y, 16); rts.Add(r); a.cam.targetTexture = r; var m = new Material(a.ekran.sharedMaterial); m.SetTexture("_BaseMap", r); m.SetTextureScale("_BaseMap", new Vector2(-1, 1)); m.SetTextureOffset("_BaseMap", new Vector2(1, 0)); a.ekran.sharedMaterial = m; }
            go = new GameObject("VCek"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sc); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = .02f; cam.farClipPlane = 300; cam.fieldOfView = 50; go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            rt = new RenderTexture(800, 450, 24); cam.targetTexture = rt; var tex = new Texture2D(800, 450, TextureFormat.RGB24, false);
            var ilk = sa.kapi.localRotation;   // düzenleyicide Awake çalışmadığı için Kapi() yerine elle döndür
            foreach (var (ad, ac) in new[] { ("kapali", 0f), ("acik", 1f), ("yari", .5f) })
            {
                sa.kapi.localRotation = ilk * Quaternion.Euler(0, sa.kapiAci * ac, 0); foreach (var a in t.GetComponentsInChildren<Ayna>(true)) a.cam.Render();
                var g0 = t.TransformPoint(new Vector3(-2.6f, 1.35f, 2.4f)); var h = t.TransformPoint(new Vector3(-1.3f, .85f, .5f));
                go.transform.SetPositionAndRotation(g0, Quaternion.LookRotation(h - g0, t.up)); cam.Render(); cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 800, 450), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + "kapi_" + ad + ".png", tex.EncodeToPNG());
            }
            sa.kapi.localRotation = ilk; sa.kapiSes = sesS;
            foreach (var a in t.GetComponentsInChildren<Ayna>(true)) { a.cam.targetTexture = null; a.ekran.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Orman/Arac/Ayna.mat"); }
            hk.karanlik = 0; hk.FlasAyarla(0); sb.AppendLine("tamam");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (go) Object.DestroyImmediate(go); if (rt) rt.Release(); foreach (var r in rts) r.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    // Sol ayna camı bölgesindeki köşeler kapı (KapiMentese) altında mı, gövdede mi?
    public static void AynaKapiOlc()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var kok = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform; var sa = kok.GetComponentInChildren<SurucuAnim>(true);
        var kutu = new Bounds(); kutu.SetMinMax(new Vector3(-1.26f, .68f, .70f), new Vector3(-.98f, .98f, .95f));
        int kapida = 0, govdede = 0;
        foreach (var mf in kok.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.name == "Ekran" || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue;
            int n = 0; foreach (var v in mf.sharedMesh.vertices) if (kutu.Contains(kok.InverseTransformPoint(mf.transform.TransformPoint(v)))) n++;
            if (n == 0) continue; bool k = mf.transform.IsChildOf(sa.kapi); if (k) kapida += n; else govdede += n;
            sb.AppendLine($"{mf.name} ({mf.transform.parent?.name}) koseler={n} kapida={k}");
        }
        sb.AppendLine($"toplam kapida={kapida} govdede={govdede}; SolAyna ebeveyn={kok.GetComponentsInChildren<Ayna>(true).First(a => a.name == "SolAyna").transform.parent.name}");
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void LambaOku()
    {
        var sb = new System.Text.StringBuilder(); var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var kok = pk.transform; var ai = kok.GetComponent<AracIsik>();
            void Yaz(string ad, Renderer[] rs) { if (rs == null) { sb.AppendLine(ad + ": yok"); return; } foreach (var r in rs) if (r) { var b = r.bounds; sb.AppendLine($"{ad}: {r.name} ({r.transform.parent?.name}) merkez={kok.InverseTransformPoint(b.center).ToString("F3")} boyut={b.size.ToString("F3")} mat={string.Join(",", r.sharedMaterials.Select(m => m ? m.name + "/" + m.shader.name : "-"))}"); } }
            Yaz("far", ai.farLambalar); Yaz("stop", ai.stopLambalar); Yaz("sinyal", ai.sinyaller);
            foreach (var l in new[] { ai.farSol, ai.farSag, ai.stopSol, ai.stopSag }) if (l) sb.AppendLine($"isik {l.name} poz={kok.InverseTransformPoint(l.transform.position).ToString("F2")} {l.type} yog={l.intensity} menzil={l.range}");
            if (ai.dortluIsiklar != null) foreach (var l in ai.dortluIsiklar) if (l) sb.AppendLine($"dortlu {l.name} poz={kok.InverseTransformPoint(l.transform.position).ToString("F2")} {l.type} yog={l.intensity} menzil={l.range} renk={l.color}");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { PrefabUtility.UnloadPrefabContents(pk); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    // Lamba hâlesi malzemesi + güçlü stop/far camı + dörtlü ışığı (prefab)
    public static void HaleKur()
    {
        var sb = new System.Text.StringBuilder();
        const string tp = "Assets/Orman/Isik/Hale.png", mp = "Assets/Orman/Isik/Hale.mat";
        var ti = (TextureImporter)AssetImporter.GetAtPath(tp); if (ti.alphaIsTransparency == false || ti.mipmapEnabled == false) { ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport(); }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(mp); if (!mat) { mat = new Material(Shader.Find("LFN/Hale")); AssetDatabase.CreateAsset(mat, mp); }
        mat.shader = Shader.Find("LFN/Hale"); mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tp)); mat.SetColor("_BaseColor", Color.white); mat.enableInstancing = true; EditorUtility.SetDirty(mat);
        var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var ai = pk.GetComponent<AracIsik>(); ai.haleMat = mat; ai.haleStop = .9f;
            ai.stopKisik = 3f; ai.stopParlak = 9f; ai.stopIsikKisik = 30f; ai.stopIsikParlak = 80f; ai.farLambaKisa = 14; ai.farLambaUzun = 24;
            foreach (var l in new[] { ai.stopSol, ai.stopSag }) if (l) { l.range = 12; l.spotAngle = 150; l.innerSpotAngle = 70; }
            // lamba malzemelerinde ışıma kapalıydı: MPB ile verilen _EmissionColor etkisizdi
            int ac = 0; var hepsi = new System.Collections.Generic.List<Renderer>();
            foreach (var rs in new[] { ai.farLambalar, ai.stopLambalar, ai.sinyaller, ai.gostergeler }) if (rs != null) hepsi.AddRange(rs);
            if (ai.dortluDugme) hepsi.Add(ai.dortluDugme);
            foreach (var r in hepsi) if (r) foreach (var m in r.sharedMaterials) if (m && !m.IsKeywordEnabled("_EMISSION")) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; if (m.GetColor("_EmissionColor").maxColorComponent <= 0) m.SetColor("_EmissionColor", Color.black); EditorUtility.SetDirty(m); ac++; }
            sb.AppendLine("isima acilan malzeme: " + ac);
            PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab); sb.AppendLine("hale kuruldu, shader=" + mat.shader.name + " destek=" + mat.shader.isSupported);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { PrefabUtility.UnloadPrefabContents(pk); AssetDatabase.SaveAssets(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    // Orta konsol / gösterge üstü yüzeyi: x -.2..+.3, z .55..1.15 arası her 2 cm'de en üst köşe
    public static void KonsolUst()
    {
        var sb = new System.Text.StringBuilder(); var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var kok = pk.transform; var tepe = new System.Collections.Generic.Dictionary<(int, int), (float y, string ad)>();
            foreach (var mf in kok.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || !mf.sharedMesh.isReadable || mf.name == "Ekran" || mf.name == "DortluDugme" || mf.name.StartsWith("Hale")) continue;
                if (mf.GetComponentInParent<Ayna>()) continue;
                foreach (var x in mf.sharedMesh.vertices)
                {
                    var p = kok.InverseTransformPoint(mf.transform.TransformPoint(x)); if (p.x < -.2f || p.x > .3f || p.z < .55f || p.z > 1.15f || p.y < .6f || p.y > 1.05f) continue;
                    var k = (Mathf.FloorToInt(p.x / .1f), Mathf.FloorToInt(p.z / .04f)); if (!tepe.TryGetValue(k, out var o) || p.y > o.y) tepe[k] = (p.y, mf.transform.parent ? mf.transform.parent.name : mf.name);
                }
            }
            foreach (var g in tepe.OrderBy(q => q.Key.Item1).ThenBy(q => q.Key.Item2)) sb.AppendLine($"x={g.Key.Item1 * .1f:F1} z={g.Key.Item2 * .04f:F2} ust y={g.Value.y:F3} ({g.Value.ad})");
        }
        finally { PrefabUtility.UnloadPrefabContents(pk); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static Vector3 FenerYer = new Vector3(.005f, .878f, 1.025f), FenerAci = new Vector3(-3, 52, 0);
    // fener modeli: yakın plan (lens yönü kırmızı çubukla) + sürücü gözünden konsol üstünde
    public static void FenerCek()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); GameObject go = null, f = null, cubuk = null; RenderTexture rt = null;
        try
        {
            var t = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
            var hk = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HavaKontrol>()).First(); hk.karanlik = 0; hk.FlasAyarla(0);
            f = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Orman/Fener/FenerModel.prefab"));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(f, sc);
            f.transform.SetParent(t, false); f.transform.localPosition = FenerYer; f.transform.localEulerAngles = FenerAci;
            cubuk = GameObject.CreatePrimitive(PrimitiveType.Cube); cubuk.SetActive(false); cubuk.transform.SetParent(f.transform, false); cubuk.transform.localPosition = new Vector3(0, 0, .16f); cubuk.transform.localScale = new Vector3(.005f, .005f, .12f);
            var cm = new Material(Shader.Find("Universal Render Pipeline/Unlit")); cm.SetColor("_BaseColor", Color.red); cubuk.GetComponent<Renderer>().sharedMaterial = cm;
            go = new GameObject("VCek"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sc); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = .01f; cam.farClipPlane = 50; cam.fieldOfView = 50; go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            rt = new RenderTexture(800, 450, 24); cam.targetTexture = rt; var tex = new Texture2D(800, 450, TextureFormat.RGB24, false);
            void Cek(string ad, Vector3 g, Vector3 h, float fov) { cam.fieldOfView = fov; var gw = t.TransformPoint(g); go.transform.SetPositionAndRotation(gw, Quaternion.LookRotation(t.TransformPoint(h) - gw, t.up)); cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 800, 450), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + "fener_" + ad + ".png", tex.EncodeToPNG()); }
            var su = t.Find("Surucu"); if (su) su.gameObject.SetActive(false);
            Cek("0_yakin", FenerYer + new Vector3(-.12f, .14f, -.25f), FenerYer, 40);
            Cek("1_surucu", new Vector3(-.49f, .99f, .26f), FenerYer + new Vector3(-.05f, -.08f, 0), 60);
            { var dd = t.Find("DortluDugme"); var u = t.Find("DortluUcgen"); if (u) { var ur = u.GetComponent<Renderer>(); var mpb = new MaterialPropertyBlock(); ur.GetPropertyBlock(mpb); mpb.SetColor("_EmissionColor", new Color(1f, .04f, .02f) * 6); ur.SetPropertyBlock(mpb); }
              if (dd) sb.AppendLine("dugme yerel=" + t.InverseTransformPoint(dd.position).ToString("F3") + " ucgen=" + (u ? t.InverseTransformPoint(u.position).ToString("F3") + " olcek=" + u.lossyScale.ToString("F3") : "yok"));
              Cek("2_dugme", new Vector3(-.49f, .99f, .26f), t.InverseTransformPoint(dd.position), 7); if (u) u.GetComponent<Renderer>().SetPropertyBlock(null); }
            if (su) su.gameObject.SetActive(true);
            sb.AppendLine("tamam");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (go) Object.DestroyImmediate(go); if (f) Object.DestroyImmediate(f); if (rt) rt.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    // tavan (araç içi): x -.15..15, z -1.2..0.6 arası y>1.05 olan en alçak köşe; arka cam: y 1.0-1.3 arası en arkadaki kabin köşesi
    public static void TavanOlc()
    {
        var sb = new System.Text.StringBuilder(); var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var kok = pk.transform; var tavan = new System.Collections.Generic.SortedDictionary<int, float>(); var arka = new System.Collections.Generic.SortedDictionary<int, float>();
            foreach (var mf in kok.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || !mf.sharedMesh.isReadable || mf.GetComponentInParent<Ayna>() || mf.name.StartsWith("Hale")) continue;
                foreach (var x in mf.sharedMesh.vertices)
                {
                    var p = kok.InverseTransformPoint(mf.transform.TransformPoint(x));
                    if (Mathf.Abs(p.x) < .15f && p.z > -1.4f && p.z < .6f && p.y > 1.05f && p.y < 1.8f) { int k = Mathf.FloorToInt(p.z / .1f); if (!tavan.TryGetValue(k, out var o) || p.y < o) tavan[k] = p.y; }
                    if (Mathf.Abs(p.x) < .3f && p.y > 1.0f && p.y < 1.35f && p.z < 0 && p.z > -2.2f) { int k = Mathf.FloorToInt(p.y / .05f); if (!arka.TryGetValue(k, out var o) || p.z > o) arka[k] = p.z; }
                }
            }
            foreach (var t in tavan) sb.AppendLine($"tavan z={t.Key * .1f:F1} y={t.Value:F3}");
            foreach (var t in arka) sb.AppendLine($"arka y={t.Key * .05f:F2} enArka z={t.Value:F3}");
        }
        finally { PrefabUtility.UnloadPrefabContents(pk); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    // içi boş üçgen (dörtlü ikaz simgesi), XY düzleminde, -Z yüzü öne; kalınlık z
    static Mesh UcgenHalka(float r, float oran, float z)
    {
        var v = new System.Collections.Generic.List<Vector3>(); var tr = new System.Collections.Generic.List<int>();
        Vector3 K(int i, float rr) { float a = Mathf.PI / 2 + i * 2 * Mathf.PI / 3; return new Vector3(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr - rr * .2f, 0); }
        for (int i = 0; i < 3; i++)
        {
            int j = (i + 1) % 3; var o0 = K(i, r); var o1 = K(j, r); var i0 = K(i, r * oran); var i1 = K(j, r * oran);
            foreach (float zz in new[] { -z / 2, z / 2 })
            {
                int b = v.Count; var d = new Vector3(0, 0, zz); v.AddRange(new[] { o0 + d, o1 + d, i1 + d, i0 + d });
                if (zz < 0) tr.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); else tr.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            }
            // dış kenar
            int c = v.Count; v.AddRange(new[] { o0 + new Vector3(0, 0, -z / 2), o1 + new Vector3(0, 0, -z / 2), o1 + new Vector3(0, 0, z / 2), o0 + new Vector3(0, 0, z / 2) }); tr.AddRange(new[] { c, c + 2, c + 1, c, c + 3, c + 2 });
        }
        // iki yüzlü: sarım yönünden bağımsız görünsün
        int n0 = v.Count; v.AddRange(v.ToArray()); int tn = tr.Count; for (int i = 0; i < tn; i += 3) { tr.Add(tr[i] + n0); tr.Add(tr[i + 2] + n0); tr.Add(tr[i + 1] + n0); }
        var m = new Mesh { name = "DortluUcgen" }; m.SetVertices(v); m.SetTriangles(tr, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }

    public static void AracEkler()
    {
        var sb = new System.Text.StringBuilder();
        // sahnede Akin'in taşıdığı dörtlü düğmesi yerini oku (prefaba yazılacak)
        Vector3? dP = null; Quaternion dR = Quaternion.identity; Vector3 dS = Vector3.one;
        { var sc0 = AcOrman(); var ar = sc0.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).FirstOrDefault(); var d0 = ar ? ar.transform.Find("DortluDugme") : null;
          if (d0) { dP = d0.localPosition; dR = d0.localRotation; dS = d0.localScale; sb.AppendLine("sahne dugme " + dP.Value.ToString("F4") + " " + dR.eulerAngles.ToString("F1") + " " + dS.ToString("F4")); } }
        var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var kok = pk.transform; var ai = kok.GetComponent<AracIsik>(); var goz = new Vector3(-.49f, .99f, .26f);
            // --- dörtlü düğmesi: koyu taban + kırmızı üçgen simge ---
            var dd = kok.Find("DortluDugme");
            if (dd)
            {
                if (dP.HasValue) { dd.localPosition = dP.Value; dd.localRotation = dR; dd.localScale = dS; }
                const string mp = "Assets/Orman/Arac/DortluUcgen.asset"; var eskiM = AssetDatabase.LoadAssetAtPath<Mesh>(mp); if (eskiM) AssetDatabase.DeleteAsset(mp);
                var mesh = UcgenHalka(.5f, .55f, .3f); AssetDatabase.CreateAsset(mesh, mp);
                var taban = dd.GetComponent<MeshRenderer>();
                var tm = AssetDatabase.LoadAssetAtPath<Material>("Assets/Orman/Arac/DortluTaban.mat"); if (!tm) { tm = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(tm, "Assets/Orman/Arac/DortluTaban.mat"); }
                tm.SetColor("_BaseColor", new Color(.05f, .05f, .055f)); tm.SetFloat("_Smoothness", .55f); EditorUtility.SetDirty(tm);
                var simgeMat = taban.sharedMaterial.name == "DortluTaban" ? AssetDatabase.LoadAssetAtPath<Material>("Assets/Orman/Arac/DortluDugme.mat") : taban.sharedMaterial;
                taban.sharedMaterial = tm;
                var es = dd.Find("Ucgen"); if (es) Object.DestroyImmediate(es.gameObject); es = kok.Find("DortluUcgen"); if (es) Object.DestroyImmediate(es.gameObject);
                // simge ayrı nesne (eşit olmayan ölçekli tabanın altında yamulmasın), sürücü gözüne dönük, tabanın önünde
                var u = new GameObject("DortluUcgen"); u.transform.SetParent(kok, false);
                var gozW = kok.TransformPoint(goz); var yon = (dd.position - gozW).normalized;
                // tabanın sürücüye bakan yüzü (yerel -Z) ile paralel, yüzün 1.5 mm önünde
                float yz = Vector3.Dot(dd.forward, yon) > 0 ? -1 : 1; var on = dd.forward * yz;
                u.transform.rotation = Quaternion.LookRotation(-on, dd.up); u.transform.position = dd.position + on * (dd.lossyScale.z * .5f + .0015f); u.transform.localScale = new Vector3(.015f, .015f, .002f);
                u.AddComponent<MeshFilter>().sharedMesh = mesh; var ur = u.AddComponent<MeshRenderer>(); ur.sharedMaterial = simgeMat; ur.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ai.dortluDugme = ur; sb.AppendLine("dortlu dugmesi ucgen");
            }
            // --- geri vites lambaları ---
            Light L(string ad, Vector3 p, Vector3 r, LightType tip, Color c, float menzil, float aci)
            {
                var e = kok.Find(ad); if (e) Object.DestroyImmediate(e.gameObject);
                var g = new GameObject(ad); g.transform.SetParent(kok, false); g.transform.localPosition = p; g.transform.localEulerAngles = r;
                var l = g.AddComponent<Light>(); l.type = tip; l.color = c; l.range = menzil; if (tip == LightType.Spot) { l.spotAngle = aci; l.innerSpotAngle = aci * .45f; } l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel; l.enabled = false; return l;
            }
            ai.geriSol = L("GeriSol", new Vector3(-.75f, .62f, -3.3f), new Vector3(22, 180, 0), LightType.Spot, new Color(1f, .98f, .95f), 11, 125);
            ai.geriSag = L("GeriSag", new Vector3(.75f, .62f, -3.3f), new Vector3(22, 180, 0), LightType.Spot, new Color(1f, .98f, .95f), 11, 125);
            ai.geriYog = 25;
            // --- iç aydınlatma: tavan lambası ---
            ai.icIsik = L("IcIsik", new Vector3(0, 1.33f, -.05f), Vector3.zero, LightType.Point, new Color(1f, .9f, .75f), 3f, 0); ai.icYog = 2.6f;
            var eL = kok.Find("IcLamba"); if (eL) Object.DestroyImmediate(eL.gameObject);
            var lq = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(lq.GetComponent<Collider>()); lq.name = "IcLamba"; lq.transform.SetParent(kok, false);
            lq.transform.localPosition = new Vector3(0, 1.372f, -.05f); lq.transform.localScale = new Vector3(.16f, .012f, .07f);
            var lm = AssetDatabase.LoadAssetAtPath<Material>("Assets/Orman/Arac/IcLamba.mat"); if (!lm) { lm = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(lm, "Assets/Orman/Arac/IcLamba.mat"); }
            lm.SetColor("_BaseColor", new Color(.25f, .24f, .22f)); EditorUtility.SetDirty(lm);
            var lr = lq.GetComponent<MeshRenderer>(); lr.sharedMaterial = lm; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; ai.icLamba = lr;
            ai.surucu = kok.GetComponentInChildren<SurucuAnim>(true);
            sb.AppendLine("geri lambasi + ic isik kuruldu, surucu=" + (ai.surucu ? "ok" : "YOK"));
            // --- dikiz: kamera gövdeden bağımsız, tam arkaya ve hafif aşağı; arka koltuklar kırpılır ---
            DikizKamera(kok); sb.AppendLine("dikiz kamera ayarlandi");
            PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { PrefabUtility.UnloadPrefabContents(pk); AssetDatabase.SaveAssets(); }
        // sahne: OyunAkisi fener modeli
        var sc = AcOrman(); var oa = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<OyunAkisi>(true)).FirstOrDefault();
        { var ar = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).FirstOrDefault(); var d0 = ar ? ar.transform.Find("DortluDugme") : null;
          if (d0 && PrefabUtility.IsPartOfPrefabInstance(d0)) { PrefabUtility.RevertObjectOverride(d0, InteractionMode.AutomatedAction); sb.AppendLine("sahne dugme override geri alindi -> " + d0.localPosition.ToString("F4")); } }
        if (oa) { oa.fenerModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Orman/Fener/FenerModel.prefab"); EditorUtility.SetDirty(oa); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc); sb.AppendLine("OyunAkisi.fenerModel=" + (oa.fenerModel ? "ok" : "YOK")); }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
    // dikiz kamerası arka camın hemen önünde: kabin içi (koltuklar, tavan) görünmez, arka cam + yol görünür
    public static Vector3 DikizKamYer = new Vector3(0, 1.52f, -1.3f); public static float DikizEgim = 7f, DikizFov = 34;
    static void DikizKamera(Transform kok)
    {
        var dk = kok.Find("Aynalar/Dikiz"); if (!dk) return; var a = dk.GetComponent<Ayna>();
        a.cam.transform.SetPositionAndRotation(kok.TransformPoint(DikizKamYer), kok.rotation * Quaternion.Euler(DikizEgim, 180, 0));
        a.cam.fieldOfView = DikizFov; a.cam.nearClipPlane = .05f;
    }
}
public static partial class VOrman
{
    // çamur katmanı yayılımı, CamurAlani yerel ekseninde (z: yol yönü, x: sağ)
    public static void CamurOlc()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var ca = sc.GetRootGameObjects().FirstOrDefault(g => g.name == "CamurAlani"); if (!ca) { File.WriteAllText(D + "orman.txt", "CamurAlani yok"); return; }
        var k = ca.transform; sb.AppendLine("merkez " + k.position.ToString("F2") + " ileri " + k.forward.ToString("F2"));
        var grid = new float[41, 25];
        foreach (var t in Terrain.activeTerrains.Length > 0 ? Terrain.activeTerrains : sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Terrain>()).ToArray())
        {
            var td = t.terrainData; var idx = new System.Collections.Generic.List<int>(); for (int i = 0; i < td.terrainLayers.Length; i++) if (td.terrainLayers[i] && td.terrainLayers[i].name.Contains("Camur")) idx.Add(i);
            if (idx.Count == 0) continue; var al = td.GetAlphamaps(0, 0, td.alphamapWidth, td.alphamapHeight); var o = t.transform.position;
            for (int z = 0; z < 41; z++) for (int x = 0; x < 25; x++)
                {
                    var w = k.TransformPoint(new Vector3((x - 12) * .5f, 0, (z - 20) * .5f)); float u = (w.x - o.x) / td.size.x, v = (w.z - o.z) / td.size.z; if (u < 0 || u >= 1 || v < 0 || v >= 1) continue;
                    int ax = (int)(u * td.alphamapWidth), az = (int)(v * td.alphamapHeight); float s = 0; foreach (var i in idx) s += al[az, ax, i]; grid[z, x] = Mathf.Max(grid[z, x], s);
                }
        }
        for (int z = 40; z >= 0; z--) { sb.Append($"{(z - 20) * .5f,5:F1} "); for (int x = 0; x < 25; x++) sb.Append(" .:-=+*#%@"[Mathf.Clamp((int)(grid[z, x] * 9.99f), 0, 9)]); sb.AppendLine(); }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void CamurKur()
    {
        var sb = new System.Text.StringBuilder();
        const string mp = "Assets/Orman/Arac/CamurTumsek.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mp); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, mp); }
        var ly = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/Orman/Camur_Islak.terrainlayer");
        if (ly) { m.SetTexture("_BaseMap", ly.diffuseTexture); if (ly.normalMapTexture) { m.SetTexture("_BumpMap", ly.normalMapTexture); m.EnableKeyword("_NORMALMAP"); } m.mainTextureScale = new Vector2(.6f, .6f); }
        m.SetColor("_BaseColor", new Color(.6f, .55f, .5f)); m.SetFloat("_Smoothness", .42f); m.SetFloat("_Metallic", 0); EditorUtility.SetDirty(m);
        var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try { var c = pk.GetComponent<AracCamur>(); if (!c) c = pk.AddComponent<AracCamur>(); c.camurMat = m; PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab); sb.AppendLine("AracCamur prefaba eklendi, doku=" + (ly ? ly.diffuseTexture?.name : "YOK")); }
        finally { PrefabUtility.UnloadPrefabContents(pk); AssetDatabase.SaveAssets(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void SicramaMat()
    {
        const string mp = "Assets/Orman/Arac/CamurSicrama.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mp); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Lit")); AssetDatabase.CreateAsset(m, mp); }
        m.shader = Shader.Find("Universal Render Pipeline/Particles/Lit");
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000;
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetFloat("_Smoothness", .55f); m.SetColor("_BaseColor", Color.white); EditorUtility.SetDirty(m);
        var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try { pk.GetComponent<AracCamur>().sicramaMat = m; PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab); }
        finally { PrefabUtility.UnloadPrefabContents(pk); AssetDatabase.SaveAssets(); File.WriteAllText(D + "orman.txt", "sicrama mat: " + m.shader.name); }
    }
}
public static partial class VOrman
{
    public static void FpsBilgi()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var ts = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Terrain>(true)).ToArray();
        sb.AppendLine("arazi sayisi " + ts.Length);
        foreach (var t in ts)
        {
            var td = t.terrainData;
            sb.AppendLine($"{t.name} agac={td.treeInstanceCount} proto={td.treePrototypes.Length} billboard={t.treeBillboardDistance} agacMes={t.treeDistance} crossFade={t.treeCrossFadeLength} maxMesh={t.treeMaximumFullLODCount} detayMes={t.detailObjectDistance} detayYog={t.detailObjectDensity} pixelErr={t.heightmapPixelError} basemap={t.basemapDistance} golge={t.shadowCastingMode} drawInstanced={t.drawInstanced} detailRes={td.detailResolution} perPatch={td.detailResolutionPerPatch}");
        }
        var t0 = ts.FirstOrDefault(x => x.terrainData.treeInstanceCount > 0) ?? ts[0];
        var ad = new System.Collections.Generic.HashSet<string>();
        foreach (var t in ts) foreach (var p in t.terrainData.treePrototypes)
            {
                if (!p.prefab || !ad.Add(p.prefab.name)) continue; var lod = p.prefab.GetComponent<LODGroup>(); var bb = p.prefab.GetComponentInChildren<BillboardRenderer>(true);
                int tri = 0; foreach (var mf in p.prefab.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) tri += mf.sharedMesh.triangles.Length / 3;
                var col = p.prefab.GetComponentInChildren<Collider>(true);
                sb.AppendLine($"  agac {p.prefab.name} lod={(lod ? lod.lodCount + " " + string.Join(",", lod.GetLODs().Select(l => l.screenRelativeTransitionHeight.ToString("F2") + ":" + l.renderers.Length)) : "yok")} billboard={(bb ? "VAR" : "yok")} tri(toplam)={tri} collider={(col ? col.GetType().Name : "yok")} shader={p.prefab.GetComponentInChildren<Renderer>()?.sharedMaterial?.shader.name}");
            }
        foreach (var t in ts) foreach (var (p, i) in t.terrainData.detailPrototypes.Select((p, i) => (p, i)))
            {
                var key = (p.prototype ? p.prototype.name : p.prototypeTexture ? p.prototypeTexture.name : "?") + "_d"; if (!ad.Add(key)) continue;
                var M = t.terrainData.GetDetailLayer(0, 0, t.terrainData.detailResolution, t.terrainData.detailResolution, i); long top = 0; foreach (var v in M) top += v;
                sb.AppendLine($"  detay {key} mesh={p.usePrototypeMesh} instanced={p.useInstancing} yog={p.density} toplam({t.name})={top} boy={p.minHeight:F1}-{p.maxHeight:F1}");
            }
        var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        sb.AppendLine($"kalite={QualitySettings.names[QualitySettings.GetQualityLevel()]} urp={urp?.name} golgeMes={urp?.shadowDistance} kaskad={urp?.shadowCascadeCount} golgeCoz={urp?.mainLightShadowmapResolution} renderScale={urp?.renderScale} msaa={urp?.msaaSampleCount} hdr={urp?.supportsHDR} ekIsik={urp?.maxAdditionalLightsCount} lodBias={QualitySettings.lodBias}");
        foreach (var c in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true))) sb.AppendLine($"kamera {c.name} far={c.farClipPlane} occl={c.useOcclusionCulling}");
        sb.AppendLine($"sis={RenderSettings.fog} mod={RenderSettings.fogMode} yog={RenderSettings.fogDensity} bitis={RenderSettings.fogEndDistance}");
        int go = sc.GetRootGameObjects().Sum(g => g.GetComponentsInChildren<MeshRenderer>(true).Length); sb.AppendLine("sahne MeshRenderer " + go);
        foreach (var g in sc.GetRootGameObjects()) { int n = g.GetComponentsInChildren<MeshRenderer>(true).Length; if (n > 50) sb.AppendLine($"  {g.name}: {n}"); }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void AgacLod()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var t = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Terrain>(true)).First(x => x.name == "Terrain_1_2");
        var say = new int[t.terrainData.treePrototypes.Length]; foreach (var ti in t.terrainData.treeInstances) say[ti.prototypeIndex]++;
        for (int i = 0; i < say.Length; i++)
        {
            var p = t.terrainData.treePrototypes[i].prefab; var lg = p ? p.GetComponent<LODGroup>() : null; sb.Append($"{p?.name} adet={say[i]} fade={(lg ? lg.fadeMode.ToString() : "-")} size={(lg ? lg.size : 0):F1} | ");
            if (lg) foreach (var l in lg.GetLODs()) foreach (var r in l.renderers)
                {
                    if (!r) continue; var mf = r.GetComponent<MeshFilter>(); int tri = mf && mf.sharedMesh ? mf.sharedMesh.triangles.Length / 3 : 0;
                    string sh = r.sharedMaterial ? r.sharedMaterial.shader.name : "-"; int sl = sh.LastIndexOf('/'); if (sl >= 0) sh = sh.Substring(sl + 1);
                    sb.Append("[" + l.screenRelativeTransitionHeight.ToString("F2") + " " + r.name + " tri=" + tri + " mat=" + r.sharedMaterials.Length + " " + sh + "] ");
                }
            sb.AppendLine();
        }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    // FPS: merkez 4 arazinin ağaç/taş prototiplerini LOD'ları mesafeye göre yeniden ayarlanmış kopyalarla değiştir.
    // Ağaç: 3D yakın (LOD0 ~12 m, LOD1 ~30 m, LOD2 ~60 m), ötesi SpeedTree'nin kendi 2D billboard'u. Küçük taşlar 25-35 m'de kaybolur.
    public static float AgacLodBias = .8f, AgacFov = 60;
    static float Esik(float boyut, float mesafe) => Mathf.Clamp(boyut * AgacLodBias / (2 * mesafe * Mathf.Tan(AgacFov * .5f * Mathf.Deg2Rad)), .0005f, .99f);
    public static void AgacOptimize()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); const string kl = "Assets/Orman/AgacOpt";
        if (!AssetDatabase.IsValidFolder(kl)) AssetDatabase.CreateFolder("Assets/Orman", "AgacOpt");
        var merkez = new[] { "Terrain_1_1", "Terrain_1_2", "Terrain_2_1", "Terrain_2_2" };
        var ts = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Terrain>(true)).Where(t => merkez.Contains(t.name)).ToArray();
        var kopya = new System.Collections.Generic.Dictionary<GameObject, GameObject>();
        GameObject Kopya(GameObject asil)
        {
            if (!asil) return asil; if (asil.name.EndsWith("_Opt")) return asil; if (kopya.TryGetValue(asil, out var k)) return k;
            var yol = kl + "/" + asil.name + "_" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asil)).Substring(0, 6) + "_Opt.prefab";
            var ic = Object.Instantiate(asil); ic.name = asil.name;   // model (fbx) ya da prefab: bağsız kopya
            try
            {
                var lg = ic.GetComponent<LODGroup>();
                if (lg)
                {
                    var L = lg.GetLODs(); float s = lg.size; var sonR = L.Length >= 4 && L[L.Length - 1].renderers.Length > 0 ? L[L.Length - 1].renderers[0] : null; var sonMf = sonR ? sonR.GetComponent<MeshFilter>() : null;
                    bool agac = sonMf && sonMf.sharedMesh && sonMf.sharedMesh.triangles.Length / 3 <= 64;
                    float[] mes;
                    if (agac) mes = L.Length == 4 ? new[] { 12f, 30f, 60f, 4000f } : null;
                    else if (s < 1.5f) { float son = s < 1f ? 25 : 35; mes = Enumerable.Range(1, L.Length).Select(i => son * i / L.Length).ToArray(); }
                    else if (s < 6f) mes = Enumerable.Range(1, L.Length).Select(i => 60f * i / L.Length).ToArray();
                    else mes = null;
                    if (mes != null)
                    {
                        for (int i = 0; i < L.Length; i++) L[i].screenRelativeTransitionHeight = Esik(s, mes[i]);
                        for (int i = 1; i < L.Length; i++) if (L[i].screenRelativeTransitionHeight >= L[i - 1].screenRelativeTransitionHeight) L[i].screenRelativeTransitionHeight = L[i - 1].screenRelativeTransitionHeight * .8f;
                        lg.SetLODs(L); if (!agac) lg.fadeMode = LODFadeMode.None;
                        sb.AppendLine($"{asil.name} boyut={s:F1} {(agac ? "AGAC" : "tas/cali")} esik=" + string.Join(",", L.Select(l => l.screenRelativeTransitionHeight.ToString("F3"))));
                    }
                    else sb.AppendLine($"{asil.name} boyut={s:F1} degismedi");
                }
                var yeni = PrefabUtility.SaveAsPrefabAsset(ic, yol); kopya[asil] = yeni; return yeni;
            }
            finally { Object.DestroyImmediate(ic); }
        }
        foreach (var t in ts)
        {
            var td = t.terrainData; var P = td.treePrototypes;
            for (int i = 0; i < P.Length; i++) P[i].prefab = Kopya(P[i].prefab);
            td.treePrototypes = P; td.RefreshPrototypes(); EditorUtility.SetDirty(td); sb.AppendLine($"{t.name}: {P.Length} prototip degisti, agac={td.treeInstanceCount}");
        }
        AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void GrafikSahne()
    {
        var sc = AcOrman(); var g = sc.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<GrafikAyar>(true)).FirstOrDefault();
        string r = "GrafikAyar yok";
        if (g) { r = $"once cimen={g.cimenYogunluk}/{g.cimenMesafe}"; g.cimenYogunluk = .6f; g.cimenMesafe = 45; EditorUtility.SetDirty(g); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc); r += $" sonra {g.cimenYogunluk}/{g.cimenMesafe}"; }
        File.WriteAllText(D + "orman.txt", r);
    }
}
public static partial class VOrman
{
    public static void ProtoKontrol()
    {
        var sc = AcOrman(); var sb = new System.Text.StringBuilder();
        foreach (var t in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Terrain>(true)).Where(t => t.name.Length == 11 && t.name.StartsWith("Terrain_")))
            sb.AppendLine(t.name + ": " + string.Join(",", t.terrainData.treePrototypes.Select(p => p.prefab ? p.prefab.name : "null")));
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void ModelBilgi()
    {
        var sb = new System.Text.StringBuilder(); var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var kok = pk.transform;
            foreach (var r in kok.GetComponentsInChildren<Renderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>(); var b = r.bounds; var c = kok.InverseTransformPoint(b.center);
                string ms = string.Join(";", r.sharedMaterials.Select(m => m ? m.name + "(" + m.shader.name.Split('/').Last() + (m.HasProperty("_Surface") ? " srf" + m.GetFloat("_Surface") : "") + (m.HasProperty("_Cull") ? " cull" + m.GetFloat("_Cull") : "") + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? " tex=" + m.GetTexture("_BaseMap").name : "") + (m.HasProperty("baseColorTexture") && m.GetTexture("baseColorTexture") ? " gtex=" + m.GetTexture("baseColorTexture").name : "") + ")" : "null"));
                sb.AppendLine($"{r.name} par={r.transform.parent?.name} c=({c.x:F2},{c.y:F2},{c.z:F2}) s=({b.size.x:F2},{b.size.y:F2},{b.size.z:F2}) tri={(mf && mf.sharedMesh ? mf.sharedMesh.triangles.Length / 3 : 0)} {ms}");
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(pk); File.WriteAllText(D + "orman.txt", sb.ToString()); }
        var fm = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Orman/Fener/FenerModel.prefab"); var fr = fm.GetComponentInChildren<Renderer>(); var mm = fr.sharedMaterial;
        var s2 = $"FENER mat={mm.name} shader={mm.shader.name} kw={string.Join(" ", mm.shaderKeywords)} queue={mm.renderQueue} ";
        foreach (var p in new[] { "alphaMode", "_Cull", "_Surface", "_ZWrite", "doubleSided", "_CullMode", "alphaCutoff", "_Mode" }) if (mm.HasProperty(p)) s2 += p + "=" + mm.GetFloat(p) + " ";
        var c2 = mm.HasProperty("baseColorFactor") ? mm.GetColor("baseColorFactor") : Color.clear; s2 += " baseColorFactor=" + c2;
        File.AppendAllText(D + "orman.txt", s2);
    }
}
public static partial class VOrman
{
    // araç içi malzeme kimliği: her malzeme ayrı düz renk; normal ve kimlik görüntüsü + renk tablosu
    public static Vector3 IcGoz = new Vector3(-2.3f, 1.25f, .2f), IcBak = new Vector3(0, .75f, -.1f);
    public static void IcRenk()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); GameObject go = null; RenderTexture rt = null;
        var geri = new System.Collections.Generic.List<(Renderer, Material[])>();
        try
        {
            var t = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
            var hk = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HavaKontrol>()).First(); hk.karanlik = 0; hk.FlasAyarla(0);
            var sa = t.GetComponentInChildren<SurucuAnim>(true); var su = t.Find("Surucu"); if (su) su.gameObject.SetActive(false);
            go = new GameObject("VCek"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sc); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = .01f; cam.farClipPlane = 80; cam.fieldOfView = 50; go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            rt = new RenderTexture(1000, 560, 24); cam.targetTexture = rt; var tex = new Texture2D(1000, 560, TextureFormat.RGB24, false);
            void Cek(string ad) { var gw = t.TransformPoint(IcGoz); go.transform.SetPositionAndRotation(gw, Quaternion.LookRotation(t.TransformPoint(IcBak) - gw, t.up)); cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1000, 560), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + "ic_" + ad + ".png", tex.EncodeToPNG()); }
            // sürücü kapısını gizle (camdan içeri bakış gibi)
            var kapi = t.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name.StartsWith("door_dside_f")); bool kapiAcik = kapi && kapi.gameObject.activeSelf; if (kapi) kapi.gameObject.SetActive(false);
            Cek("0_normal");
            var renk = new System.Collections.Generic.Dictionary<Material, Material>(); var lit = Shader.Find("Universal Render Pipeline/Unlit"); int n = 0;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue; geri.Add((r, r.sharedMaterials));
                r.sharedMaterials = r.sharedMaterials.Select(m =>
                {
                    if (!m) return m; if (!renk.TryGetValue(m, out var u)) { float h = (n * .618034f) % 1; var c = Color.HSVToRGB(h, n % 2 == 0 ? .9f : .55f, n % 3 == 0 ? 1 : .7f); u = new Material(lit); u.SetColor("_BaseColor", c); renk[m] = u; sb.AppendLine($"{n,3} #{ColorUtility.ToHtmlStringRGB(c)} {m.name}"); n++; }
                    return u;
                }).ToArray();
            }
            Cek("1_kimlik");
            if (kapi) kapi.gameObject.SetActive(kapiAcik); if (su) su.gameObject.SetActive(true);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { foreach (var (r, m) in geri) if (r) r.sharedMaterials = m; if (go) Object.DestroyImmediate(go); if (rt) rt.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    static Material MatYap(string yol, string shader)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol); if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, yol); }
        m.shader = Shader.Find(shader); return m;
    }
    public static void GorselDuzelt()
    {
        var sb = new System.Text.StringBuilder();
        // 1) Fener: saydam glTF malzemesi yerine opak URP Lit (aynı dokular)
        var fp = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Orman/Fener/FenerModel.prefab"); var fr = fp.GetComponentInChildren<Renderer>(); var gm = fr.sharedMaterial;
        if (gm.shader.name.Contains("glTF"))
        {
            var m = MatYap("Assets/Orman/Fener/FenerOpak.mat", "Universal Render Pipeline/Lit");
            Texture T(string p) => gm.HasProperty(p) ? gm.GetTexture(p) : null;
            m.SetTexture("_BaseMap", T("baseColorTexture")); m.SetColor("_BaseColor", Color.white);
            var nt = T("normalTexture"); if (nt) { m.SetTexture("_BumpMap", nt); m.EnableKeyword("_NORMALMAP"); }
            var et = T("emissiveTexture"); if (et) { m.SetTexture("_EmissionMap", et); m.SetColor("_EmissionColor", Color.white * .6f); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            m.SetFloat("_Metallic", .6f); m.SetFloat("_Smoothness", .55f); m.SetFloat("_Surface", 0); m.SetFloat("_Cull", 2); m.renderQueue = -1; EditorUtility.SetDirty(m);
            var ic = PrefabUtility.LoadPrefabContents("Assets/Orman/Fener/FenerModel.prefab");
            try { foreach (var r in ic.GetComponentsInChildren<Renderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(x => x == gm ? m : x).ToArray(); PrefabUtility.SaveAsPrefabAsset(ic, "Assets/Orman/Fener/FenerModel.prefab"); }
            finally { PrefabUtility.UnloadPrefabContents(ic); }
            sb.AppendLine($"fener opak: base={T("baseColorTexture")?.name} normal={nt?.name} emis={et?.name}");
        }
        else sb.AppendLine("fener zaten: " + gm.shader.name);
        // 2) Araç içi: yanlış UV kanalı kullanan malzemeler -> düz, temiz malzeme
        var plastik = MatYap("Assets/Orman/Arac/IcPlastik.mat", "Universal Render Pipeline/Lit"); plastik.SetColor("_BaseColor", new Color(.10f, .105f, .11f)); plastik.SetFloat("_Smoothness", .32f); plastik.SetFloat("_Metallic", 0); EditorUtility.SetDirty(plastik);
        var hali = MatYap("Assets/Orman/Arac/IcHali.mat", "Universal Render Pipeline/Lit"); hali.SetColor("_BaseColor", new Color(.075f, .078f, .085f)); hali.SetFloat("_Smoothness", .08f); hali.SetFloat("_Metallic", 0); EditorUtility.SetDirty(hali);
        var alt = MatYap("Assets/Orman/Arac/IcAlt.mat", "Universal Render Pipeline/Lit"); alt.SetColor("_BaseColor", new Color(.13f, .13f, .135f)); alt.SetFloat("_Smoothness", .35f); EditorUtility.SetDirty(alt);
        var deri = MatYap("Assets/Orman/Arac/IcDeri.mat", "Universal Render Pipeline/Lit"); deri.SetColor("_BaseColor", new Color(.055f, .057f, .062f)); deri.SetFloat("_Smoothness", .38f); deri.SetFloat("_Metallic", 0); EditorUtility.SetDirty(deri);
        var dikis = MatYap("Assets/Orman/Arac/IcDikis.mat", "Universal Render Pipeline/Lit"); dikis.SetColor("_BaseColor", new Color(.15f, .15f, .15f)); dikis.SetFloat("_Smoothness", .2f); dikis.SetFloat("_Metallic", 0); EditorUtility.SetDirty(dikis);
        var pk = PrefabUtility.LoadPrefabContents(AracPrefab); int d = 0;
        try
        {
            foreach (var r in pk.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials; bool deg = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (!ms[i]) continue; var n = ms[i].name;
                    if (n.Contains("grained soft-touch dashboard")) { ms[i] = plastik; deg = true; d++; }
                    else if (n.Contains("floor carpet textile")) { ms[i] = hali; deg = true; d++; }
                    else if (n == "vehicle_generic_smallspecmap") { ms[i] = alt; deg = true; d++; }
                    else if (n.Contains("charcoal automotive leather") || n.Contains("fine steering leather")) { ms[i] = deri; deg = true; d++; }
                    else if (n == "st" || n.StartsWith("st ") || n.StartsWith("st.")) { ms[i] = dikis; deg = true; d++; }
                    else if (n == "stitch.001")
                    {
                        const string dy = "Assets/Orman/Arac/IcDikisDoku.mat"; var dm = AssetDatabase.LoadAssetAtPath<Material>(dy);
                        if (!dm) { dm = new Material(ms[i]); AssetDatabase.CreateAsset(dm, dy); }
                        if (dm.HasProperty("baseColorFactor")) dm.SetColor("baseColorFactor", new Color(.32f, .32f, .32f, 1)); EditorUtility.SetDirty(dm);
                        ms[i] = dm; deg = true; d++;
                    }
                }
                if (deg) r.sharedMaterials = ms;
            }
            PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(pk); }
        sb.AppendLine("arac ici degisen malzeme yuvasi: " + d);
        // 3) Akşam paleti: daha yumuşak, daha az doygun
        var sc = AcOrman(); var hk = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HavaKontrol>(true)).First();
        sb.AppendLine($"once isik={hk.aksamIsik} yog={hk.aksamYogunluk} gokTon={hk.aksamGokTon} sis={hk.aksamSis}");
        hk.aksamIsik = new Color(1f, .74f, .55f); hk.aksamYogunluk = 1.75f; hk.aksamGokTon = new Color(.58f, .52f, .52f); hk.aksamSis = new Color(.46f, .41f, .40f);
        EditorUtility.SetDirty(hk);
        var vol = sc.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<UnityEngine.Rendering.Volume>(true)).Where(v => v.sharedProfile).ToArray();
        foreach (var v in vol) sb.AppendLine($"volume {v.name} global={v.isGlobal} w={v.weight} profil={AssetDatabase.GetAssetPath(v.sharedProfile)}: " + string.Join(", ", v.sharedProfile.components.Select(c => c.GetType().Name + (c.active ? "" : "(kapali)"))));
        var atm = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>("Assets/Orman/AtmosferProfil.asset");
        if (atm)
        {
            if (!atm.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var ca)) ca = atm.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true);
            sb.AppendLine($"renkAyar once sat={ca.saturation.value}({ca.saturation.overrideState}) kontrast={ca.contrast.value}");
            ca.active = true; ca.saturation.Override(-18f); EditorUtility.SetDirty(atm);
        }
        AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void CamOlc()
    {
        var sb = new System.Text.StringBuilder(); var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var kok = pk.transform; var r = kok.GetComponentsInChildren<MeshRenderer>(true).First(x => x.name == "Object_239"); var mf = r.GetComponent<MeshFilter>(); var m = mf.sharedMesh;
            var v = m.vertices.Select(x => kok.InverseTransformPoint(r.transform.TransformPoint(x))).ToArray();
            var c = v.Aggregate(Vector3.zero, (a, b) => a + b) / v.Length;
            // düzlem: yz'de doğrusal uydurma (x ortada)
            var orta = v.Where(p => Mathf.Abs(p.x) < .5f).ToArray();
            float my = orta.Average(p => p.y), mz = orta.Average(p => p.z), syz = orta.Sum(p => (p.y - my) * (p.z - mz)), syy = orta.Sum(p => (p.y - my) * (p.y - my));
            float egim = syz / syy; // dz/dy
            sb.AppendLine($"merkez={c:F3} min=({v.Min(p => p.x):F3},{v.Min(p => p.y):F3},{v.Min(p => p.z):F3}) max=({v.Max(p => p.x):F3},{v.Max(p => p.y):F3},{v.Max(p => p.z):F3}) dz/dy={egim:F3} aci={Mathf.Atan(egim) * Mathf.Rad2Deg:F1}");
            for (float x = -.8f; x <= .81f; x += .2f)
            {
                var s = v.Where(p => Mathf.Abs(p.x - x) < .06f).ToArray(); if (s.Length == 0) continue;
                var alt = s.OrderBy(p => p.y).First(); var ust = s.OrderByDescending(p => p.y).First();
                sb.AppendLine($"x={x:F1} alt=({alt.y:F3},{alt.z:F3}) ust=({ust.y:F3},{ust.z:F3})");
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(pk); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    // Silecekler: her kol için, süpürme alanındaki cam noktalarına düzlem uydurulur; kol bu düzlemde, camın hemen önünde döner.
    public static void SilecekKur()
    {
        var sb = new System.Text.StringBuilder(); var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var kok = pk.transform; var cam = kok.GetComponentsInChildren<MeshRenderer>(true).First(x => x.name == "Object_239");
            var v = cam.GetComponent<MeshFilter>().sharedMesh.vertices.Select(x => kok.InverseTransformPoint(cam.transform.TransformPoint(x))).ToArray();
            var es = kok.Find("Silecekler"); if (es) Object.DestroyImmediate(es.gameObject);
            var kk = new GameObject("Silecekler").transform; kk.SetParent(kok, false);
            var mat = MatYap("Assets/Orman/Arac/Silecek.mat", "Universal Render Pipeline/Lit"); mat.SetColor("_BaseColor", new Color(.035f, .035f, .037f)); mat.SetFloat("_Smoothness", .25f); EditorUtility.SetDirty(mat);
            var sil = kk.gameObject.AddComponent<Silecek>(); var kollar = new System.Collections.Generic.List<Transform>();
            foreach (var (ad, px, L) in new[] { ("Surucu", -.60f, .75f), ("Yolcu", .06f, .70f) })
            {
                // pivot: o x'te camın alt kenarı
                var alt = v.Where(p => Mathf.Abs(p.x - px) < .06f).OrderBy(p => p.y).First();
                // süpürme alanındaki noktalar (pivotun sağı ve üstü, L yarıçap)
                var s = v.Where(p => (p - alt).magnitude < L * 1.05f && p.x > px - .15f).ToArray();
                var c = s.Aggregate(Vector3.zero, (a, b) => a + b) / s.Length;
                // düzlem: y ve x'e göre z uydurma (z = a + bx*x + by*y)
                double sxx = 0, sxy = 0, syy = 0, sxz = 0, syz = 0; foreach (var p in s) { double dx = p.x - c.x, dy = p.y - c.y, dz = p.z - c.z; sxx += dx * dx; sxy += dx * dy; syy += dy * dy; sxz += dx * dz; syz += dy * dz; }
                double det = sxx * syy - sxy * sxy; float bx = (float)((sxz * syy - syz * sxy) / det), by = (float)((syz * sxx - sxz * sxy) / det);
                var n = new Vector3(-bx, -by, 1).normalized; if (n.y < 0) n = -n;   // dışa-yukarı
                // camın hiçbir noktası kolun önüne geçmesin: düzlemi en öndeki noktaya kaydır
                float ofs = s.Max(p => Vector3.Dot(p - c, n));
                var e1 = Vector3.ProjectOnPlane(Vector3.right, n).normalized; var e2 = Vector3.Cross(n, e1).normalized; if (e2.y < 0) e2 = -e2;
                var piv = alt + n * (Vector3.Dot(c - alt, n) + ofs + .014f) + e2 * .035f;
                var pv = new GameObject("Pivot_" + ad).transform; pv.SetParent(kk, false); pv.localPosition = piv; pv.localRotation = Quaternion.LookRotation(n, e2);
                var kol = new GameObject("Kol").transform; kol.SetParent(pv, false);
                void Kutu(string ka, Vector3 m, Vector3 b) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = ka; g.transform.SetParent(kol, false); g.transform.localPosition = m; g.transform.localScale = b; var r = g.GetComponent<Renderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                Kutu("Kol", new Vector3(L * .5f, 0, .006f), new Vector3(L, .011f, .007f));
                Kutu("Supurge", new Vector3(L * .56f, -.008f, -.004f), new Vector3(L * .86f, .018f, .012f));
                Kutu("Kapak", new Vector3(0, 0, .008f), new Vector3(.035f, .035f, .02f));
                kollar.Add(pv);
                float maxSapma = s.Max(p => Mathf.Abs(Vector3.Dot(p - c, n)));
                sb.AppendLine($"{ad}: pivot={piv:F3} n={n:F3} e1={e1:F3} nokta={s.Length} cam sapmasi(egrilik)={maxSapma * 100:F1}cm");
            }
            sil.kollar = kollar.ToArray();
            var a = kk.gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = .7f; a.minDistance = 1.2f; a.maxDistance = 18; a.rolloffMode = AudioRolloffMode.Linear; sil.ses = a;
            PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { PrefabUtility.UnloadPrefabContents(pk); AssetDatabase.SaveAssets(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }

    // silecekleri dışarıdan ve sürücü gözünden, park / yarım / tam açıda çek
    public static void SilecekCek()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); GameObject go = null; RenderTexture rt = null; Silecek sl = null;
        try
        {
            var t = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
            var hk = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HavaKontrol>()).First(); hk.karanlik = 0; hk.FlasAyarla(0);
            sl = t.GetComponentInChildren<Silecek>(true); var su = t.Find("Surucu"); if (su) su.gameObject.SetActive(false);
            go = new GameObject("VCek"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sc); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = .01f; cam.farClipPlane = 80; go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            rt = new RenderTexture(800, 450, 24); cam.targetTexture = rt; var tex = new Texture2D(800, 450, TextureFormat.RGB24, false);
            void Aci(float a) { for (int i = 0; i < sl.kollar.Length; i++) sl.kollar[i].GetChild(0).localRotation = Quaternion.Euler(0, 0, a) * Quaternion.Euler(0, Silecek.Tablo(i == 0 ? sl.egimSurucu : sl.egimYolcu, a), 0); }
            void Cek(string ad, Vector3 g, Vector3 h, float fov) { cam.fieldOfView = fov; var gw = t.TransformPoint(g); go.transform.SetPositionAndRotation(gw, Quaternion.LookRotation(t.TransformPoint(h) - gw, t.up)); cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 800, 450), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + "silecek_" + ad + ".png", tex.EncodeToPNG()); }
            foreach (var (a, ad) in new[] { (0f, "0"), (45f, "45"), (90f, "90") })
            {
                Aci(a);
                Cek("dis_" + ad, new Vector3(0, 2.4f, 4.2f), new Vector3(-.1f, 1f, 1.1f), 45);
                Cek("ic_" + ad, new Vector3(-.49f, .99f, .26f), new Vector3(-.2f, .95f, 1.4f), 70);
                Cek("yan_" + ad, new Vector3(-1.6f, 1.15f, 1.15f), new Vector3(-.2f, .95f, 1.15f), 40);
            }
            Aci(0); if (su) su.gameObject.SetActive(true); sb.AppendLine("tamam");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (sl) foreach (var k in sl.kollar) if (k) k.GetChild(0).localRotation = Quaternion.identity; if (go) Object.DestroyImmediate(go); if (rt) rt.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    // yan aynalar: gerçek ayar gibi — aracın yanı iç kenarda ince şerit, ufuk ortada, hafif aşağı
    public static float YanAynaYaw = 13, YanAynaPitch = 4, YanAynaFov = 32; public static int YanAynaYuk = 256;
    static void YanAynaYon(Transform kok)
    {
        foreach (var a in kok.GetComponentsInChildren<Ayna>(true))
        {
            if (a.name != "SolAyna" && a.name != "SagAyna") continue; bool sol = a.name == "SolAyna";
            a.cam.transform.rotation = kok.rotation * Quaternion.Euler(YanAynaPitch, 180 + (sol ? YanAynaYaw : -YanAynaYaw), 0);
            a.cam.fieldOfView = YanAynaFov; var es = a.ekran.transform.lossyScale; float oran = Mathf.Abs(es.x / Mathf.Max(1e-4f, es.y));
            a.boyut = new Vector2Int(Mathf.RoundToInt(YanAynaYuk * oran), YanAynaYuk); a.kareAtla = 2;
        }
    }
    public static void YanAynaKur()
    {
        var pk = PrefabUtility.LoadPrefabContents(AracPrefab); var sb = new System.Text.StringBuilder();
        try { YanAynaYon(pk.transform); foreach (var a in pk.GetComponentsInChildren<Ayna>(true)) sb.AppendLine($"{a.name} boyut={a.boyut} fov={a.cam.fieldOfView} atla={a.kareAtla}"); PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab); }
        finally { PrefabUtility.UnloadPrefabContents(pk); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    // konsol üstü yükseklik haritası (fenerin çevresi): x -.45..+.45, z .65..1.15
    public static void KonsolTara()
    {
        var sb = new System.Text.StringBuilder(); var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AracPrefab));
        var eklenen = new System.Collections.Generic.List<Collider>(); var ps = Physics.simulationMode;
        try
        {
            go.transform.SetPositionAndRotation(new Vector3(0, 500, 0), Quaternion.identity);
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) { if (!mf.sharedMesh || mf.name.StartsWith("Pivot") || mf.GetComponentInParent<Silecek>()) continue; var r = mf.GetComponent<Renderer>(); if (!r || !r.enabled) continue; if (r.sharedMaterial && r.sharedMaterial.name.Contains("Cam")) continue; var c = mf.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh; eklenen.Add(c); }
            Physics.SyncTransforms(); var set = new System.Collections.Generic.HashSet<Collider>(eklenen);
            bool Vur(Vector3 o, out RaycastHit hh) { hh = default; float best = 9; bool ok = false; foreach (var x in Physics.RaycastAll(o, Vector3.down, .8f)) if (set.Contains(x.collider) && x.distance < best) { best = x.distance; hh = x; ok = true; } return ok; }
            sb.Append("z\\x   "); for (float x = -.45f; x <= .451f; x += .05f) sb.Append($"{x,6:F2}"); sb.AppendLine();
            for (float z = 1.15f; z >= .649f; z -= .025f)
            {
                sb.Append($"{z,5:F3} ");
                for (float x = -.45f; x <= .451f; x += .05f)
                {
                    var o = go.transform.TransformPoint(new Vector3(x, 1.25f, z));
                    if (Vur(o, out var h)) sb.Append($"{go.transform.InverseTransformPoint(h.point).y,6:F3}"); else sb.Append("    --");
                }
                sb.AppendLine();
            }
            // en derin hücrenin üstünden isim
            var o2 = go.transform.TransformPoint(new Vector3(-.15f, 1.25f, .9f)); if (Vur(o2, out var h2)) sb.AppendLine("(-.15,.9) carpan: " + h2.collider.name);
        }
        finally { Object.DestroyImmediate(go); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void KonsolTara2()
    {
        var sb = new System.Text.StringBuilder(); var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var kok = pk.transform; var tri = new System.Collections.Generic.List<(Vector3 a, Vector3 b, Vector3 c, string n)>();
            foreach (var mf in kok.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = mf.GetComponent<MeshRenderer>(); if (!mf.sharedMesh || !r || mf.GetComponentInParent<Silecek>() || mf.GetComponentInParent<Ayna>()) continue;
                if (r.sharedMaterials.Any(m => m && (m.name.Contains("Cam") || m.name.ToLower().Contains("glass")))) continue;
                var m = mf.sharedMesh; var v = m.vertices.Select(p => kok.InverseTransformPoint(mf.transform.TransformPoint(p))).ToArray(); var t = m.triangles;
                for (int i = 0; i < t.Length; i += 3) { var a = v[t[i]]; var b = v[t[i + 1]]; var c = v[t[i + 2]]; float mx = Mathf.Max(a.y, b.y, c.y); if (mx < .75f || Mathf.Min(a.y, b.y, c.y) > 1.2f) continue; if (Mathf.Max(a.z, b.z, c.z) < .6f || Mathf.Min(a.z, b.z, c.z) > 1.2f) continue; if (Mathf.Max(a.x, b.x, c.x) < -.5f || Mathf.Min(a.x, b.x, c.x) > .5f) continue; tri.Add((a, b, c, mf.name)); }
            }
            float Ust(float x, float z, out string ad)
            {
                float best = -1; ad = "";
                foreach (var (a, b, c, n) in tri)
                {
                    // xz'de barisentrik
                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-9f) continue;
                    float l1 = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, l2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d, l3 = 1 - l1 - l2;
                    if (l1 < 0 || l2 < 0 || l3 < 0) continue; float y = l1 * a.y + l2 * b.y + l3 * c.y; if (y > best && y < 1.15f) { best = y; ad = n; }
                }
                return best;
            }
            sb.AppendLine("ucgen=" + tri.Count);
            sb.Append("z\\x   "); for (float x = -.40f; x <= .401f; x += .05f) sb.Append($"{x,6:F2}"); sb.AppendLine();
            for (float z = 1.10f; z >= .649f; z -= .025f) { sb.Append($"{z,5:F3} "); for (float x = -.40f; x <= .401f; x += .05f) { float y = Ust(x, z, out _); sb.Append(y < 0 ? "    --" : $"{y,6:F3}"); } sb.AppendLine(); }
            sb.AppendLine("ince:"); sb.Append("z\\x   "); for (float x = -.13f; x <= .131f; x += .01f) sb.Append($"{x * 100,4:F0}"); sb.AppendLine();
            for (float z = 1.14f; z >= .919f; z -= .01f) { sb.Append($"{z,5:F2} "); for (float x = -.13f; x <= .131f; x += .01f) { float y = Ust(x, z, out _); sb.Append(y < 0 ? "  --" : $"{(y - .8f) * 100,4:F0}"); } sb.AppendLine(); }
            var fb = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Orman/Fener/FenerModel.prefab"); var bb = new Bounds(); bool ilk = true; foreach (var mr in fb.GetComponentsInChildren<MeshFilter>()) { var mb = mr.sharedMesh.bounds; foreach (var k in new[] { mb.min, mb.max }) { var w = fb.transform.InverseTransformPoint(mr.transform.TransformPoint(k)); if (ilk) { bb = new Bounds(w, Vector3.zero); ilk = false; } else bb.Encapsulate(w); } }
            sb.AppendLine("fener sinir: " + bb.min.ToString("F3") + " " + bb.max.ToString("F3"));
            foreach (var (x, z) in new[] { (.07f, .9f), (-.15f, .9f), (-.1f, .85f), (.25f, .85f) }) { float y = Ust(x, z, out var ad); sb.AppendLine($"({x},{z}) y={y:F3} {ad}"); }
        }
        finally { PrefabUtility.UnloadPrefabContents(pk); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void FenerYerlestir()
    {
        var sc = AcOrman(); var oa = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<OyunAkisi>(true)).First();
        oa.fenerYer = new Vector3(.005f, .878f, 1.025f); oa.fenerAci = new Vector3(-3, 52, 0); EditorUtility.SetDirty(oa);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
        File.WriteAllText(D + "orman.txt", "fener: " + oa.fenerYer.ToString("F3") + " " + oa.fenerAci);
    }
}
public static partial class VOrman
{
    public static void AtmosferDok()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var yol in new[] { "Assets/Orman/AtmosferProfil.asset", "Assets/Orman/GeceProfil.asset" })
        {
            var p = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(yol); sb.AppendLine("== " + yol);
            foreach (var c in p.components)
            {
                sb.Append("  " + c.GetType().Name + (c.active ? "" : "(kapali)") + ": ");
                foreach (var prm in c.parameters.Select((x, i) => (x, i)))
                    if (prm.x.overrideState) { var f = c.GetType().GetFields().FirstOrDefault(ff => ff.GetValue(c) == prm.x); sb.Append($"{f?.Name}={prm.x.GetType().GetProperty("value").GetValue(prm.x)} "); }
                sb.AppendLine();
            }
        }
        var sc = AcOrman(); var hk = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HavaKontrol>(true)).First();
        sb.AppendLine($"hk karanlik={hk.karanlik} aksamOrtam={hk.aksamOrtam} aksamGokPozlama={hk.aksamGokPozlama} aksamSisYog={hk.aksamSisYog} ufuk={hk.aksamUfuk} yer={hk.aksamYer} gok={hk.aksamGok}");
        sb.AppendLine($"ambient mode={RenderSettings.ambientMode} yogunluk={RenderSettings.ambientIntensity} skybox={RenderSettings.skybox?.name} refl={RenderSettings.reflectionIntensity} sis={RenderSettings.fog} {RenderSettings.fogMode}");
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void AksamKis()
    {
        var sc = AcOrman(); var hk = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HavaKontrol>(true)).First();
        hk.aksamOrtam = .42f; hk.aksamYogunluk = 1.3f; hk.aksamGokPozlama = .0009f; hk.aksamIsik = new Color(1f, .7f, .5f);
        EditorUtility.SetDirty(hk); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
        File.WriteAllText(D + "orman.txt", $"ortam={hk.aksamOrtam} gunes={hk.aksamYogunluk} gok={hk.aksamGokPozlama}");
    }
}
public static partial class VOrman
{
    public static void SilecekSesCam()
    {
        var sb = new System.Text.StringBuilder();
        const string ky = "Assets/Orman/AracSes/SilecekTur.wav"; AssetDatabase.ImportAsset(ky);
        var ai = (AudioImporter)AssetImporter.GetAtPath(ky); var ss = ai.defaultSampleSettings; ss.loadType = AudioClipLoadType.DecompressOnLoad; ss.compressionFormat = AudioCompressionFormat.Vorbis; ss.quality = .7f; ai.defaultSampleSettings = ss; ai.forceToMono = true; ai.SaveAndReimport();
        var klip = AssetDatabase.LoadAssetAtPath<AudioClip>(ky);
        var sh = Shader.Find("Orman/YagmurCam"); var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Orman/Arac/YagmurCam.mat"); if (!mat) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, "Assets/Orman/Arac/YagmurCam.mat"); } mat.shader = sh; EditorUtility.SetDirty(mat);
        var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var kok = pk.transform; var sl = kok.GetComponentInChildren<Silecek>(true);
            sl.turSes = klip; sl.normalSure = 1.65f; sl.normalBekle = .5f; sl.hizliSure = 1.2f; sl.parkAni = 1.645f; sl.sesSeviye = .5f; sl.otomatik = true; sl.mod = 0;
            sl.ses.volume = 1; sl.ses.spatialBlend = .6f; sl.ses.priority = 100;
            var cam = kok.GetComponentsInChildren<MeshRenderer>(true).First(x => x.name == "Object_239");
            var es = cam.transform.parent.Find("YagmurKaplama"); if (es) Object.DestroyImmediate(es.gameObject);
            var g = new GameObject("YagmurKaplama"); g.transform.SetParent(cam.transform.parent, false); g.transform.localPosition = cam.transform.localPosition; g.transform.localRotation = cam.transform.localRotation; g.transform.localScale = cam.transform.localScale;
            g.AddComponent<MeshFilter>().sharedMesh = cam.GetComponent<MeshFilter>().sharedMesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var yc = sl.GetComponent<YagmurCam>() ?? sl.gameObject.AddComponent<YagmurCam>(); yc.silecek = sl; yc.kaplama = r; yc.kolBoy = new[] { .75f, .70f };
            PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab);
            sb.AppendLine($"klip={klip?.length:F2}s kaplama alt={sh?.name} isSupported={sh?.isSupported}");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { PrefabUtility.UnloadPrefabContents(pk); AssetDatabase.SaveAssets(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void CamAltiCek()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); GameObject go = null; RenderTexture rt = null; GameObject sil = null;
        try
        {
            var t = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
            var hk = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HavaKontrol>()).First(); hk.karanlik = 0; hk.FlasAyarla(0);
            sil = t.GetComponentInChildren<Silecek>(true).gameObject;
            go = new GameObject("VCek"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sc); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = .01f; cam.farClipPlane = 80; go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            rt = new RenderTexture(800, 450, 24); cam.targetTexture = rt; var tex = new Texture2D(800, 450, TextureFormat.RGB24, false);
            void Cek(string ad, Vector3 g, Vector3 h, float fov) { cam.fieldOfView = fov; var gw = t.TransformPoint(g); go.transform.SetPositionAndRotation(gw, Quaternion.LookRotation(t.TransformPoint(h) - gw, t.up)); cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 800, 450), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + "camalti_" + ad + ".png", tex.EncodeToPNG()); }
            foreach (var acik in new[] { true, false })
            {
                sil.SetActive(acik); string s = acik ? "bizim" : "yok";
                Cek(s + "_on", new Vector3(-.2f, 1.6f, 2.6f), new Vector3(-.2f, .86f, 1.42f), 38);
                Cek(s + "_yakin", new Vector3(-.75f, 1.15f, 2.0f), new Vector3(-.5f, .86f, 1.38f), 30);
            }
            // cam altındaki parçalar: y .75-.95, z 1.3-1.75 bölgesinde sınırı olan renderer'lar
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.GetComponentInParent<Silecek>()) continue; var b = r.bounds; var mn = t.InverseTransformPoint(b.min); var mx = t.InverseTransformPoint(b.max); var c = t.InverseTransformPoint(b.center);
                if (c.y > .7f && c.y < 1.0f && c.z > 1.25f && c.z < 1.8f && b.size.magnitude < 2.2f) sb.AppendLine($"{r.name} merkez={c:F2} boyut={b.size:F2} mat={string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "-"))}");
            }
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (sil) sil.SetActive(true); if (go) Object.DestroyImmediate(go); if (rt) rt.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void ModelSilecekBul()
    {
        var sb = new System.Text.StringBuilder(); var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var kok = pk.transform;
            foreach (var mf in kok.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || mf.GetComponentInParent<Silecek>()) continue;
                var v = mf.sharedMesh.vertices.Select(p => kok.InverseTransformPoint(mf.transform.TransformPoint(p))).ToArray(); if (v.Length == 0) continue;
                int ic = v.Count(p => p.x > -.95f && p.x < .95f && p.y > .82f && p.y < 1.02f && p.z > 1.15f && p.z < 1.6f);
                if (ic < 30) continue;
                var mn = new Vector3(v.Min(p => p.x), v.Min(p => p.y), v.Min(p => p.z)); var mx = new Vector3(v.Max(p => p.x), v.Max(p => p.y), v.Max(p => p.z));
                var r = mf.GetComponent<Renderer>();
                sb.AppendLine($"{mf.name} yol={AnimationUtility.CalculateTransformPath(mf.transform, kok)} v={v.Length} kutuda={ic} ({100f * ic / v.Length:F0}%) min={mn:F2} max={mx:F2} alt={mf.sharedMesh.subMeshCount} mat={string.Join(",", r ? r.sharedMaterials.Select(m => m ? m.name : "-") : new string[0])}");
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(pk); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    // mesh'i bağlı parçalara (adalara) ayırır; konum-kaynaklı birleştirme (UV dikişleri ada bölmesin)
    static System.Collections.Generic.List<int[]> Adalar(Mesh m, out int[] adaNo, int alt = -1)
    {
        var v = m.vertices; var t = alt < 0 ? m.triangles : m.GetTriangles(alt);
        var anah = new System.Collections.Generic.Dictionary<Vector3Int, int>(); var kimlik = new int[v.Length];
        for (int i = 0; i < v.Length; i++) { var k = Vector3Int.RoundToInt(v[i] * 20000); if (!anah.TryGetValue(k, out var id)) { id = anah.Count; anah[k] = id; } kimlik[i] = id; }
        var ust = Enumerable.Range(0, anah.Count).ToArray(); int Bul(int x) { while (ust[x] != x) { ust[x] = ust[ust[x]]; x = ust[x]; } return x; }
        for (int i = 0; i < t.Length; i += 3) { int a = Bul(kimlik[t[i]]), b = Bul(kimlik[t[i + 1]]), c = Bul(kimlik[t[i + 2]]); ust[b] = a; ust[Bul(c)] = Bul(a); }
        adaNo = new int[t.Length / 3]; var grup = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<int>>();
        for (int i = 0; i < t.Length / 3; i++) { int r = Bul(kimlik[t[i * 3]]); if (!grup.TryGetValue(r, out var l)) grup[r] = l = new System.Collections.Generic.List<int>(); l.Add(i); }
        var sonuc = grup.Values.Select(l => l.ToArray()).ToList(); for (int g = 0; g < sonuc.Count; g++) foreach (var tr in sonuc[g]) adaNo[tr] = g; return sonuc;
    }
    public static void SilecekAdalari()
    {
        var sb = new System.Text.StringBuilder(); var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var kok = pk.transform;
            foreach (var ad in new[] { "Object_4", "Object_5", "Object_6", "Object_237", "Object_93" })
            {
                var mf = kok.GetComponentsInChildren<MeshFilter>(true).First(x => x.name == ad); var m = mf.sharedMesh; var v = m.vertices.Select(p => kok.InverseTransformPoint(mf.transform.TransformPoint(p))).ToArray();
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var t = m.GetTriangles(s); var ad2 = Adalar(m, out _, s); int say = 0;
                    foreach (var g in ad2)
                    {
                        var vs = g.SelectMany(tr => new[] { t[tr * 3], t[tr * 3 + 1], t[tr * 3 + 2] }).Distinct().Select(i => v[i]).ToArray();
                        var mn = new Vector3(vs.Min(p => p.x), vs.Min(p => p.y), vs.Min(p => p.z)); var mx = new Vector3(vs.Max(p => p.x), vs.Max(p => p.y), vs.Max(p => p.z));
                        if (mn.y < .8f || mx.y > 1.1f || mn.z < 1.0f || mx.z > 1.65f) continue; var b = mx - mn; if (b.magnitude < .12f) continue;
                        say++; if (say <= 25) sb.AppendLine($"{ad}[{s}] ada ucgen={g.Length} min={mn:F2} max={mx:F2} boy={b:F2}");
                    }
                    sb.AppendLine($"{ad}[{s}] toplam ada={ad2.Count}, cam alti uygun={say}");
                }
            }
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { PrefabUtility.UnloadPrefabContents(pk); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    // Modelin kendi sileceklerini (Object_4 kol parçaları + Object_6 lastikler) gövde mesh'lerinden ayırır,
    // her tarafı kendi pivotuna bağlar; kutu silecekler silinir. Orijinal mesh'ler glb içinde kalır, kopyalar kullanılır.
    public static void SilecekModelden()
    {
        var sb = new System.Text.StringBuilder(); var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var kok = pk.transform; var sl = kok.GetComponentInChildren<Silecek>(true); var kk = sl.transform;
            var cam = kok.GetComponentsInChildren<MeshRenderer>(true).First(x => x.name == "Object_239");
            var gv = cam.GetComponent<MeshFilter>().sharedMesh.vertices.Select(x => kok.InverseTransformPoint(cam.transform.TransformPoint(x))).ToArray();
            // taraf başına parçalar: (kaynak mf, üçgen listesi)
            var parca = new[] { new System.Collections.Generic.List<(MeshFilter mf, Mesh m, int[] tris)>(), new System.Collections.Generic.List<(MeshFilter mf, Mesh m, int[] tris)>() };
            foreach (var ad in new[] { "Object_4", "Object_6" })
            {
                var mf = kok.GetComponentsInChildren<MeshFilter>(true).First(x => x.name == ad); var m = mf.sharedMesh;
                if (m.name.EndsWith("_SilecekSiz")) throw new System.Exception("zaten ayrilmis: " + ad);
                var v = m.vertices.Select(p => kok.InverseTransformPoint(mf.transform.TransformPoint(p))).ToArray(); var t = m.GetTriangles(0);
                var cikan = new System.Collections.Generic.HashSet<int>();
                foreach (var g in Adalar(m, out _, 0))
                {
                    var vs = g.SelectMany(tr => new[] { t[tr * 3], t[tr * 3 + 1], t[tr * 3 + 2] }).Distinct().Select(i => v[i]).ToArray();
                    var mn = new Vector3(vs.Min(p => p.x), vs.Min(p => p.y), vs.Min(p => p.z)); var mx = new Vector3(vs.Max(p => p.x), vs.Max(p => p.y), vs.Max(p => p.z));
                    if (mn.y < .8f || mx.y > .95f || mn.z < 1.18f || mx.z > 1.52f || mn.x < -.7f || mx.x > .82f) continue;
                    float cx = (mn.x + mx.x) * .5f, en = mx.x - mn.x;
                    // pivot dibindeki küçük sabit parçalar (yuva/somun) gövdede kalsın
                    if (en < .13f && g.Length < 130 && (Mathf.Abs(cx + .63f) < .05f || (cx > -.01f && cx < .13f))) { sb.AppendLine($"{ad} ada {g.Length} sabit x={mn.x:F2}..{mx.x:F2}"); continue; }
                    int taraf = cx < .14f ? 0 : 1; parca[taraf].Add((mf, m, g)); foreach (var tr in g) cikan.Add(tr);
                    sb.AppendLine($"{ad} ada {g.Length} -> {(taraf == 0 ? "surucu" : "yolcu")} x={mn.x:F2}..{mx.x:F2}");
                }
                // kalan üçgenlerle mesh kopyası
                var yeni = Object.Instantiate(m); yeni.name = m.name + "_SilecekSiz";
                yeni.SetTriangles(Enumerable.Range(0, t.Length / 3).Where(i => !cikan.Contains(i)).SelectMany(i => new[] { t[i * 3], t[i * 3 + 1], t[i * 3 + 2] }).ToArray(), 0);
                var yol = "Assets/Orman/Arac/" + ad + "_SilecekSiz.asset"; AssetDatabase.DeleteAsset(yol); AssetDatabase.CreateAsset(yeni, yol); mf.sharedMesh = yeni;
            }
            for (int s = 0; s < 2; s++)
            {
                var pv = sl.kollar[s]; var kol = pv.GetChild(0);
                for (int i = kol.childCount - 1; i >= 0; i--) Object.DestroyImmediate(kol.GetChild(i).gameObject);
                // tüm parça köşeleri (araç yereli)
                var kaynakV = new System.Collections.Generic.List<Vector3>(); var kaynakN = new System.Collections.Generic.List<Vector3>(); var kaynakUV = new System.Collections.Generic.List<Vector2>();
                var altlar = new System.Collections.Generic.List<int>[] { new System.Collections.Generic.List<int>(), new System.Collections.Generic.List<int>() }; var matlar = new Material[2];
                foreach (var (mf, m, tris) in parca[s])
                { var v = m.vertices; var n = m.normals; var uv = m.uv; var t = m.GetTriangles(0); int ai = mf.name == "Object_4" ? 0 : 1; matlar[ai] = mf.GetComponent<Renderer>().sharedMaterials[0];
                    var es = new System.Collections.Generic.Dictionary<int, int>();
                    foreach (var tr in tris) for (int k = 0; k < 3; k++)
                    {
                        int o = t[tr * 3 + k]; if (!es.TryGetValue(o, out var yni)) { yni = kaynakV.Count; es[o] = yni; kaynakV.Add(kok.InverseTransformPoint(mf.transform.TransformPoint(v[o]))); kaynakN.Add(kok.InverseTransformDirection(mf.transform.TransformDirection(n.Length > 0 ? n[o] : Vector3.up)).normalized); kaynakUV.Add(uv.Length > 0 ? uv[o] : Vector2.zero); }
                        altlar[ai].Add(yni);
                    }
                }
                // pivot: kolun en iç ucu (sürücüde en küçük x, yolcuda da en küçük x)
                float minX = kaynakV.Min(p => p.x); var uc = kaynakV.Where(p => p.x < minX + .025f).ToArray(); var piv = uc.Aggregate(Vector3.zero, (a, b) => a + b) / uc.Length;
                float maxX = kaynakV.Max(p => p.x); var dis = kaynakV.Where(p => p.x > maxX - .04f).ToArray(); var disU = dis.Aggregate(Vector3.zero, (a, b) => a + b) / dis.Length;
                // dönme ekseni: süpürme alanındaki cam normali
                float L = (disU - piv).magnitude; var sv = gv.Where(p => (p - piv).magnitude < L * 1.05f && p.x > piv.x - .15f).ToArray(); var c = sv.Aggregate(Vector3.zero, (a, b) => a + b) / sv.Length;
                double sxx = 0, sxy = 0, syy = 0, sxz = 0, syz = 0; foreach (var p in sv) { double dx = p.x - c.x, dy = p.y - c.y, dz = p.z - c.z; sxx += dx * dx; sxy += dx * dy; syy += dy * dy; sxz += dx * dz; syz += dy * dz; }
                double det = sxx * syy - sxy * sxy; float bx = (float)((sxz * syy - syz * sxy) / det), by = (float)((syz * sxx - sxz * sxy) / det);
                var nn = new Vector3(-bx, -by, 1).normalized; if (nn.y < 0) nn = -nn;
                var e1 = Vector3.ProjectOnPlane(disU - piv, nn).normalized; var e2 = Vector3.Cross(nn, e1).normalized;
                pv.localPosition = piv; pv.localRotation = Quaternion.LookRotation(nn, e2); kol.localRotation = Quaternion.identity; kol.localPosition = Vector3.zero;
                // köşeleri kol yereline taşı
                var w2l = kol.worldToLocalMatrix * kok.localToWorldMatrix;
                var ms = new Mesh { name = "Silecek_" + (s == 0 ? "Surucu" : "Yolcu") };
                ms.SetVertices(kaynakV.Select(p => w2l.MultiplyPoint3x4(p)).ToList()); ms.SetNormals(kaynakN.Select(p => w2l.MultiplyVector(p).normalized).ToList()); ms.SetUVs(0, kaynakUV);
                var dolu = Enumerable.Range(0, 2).Where(i => altlar[i].Count > 0).ToArray(); ms.subMeshCount = dolu.Length; for (int i = 0; i < dolu.Length; i++) ms.SetTriangles(altlar[dolu[i]], i); ms.RecalculateBounds();
                var my = "Assets/Orman/Arac/" + ms.name + ".asset"; AssetDatabase.DeleteAsset(my); AssetDatabase.CreateAsset(ms, my);
                var go = new GameObject("ModelSilecek"); go.transform.SetParent(kol, false); go.AddComponent<MeshFilter>().sharedMesh = ms; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = dolu.Select(i => matlar[i]).ToArray(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                float rIc = kaynakV.Where((p, i) => true).Min(p => Vector3.ProjectOnPlane(p - piv, nn).magnitude);
                sb.AppendLine($"{(s == 0 ? "surucu" : "yolcu")}: pivot={piv:F3} uc={disU:F3} boy={L:F2} n={nn:F2} kose={kaynakV.Count}");
                var yc = kk.GetComponent<YagmurCam>(); if (yc) { if (yc.kolBoy == null || yc.kolBoy.Length < 2) yc.kolBoy = new float[2]; yc.kolBoy[s] = L + .02f; }
            }
            PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { PrefabUtility.UnloadPrefabContents(pk); AssetDatabase.SaveAssets(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void SilecekBosluk()
    {
        var sb = new System.Text.StringBuilder(); var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var kok = pk.transform; var sl = kok.GetComponentInChildren<Silecek>(true);
            var cam = kok.GetComponentsInChildren<MeshRenderer>(true).First(x => x.name == "Object_239"); var cm = cam.GetComponent<MeshFilter>().sharedMesh;
            var gv = cm.vertices.Select(x => kok.InverseTransformPoint(cam.transform.TransformPoint(x))).ToArray(); var gt = cm.triangles;
            float Mesafe(Vector3 p, Vector3 n) // p'den -n ve +n yönünde cama ışın: işaretli mesafe
            {
                float best = 9; for (int i = 0; i < gt.Length; i += 3)
                {
                    Vector3 a = gv[gt[i]], b = gv[gt[i + 1]], c = gv[gt[i + 2]]; var e1 = b - a; var e2 = c - a; var h = Vector3.Cross(n, e2); float det = Vector3.Dot(e1, h); if (Mathf.Abs(det) < 1e-9f) continue;
                    float f = 1 / det; var s = p - a; float u = f * Vector3.Dot(s, h); if (u < 0 || u > 1) continue; var q = Vector3.Cross(s, e1); float v = f * Vector3.Dot(n, q); if (v < 0 || u + v > 1) continue; float t = -f * Vector3.Dot(e2, q);
                    if (Mathf.Abs(t) < Mathf.Abs(best)) best = t;
                }
                return best; // p + n*(-t)... t: p - t*n üzerinde cam; pozitif = cam önünde
            }
            for (int s = 0; s < 2; s++)
            {
                var pv = sl.kollar[s]; var kol = pv.GetChild(0); var mf = kol.GetComponentInChildren<MeshFilter>(); var v = mf.sharedMesh.vertices;
                foreach (var a in new[] { 0f, 30f, 60f, 90f })
                {
                    kol.localRotation = Quaternion.Euler(0, 0, a); var n = kok.InverseTransformDirection(pv.forward);
                    // lastiğin en camda olan noktaları: her yarıçap dilimindeki en alttaki köşe
                    var lv = v.Select(x => kok.InverseTransformPoint(mf.transform.TransformPoint(x))).ToArray(); var piv = kok.InverseTransformPoint(pv.position);
                    string sat = "";
                    foreach (var rr in new[] { .2f, .4f, .6f, .75f })
                    {
                        var dilim = lv.Where(p => Mathf.Abs(Vector3.ProjectOnPlane(p - piv, n).magnitude - rr) < .03f).ToArray(); if (dilim.Length == 0) { sat += $" r{rr}:-"; continue; }
                        var en = dilim.OrderBy(p => Vector3.Dot(p - piv, n)).First(); float d = Mesafe(en, -n); sat += $" r{rr}:{d * 100:F1}cm";
                    }
                    sb.AppendLine($"{(s == 0 ? "surucu" : "yolcu")} a={a}:{sat}");
                }
                kol.localRotation = Quaternion.identity;
            }
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { PrefabUtility.UnloadPrefabContents(pk); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}

public static partial class VOrman
{
    public static void SilecekYasla()
    {
        var sb = new System.Text.StringBuilder(); var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var kok = pk.transform; var sl = kok.GetComponentInChildren<Silecek>(true);
            var cam = kok.GetComponentsInChildren<MeshRenderer>(true).First(x => x.name == "Object_239"); var cm = cam.GetComponent<MeshFilter>().sharedMesh;
            var gv = cm.vertices.Select(x => kok.InverseTransformPoint(cam.transform.TransformPoint(x))).ToArray(); var gt = cm.triangles;
            float Bosluk(Vector3 p, Vector3 n) // + = cam önünde (havada), - = camın içinde
            {
                float best = 9; for (int i = 0; i < gt.Length; i += 3)
                {
                    Vector3 a = gv[gt[i]], b = gv[gt[i + 1]], c = gv[gt[i + 2]]; var e1 = b - a; var e2 = c - a; var d = -n; var h = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, h); if (Mathf.Abs(det) < 1e-9f) continue;
                    float f = 1 / det; var s = p - a; float u = f * Vector3.Dot(s, h); if (u < 0 || u > 1) continue; var q = Vector3.Cross(s, e1); float v = f * Vector3.Dot(d, q); if (v < 0 || u + v > 1) continue; float t = f * Vector3.Dot(e2, q);
                    if (Mathf.Abs(t) < Mathf.Abs(best)) best = t;
                }
                return best;
            }
            const float hedef = .006f; // lastik alt yüzü camdan ~6 mm (lastik kalınlığı payı)
            for (int s = 0; s < 2; s++)
            {
                var pv = sl.kollar[s]; var kol = pv.GetChild(0); var mf = kol.GetComponentInChildren<MeshFilter>(); var v = mf.sharedMesh.vertices; var tab = new float[10];
                float Ucta(float a, float e)
                {
                    kol.localRotation = Quaternion.Euler(0, 0, a) * Quaternion.Euler(0, e, 0); var n = kok.InverseTransformDirection(pv.forward); var piv = kok.InverseTransformPoint(pv.position);
                    var lv = v.Select(x => kok.InverseTransformPoint(mf.transform.TransformPoint(x))).ToArray(); float L = lv.Max(p => Vector3.ProjectOnPlane(p - piv, n).magnitude);
                    var dilim = lv.Where(p => Vector3.ProjectOnPlane(p - piv, n).magnitude > L - .07f).ToArray(); var en = dilim.OrderBy(p => Vector3.Dot(p - piv, n)).First(); return Bosluk(en, n);
                }
                for (int k = 0; k < 10; k++)
                {
                    float a = k * 10, lo = -8, hi = 8; float g0 = Ucta(a, 0);
                    if (g0 > 5) { tab[k] = k > 0 ? tab[k - 1] : 0; sb.AppendLine($"  a={a} cam yok"); continue; }
                    for (int it = 0; it < 22; it++) { float m = (lo + hi) * .5f; if (Ucta(a, m) > hedef) lo = m; else hi = m; }
                    tab[k] = (lo + hi) * .5f; sb.AppendLine($"{(s == 0 ? "surucu" : "yolcu")} a={a} once={g0 * 100:F1}cm egim={tab[k]:F2} sonra={Ucta(a, tab[k]) * 100:F1}cm");
                }
                if (s == 0) sl.egimSurucu = tab; else sl.egimYolcu = tab; kol.localRotation = Quaternion.identity;
            }
            PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { PrefabUtility.UnloadPrefabContents(pk); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void SesKaynaklari()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        foreach (var a in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AudioSource>(true)))
            sb.AppendLine($"{AnimationUtility.CalculateTransformPath(a.transform, null)} clip={(a.clip ? a.clip.name : "-")} loop={a.loop} awake={a.playOnAwake} vol={a.volume:F2} blend={a.spatialBlend:F1} aktif={a.isActiveAndEnabled}");
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    // mp3 dahil her klibi 16 bit wav olarak dışa yazar (analiz için)
    public static void SesDok()
    {
        var sb = new System.Text.StringBuilder(); var hedef = @"D:\AkinOs\scratch\ses\dok\"; Directory.CreateDirectory(hedef);
        foreach (var yol in new[] { "Assets/Orman/Sesler/Yagmur.mp3", "Assets/Orman/AtesSes/619040__mrrap4food__small-camp-fire.mp3", "Assets/Orman/Sesler/ormanses.wav", "Assets/Orman/AracSes/KabinYagmur.wav" })
        {
            var ai = (AudioImporter)AssetImporter.GetAtPath(yol); var ss = ai.defaultSampleSettings; var eski = ss.loadType; bool degis = eski != AudioClipLoadType.DecompressOnLoad;
            if (degis) { ss.loadType = AudioClipLoadType.DecompressOnLoad; ai.defaultSampleSettings = ss; ai.SaveAndReimport(); }
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>(yol); c.LoadAudioData(); var d = new float[c.samples * c.channels]; bool ok = c.GetData(d, 0);
            using (var f = new BinaryWriter(File.Create(hedef + Path.GetFileNameWithoutExtension(yol) + ".wav")))
            {
                int n = d.Length; f.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); f.Write(36 + n * 2); f.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); f.Write(16); f.Write((short)1); f.Write((short)c.channels); f.Write(c.frequency); f.Write(c.frequency * c.channels * 2); f.Write((short)(c.channels * 2)); f.Write((short)16); f.Write(System.Text.Encoding.ASCII.GetBytes("data")); f.Write(n * 2);
                foreach (var x in d) f.Write((short)Mathf.Clamp(x * 32767, -32768, 32767));
            }
            if (degis) { ss.loadType = eski; ai.defaultSampleSettings = ss; ai.SaveAndReimport(); }
            sb.AppendLine($"{yol} ok={ok} {c.length:F1}s {c.channels}ch {c.frequency}");
        }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void SilecekSesKis()
    {
        var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try { var sl = pk.GetComponentInChildren<Silecek>(true); sl.sesSeviye = .2f; PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab); File.WriteAllText(D + "orman.txt", "silecek ses=" + sl.sesSeviye); }
        finally { PrefabUtility.UnloadPrefabContents(pk); }
    }
}
public static partial class VOrman
{
    public static void GirisKonum()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var arac = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
        sb.AppendLine($"arac pos={arac.position:F1} ileri={arac.forward:F2}");
        var ap = arac.position;
        foreach (var g in sc.GetRootGameObjects())
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
            {
                var n = t.name.ToLower();
                if ((n.Contains("ates") || n.Contains("kamp") || n.Contains("water") || n.Contains("gol") || n.Contains("lake") || n.Contains("su") && n.Length < 8 || n.Contains("cadir") || n.Contains("tent") || n.Contains("oyuncu") || n.Contains("bob")) && t.parent == null || (n.Contains("water") || n.Contains("kampates") || n.Contains("cadir") || n.Contains("tent")))
                {
                    var r = t.GetComponent<Renderer>(); sb.AppendLine($"{AnimationUtility.CalculateTransformPath(t, null)} pos={t.position:F1} mesafe={Vector3.Distance(t.position, ap):F0}" + (r ? $" boyut={r.bounds.size:F0}" : ""));
                }
            }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static float GirisKaranlik = .55f;
    public static void GirisAday()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); GameObject go = null; RenderTexture rt = null; HavaKontrol hk = null; float k0 = 0, y0 = 0;
        try
        {
            var arac = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
            var ates = sc.GetRootGameObjects().First(g => g.name == "KampAtesi").transform;
            hk = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HavaKontrol>()).First(); k0 = hk.karanlik; y0 = hk.yagmur; hk.karanlik = GirisKaranlik; hk.yagmur = .9f; hk.FlasAyarla(0);
            go = new GameObject("VCek"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sc); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = .1f; cam.farClipPlane = 1500; cam.fieldOfView = 42; var ucd = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); ucd.renderPostProcessing = true;
            rt = new RenderTexture(960, 540, 24); cam.targetTexture = rt; var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            var M = (arac.position + ates.position) * .5f;
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45 * Mathf.Deg2Rad; var p = M + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 13;
                var ter = Terrain.activeTerrains.FirstOrDefault(t => { var tp = t.transform.position; var s = t.terrainData.size; return p.x >= tp.x && p.x <= tp.x + s.x && p.z >= tp.z && p.z <= tp.z + s.z; });
                if (ter) p.y = ter.SampleHeight(p) + ter.transform.position.y + 1.5f; else p.y = M.y + 1.5f;
                go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(M + Vector3.up * 1.2f - p));
                cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + $"giris_{i}.png", tex.EncodeToPNG());
                sb.AppendLine($"{i}: yon={i * 45} kam={p:F1}");
            }
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (hk) { hk.karanlik = k0; hk.yagmur = y0; } if (go) Object.DestroyImmediate(go); if (rt) rt.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void GirisAday2()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); GameObject go = null; RenderTexture rt = null; HavaKontrol hk = null; float k0 = 0, y0 = 0;
        try
        {
            var arac = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
            var ates = sc.GetRootGameObjects().First(g => g.name == "KampAtesi").transform;
            var gol = new Vector3(-265, -38, 566);
            hk = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HavaKontrol>()).First(); k0 = hk.karanlik; y0 = hk.yagmur; hk.yagmur = .9f; hk.FlasAyarla(0);
            go = new GameObject("VCek"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sc); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = .1f; cam.farClipPlane = 1500; cam.fieldOfView = 40; var ucd = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); ucd.renderPostProcessing = true;
            rt = new RenderTexture(960, 540, 24); cam.targetTexture = rt; var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            var dir = gol - arac.position; dir.y = 0; dir.Normalize(); var yan = Vector3.Cross(Vector3.up, dir);
            var adaylar = new (float geri, float sag, float h, float k)[] { (9, 3, 1.4f, .25f), (9, 3, 1.4f, .4f), (14, -4, 2.5f, .25f), (14, -4, 2.5f, .4f), (7, 6, 1.0f, .25f), (20, 0, 5f, .3f) };
            int i = 0;
            foreach (var a in adaylar)
            {
                hk.karanlik = a.k;
                var p = arac.position - dir * a.geri + yan * a.sag;
                var ter = Terrain.activeTerrains.FirstOrDefault(t => { var tp = t.transform.position; var s = t.terrainData.size; return p.x >= tp.x && p.x <= tp.x + s.x && p.z >= tp.z && p.z <= tp.z + s.z; });
                p.y = (ter ? ter.SampleHeight(p) + ter.transform.position.y : arac.position.y) + a.h;
                var hedef = arac.position + dir * 25 + Vector3.up * 1f;
                go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(hedef - p));
                cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + $"giris2_{i}.png", tex.EncodeToPNG());
                sb.AppendLine($"{i}: {a} kam={p:F1}"); i++;
            }
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (hk) { hk.karanlik = k0; hk.yagmur = y0; hk.FlasAyarla(0); } if (go) Object.DestroyImmediate(go); if (rt) rt.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void CamurCevre()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var ca = GameObject.Find("CamurAlani").transform; sb.AppendLine($"camur pos={ca.position:F1} ileri={ca.forward:F2} olcek={ca.lossyScale:F1}");
        foreach (var t in Terrain.activeTerrains)
        {
            var td = t.terrainData; var tp = t.transform.position;
            foreach (var ti in td.treeInstances)
            {
                var w = Vector3.Scale(ti.position, td.size) + tp; var y = ca.InverseTransformPoint(w);
                if (Mathf.Abs(y.z) < 30 && Mathf.Abs(y.x) < 25)
                    sb.AppendLine($"agac {td.treePrototypes[ti.prototypeIndex].prefab.name} yerel=({y.x:F1},{y.z:F1}) olcek={ti.heightScale:F2}");
            }
        }
        foreach (var g in sc.GetRootGameObjects()) foreach (var r in g.GetComponentsInChildren<Renderer>())
        { var y = ca.InverseTransformPoint(r.bounds.center); if (Mathf.Abs(y.z) < 30 && Mathf.Abs(y.x) < 25 && r.bounds.size.y > 4) sb.AppendLine($"nesne {AnimationUtility.CalculateTransformPath(r.transform, null)} yerel=({y.x:F1},{y.z:F1}) boy={r.bounds.size.y:F0}"); }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void KurtarmaKur()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        try
        {
            Material Mat(string yol, Color c, float met, float pur)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
                if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, yol); }
                m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", met); m.SetFloat("_Smoothness", pur); EditorUtility.SetDirty(m); return m;
            }
            var halatM = Mat("Assets/Orman/Arac/Halat.mat", new Color(.62f, .55f, .42f), 0, .35f);
            var kancaM = Mat("Assets/Orman/Arac/Kanca.mat", new Color(.55f, .06f, .04f), .6f, .45f);
            var ca = GameObject.Find("CamurAlani").transform;
            var eski = ca.Find("Taslar"); if (eski) Object.DestroyImmediate(eski.gameObject);
            var kok = new GameObject("Taslar").transform; kok.SetParent(ca, false);
            var yerler = new[] { new Vector3(5.6f, 0, -3f), new Vector3(-5.8f, 0, 1.5f), new Vector3(6.2f, 0, 4.5f), new Vector3(-5.4f, 0, -5.5f) };
            var adlar = new[] { "SM_LittleRock_01", "SM_LittleRock_03_GreenMoss", "SM_LittleRock_04", "SM_LittleRock_02_GreenMoss" };
            for (int i = 0; i < 4; i++)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Pizza&Games/Realistic Rocks/Prefabs/{adlar[i]}.prefab");
                var g = (GameObject)PrefabUtility.InstantiatePrefab(pf); PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                g.name = "Tas_" + i; g.transform.SetParent(kok, false);
                foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                var b = g.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
                float yatay = Mathf.Max(b.size.x, b.size.z); float olc = .42f / yatay; g.transform.localScale *= olc;
                // yassı dursun
                g.transform.localScale = Vector3.Scale(g.transform.localScale, new Vector3(1, .6f, 1));
                var w = ca.TransformPoint(yerler[i]); var ter = Terrain.activeTerrains.First(t => { var tp = t.transform.position; var s = t.terrainData.size; return w.x >= tp.x && w.x <= tp.x + s.x && w.z >= tp.z && w.z <= tp.z + s.z; });
                w.y = ter.SampleHeight(w) + ter.transform.position.y; g.transform.position = w; g.transform.rotation = Quaternion.Euler(0, i * 77, 0);
                var b2 = g.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
                g.transform.position += Vector3.up * (w.y - b2.min.y - .03f);
                sb.AppendLine($"tas {i} {adlar[i]} boyut={b2.size:F2} yer={g.transform.position:F1}");
            }
            var arac = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
            float onZ = -99, altY = 99;
            foreach (var mf in arac.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || mf.name.StartsWith("Camur") || mf.name.Contains("Silecek") || mf.name.Contains("Yagmur")) continue;
                var lb = mf.sharedMesh.bounds;
                for (int c = 0; c < 8; c++) { var v = new Vector3((c & 1) == 0 ? lb.min.x : lb.max.x, (c & 2) == 0 ? lb.min.y : lb.max.y, (c & 4) == 0 ? lb.min.z : lb.max.z); var l = arac.InverseTransformPoint(mf.transform.TransformPoint(v)); onZ = Mathf.Max(onZ, l.z); altY = Mathf.Min(altY, l.y); }
            }
            var akis = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<OyunAkisi>(true)).First();
            var k = akis.GetComponent<Kurtarma>(); if (!k) k = akis.gameObject.AddComponent<Kurtarma>();
            k.tasKok = kok; k.halatMat = halatM; k.kancaMat = kancaM; k.kancaYerel = new Vector3(0, altY + .5f, onZ - .08f);
            sb.AppendLine($"arac on z={onZ:F2} alt y={altY:F2} kanca={k.kancaYerel:F2}");
            EditorUtility.SetDirty(k);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc); AssetDatabase.SaveAssets();
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void CekiDemiri()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var arac = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
        foreach (var mr in arac.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue; var m = mf.sharedMesh; var v = m.vertices;
            for (int s = 0; s < m.subMeshCount && s < mr.sharedMaterials.Length; s++)
            {
                var mat = mr.sharedMaterials[s]; if (!mat) continue; var c = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.HasProperty("_Color") ? mat.color : Color.white;
                var tris = m.GetTriangles(s); var on = tris.Select(i => arac.InverseTransformPoint(mf.transform.TransformPoint(v[i]))).Where(p => p.z > 2.0f).ToList();
                if (on.Count == 0) continue;
                bool kirmizi = c.r > .35f && c.g < .25f && c.b < .25f;
                if (!kirmizi && !mat.name.ToLower().Contains("red") && !mat.name.ToLower().Contains("hook") && !mat.name.ToLower().Contains("kanca")) continue;
                foreach (var grp in on.GroupBy(p => p.x > 0))
                {
                    var b = new Bounds(grp.First(), Vector3.zero); foreach (var p in grp) b.Encapsulate(p);
                    sb.AppendLine($"{mr.name} mat={mat.name} renk={c} taraf={(grp.Key ? "+x" : "-x")} merkez={b.center:F3} boyut={b.size:F3} n={grp.Count()}");
                }
            }
        }
        File.WriteAllText(D + "orman.txt", sb.Length > 0 ? sb.ToString() : "bulunamadi");
    }
}
public static partial class VOrman
{
    public static void Obje87()
    {
        var sc = AcOrman(); var arac = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
        var t = arac.GetComponentsInChildren<MeshFilter>(true).First(m => m.name == "Object_87"); var m = t.sharedMesh;
        var b = new Bounds(arac.InverseTransformPoint(t.transform.TransformPoint(m.vertices[0])), Vector3.zero); foreach (var v in m.vertices) b.Encapsulate(arac.InverseTransformPoint(t.transform.TransformPoint(v)));
        File.WriteAllText(D + "orman.txt", $"yol={AnimationUtility.CalculateTransformPath(t.transform, arac)} alt={m.subMeshCount} tri={m.triangles.Length / 3} lokal={b.center:F3} boyut={b.size:F3} matlar={string.Join(",", t.GetComponent<Renderer>().sharedMaterials.Select(x => x ? x.name : "-"))}");
    }
}
public static partial class VOrman
{
    public static void KancaAyir()
    {
        var sb = new System.Text.StringBuilder(); var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var mf = pk.GetComponentsInChildren<MeshFilter>(true).First(m => m.name == "Object_87"); var mr = mf.GetComponent<MeshRenderer>();
            var eskiK = mf.transform.Find("CekiKanca"); if (eskiK) Object.DestroyImmediate(eskiK.gameObject);
            var kaynak = mf.sharedMesh; if (kaynak.name.EndsWith("_KancaSiz")) { var yol0 = AssetDatabase.GetAssetPath(kaynak); kaynak = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Orman/Arac/Object_87_kaynak.asset") ?? kaynak; }
            int si = System.Array.FindIndex(mr.sharedMaterials, x => x && x.name == "redpul");
            // kanca: yalnızca redpul üçgenleri, pivot merkezde
            var v = kaynak.vertices; var n = kaynak.normals; var uv = kaynak.uv; var tr = kaynak.GetTriangles(si);
            var harita = new System.Collections.Generic.Dictionary<int, int>(); var kv = new System.Collections.Generic.List<Vector3>(); var kn = new System.Collections.Generic.List<Vector3>(); var ku = new System.Collections.Generic.List<Vector2>(); var kt = new System.Collections.Generic.List<int>();
            foreach (var i in tr) { if (!harita.TryGetValue(i, out var j)) { j = kv.Count; harita[i] = j; kv.Add(v[i]); if (n.Length > 0) kn.Add(n[i]); if (uv.Length > 0) ku.Add(uv[i]); } kt.Add(j); }
            var b = new Bounds(kv[0], Vector3.zero); foreach (var p in kv) b.Encapsulate(p); var mrk = b.center;
            for (int i = 0; i < kv.Count; i++) kv[i] -= mrk;
            var km = new Mesh { name = "CekiKanca" }; km.SetVertices(kv); if (kn.Count > 0) km.SetNormals(kn); if (ku.Count > 0) km.SetUVs(0, ku); km.SetTriangles(kt, 0); km.RecalculateBounds();
            var kyol = "Assets/Orman/Arac/CekiKanca.asset"; AssetDatabase.DeleteAsset(kyol); AssetDatabase.CreateAsset(km, kyol);
            // tampon: redpul alt parçası boş
            if (!AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Orman/Arac/Object_87_kaynak.asset")) { }
            var tm = Object.Instantiate(kaynak); tm.name = "Object_87_KancaSiz"; tm.SetTriangles(new int[0], si);
            var tyol = "Assets/Orman/Arac/Object_87_KancaSiz.asset"; AssetDatabase.DeleteAsset(tyol); AssetDatabase.CreateAsset(tm, tyol); mf.sharedMesh = tm;
            var g = new GameObject("CekiKanca"); g.transform.SetParent(mf.transform, false); g.transform.localPosition = mrk;
            g.AddComponent<MeshFilter>().sharedMesh = km; g.AddComponent<MeshRenderer>().sharedMaterial = mr.sharedMaterials[si];
            var yerel = pk.transform.InverseTransformPoint(g.transform.position);
            sb.AppendLine($"kanca ucgen={kt.Count / 3} merkez(arac)={yerel:F3} boyut={b.size:F3} kaynak={kaynak.name}");
            PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { PrefabUtility.UnloadPrefabContents(pk); }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void KurtarmaSes()
    {
        var sb = new System.Text.StringBuilder();
        AudioClip C(string ad) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Orman/AracSes/" + ad); sb.AppendLine(ad + " " + (c ? c.length.ToString("F1") + " sn" : "YOK")); return c; }
        var fren = C("Fren.wav"); var ip = C("ropesound.wav"); var al = C("TasAl.wav"); var koy = C("TasKoy.wav");
        var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try { var a = pk.GetComponentInChildren<AracSes>(true); a.frenSes = fren; PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab); sb.AppendLine("fren baglandi"); }
        finally { PrefabUtility.UnloadPrefabContents(pk); }
        var sc = AcOrman(); var k = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Kurtarma>(true)).First();
        k.tasAlSes = al; k.tasKoySes = koy; k.sarmaSes = ip; k.vincSes = ip; EditorUtility.SetDirty(k);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void TasIncele()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var kok = GameObject.Find("CamurAlani").transform.Find("Taslar");
        foreach (Transform t in kok)
        {
            sb.AppendLine($"{t.name} olcek={t.lossyScale:F3} aktif={t.gameObject.activeInHierarchy} lod={(t.GetComponentInChildren<LODGroup>() != null)}");
            foreach (var r in t.GetComponentsInChildren<Renderer>(true)) sb.AppendLine($"   {r.name} acik={r.enabled} aktif={r.gameObject.activeInHierarchy} sinir={r.bounds.size:F2} mat={string.Join(",", r.sharedMaterials.Select(m => m ? m.name + "/" + m.shader.name + (m.shader.isSupported ? "" : "(DESTEKSIZ)") : "-"))}");
            var lg = t.GetComponentInChildren<LODGroup>(); if (lg) sb.AppendLine("   lodlar=" + string.Join(" ", lg.GetLODs().Select(l => l.screenRelativeTransitionHeight.ToString("F3") + ":" + l.renderers.Length)));
        }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void TasMalzeme()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        if (!AssetDatabase.IsValidFolder("Assets/Orman/Tas")) AssetDatabase.CreateFolder("Assets/Orman", "Tas");
        var kok = GameObject.Find("CamurAlani").transform.Find("Taslar");
        foreach (var r in kok.GetComponentsInChildren<Renderer>(true))
        {
            var eski = r.sharedMaterial; var yol = $"Assets/Orman/Tas/{eski.name.Replace("M_", "Tas_")}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(yol);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, yol); }
            Texture renk = null, normal = null;
            foreach (var ad in eski.GetTexturePropertyNames())
            {
                var tx = eski.GetTexture(ad); if (!tx) continue; var a = ad.ToLower();
                sb.AppendLine($"  {eski.name}.{ad} = {tx.name}");
                if (a.Contains("normal") || a.Contains("bump")) normal = tx; else if (!renk && (a.Contains("color") || a.Contains("albedo") || a.Contains("main") || a.Contains("base") || a.Contains("diffuse"))) renk = tx;
            }
            if (renk) m.SetTexture("_BaseMap", renk);
            if (normal) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
            m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", .3f); m.SetFloat("_Metallic", 0); EditorUtility.SetDirty(m);
            r.sharedMaterial = m; sb.AppendLine($"{r.name}: {yol} renk={(renk ? renk.name : "-")} normal={(normal ? normal.name : "-")}");
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc); AssetDatabase.SaveAssets();
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void GovdeOlc()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); var adlar = new System.Collections.Generic.List<string>(); var rler = new System.Collections.Generic.List<float>();
        foreach (var pr in Terrain.activeTerrains.SelectMany(t => t.terrainData.treePrototypes).Select(p => p.prefab).Where(p => p).Distinct())
        {
            var lg = pr.GetComponentInChildren<LODGroup>(); var rs = lg ? lg.GetLODs()[0].renderers : pr.GetComponentsInChildren<Renderer>();
            var uz = new System.Collections.Generic.List<float>();
            foreach (var r in rs)
            {
                var mf = r ? r.GetComponent<MeshFilter>() : null; if (!mf || !mf.sharedMesh) continue; var m = mf.sharedMesh;
                if (!m.isReadable) { var yol = AssetDatabase.GetAssetPath(m); var imp = AssetImporter.GetAtPath(yol) as ModelImporter; if (imp) { imp.isReadable = true; imp.SaveAndReimport(); m = mf.sharedMesh; } }
                if (!m.isReadable) { sb.AppendLine(pr.name + " okunamadi"); continue; }
                var vs = m.vertices.Select(v => pr.transform.InverseTransformPoint(mf.transform.TransformPoint(v))).ToArray(); var tr = m.triangles; const float H = .9f;
                for (int i = 0; i < tr.Length; i += 3)
                    for (int e = 0; e < 3; e++)
                    {
                        var a1 = vs[tr[i + e]]; var b1 = vs[tr[i + (e + 1) % 3]];
                        if ((a1.y - H) * (b1.y - H) >= 0) continue;
                        var q = Vector3.Lerp(a1, b1, (H - a1.y) / (b1.y - a1.y)); float d = new Vector2(q.x, q.z).magnitude; if (d < 1.2f) uz.Add(d);
                    }
            }
            if (uz.Count == 0) { sb.AppendLine(pr.name + " nokta yok"); continue; }
            uz.Sort(); float r50 = uz[uz.Count / 2], r80 = uz[(int)(uz.Count * .8f)];
            adlar.Add(pr.name); rler.Add(r50); sb.AppendLine($"{pr.name}: n={uz.Count} r50={r50:F3} r80={r80:F3} max={uz[uz.Count - 1]:F3}");
        }
        var k = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Kurtarma>(true)).First(); k.agacAd = adlar.ToArray(); k.agacR = rler.ToArray(); EditorUtility.SetDirty(k);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void TasStatikKaldir()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var kok = GameObject.Find("CamurAlani").transform.Find("Taslar");
        foreach (var t in kok.GetComponentsInChildren<Transform>(true)) { sb.AppendLine($"{t.name} once={GameObjectUtility.GetStaticEditorFlags(t.gameObject)}"); GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0); }
        var ust = kok.parent; sb.AppendLine($"CamurAlani statik={GameObjectUtility.GetStaticEditorFlags(ust.gameObject)}");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void KonsolEkranBul()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var arac = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
        foreach (var mr in arac.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue; var m = mf.sharedMesh; var v = m.vertices;
            for (int s = 0; s < m.subMeshCount && s < mr.sharedMaterials.Length; s++)
            {
                var mat = mr.sharedMaterials[s]; if (!mat) continue;
                var pts = m.GetTriangles(s).Select(i => arac.InverseTransformPoint(mf.transform.TransformPoint(v[i]))).ToList(); if (pts.Count == 0) continue;
                var b = new Bounds(pts[0], Vector3.zero); foreach (var p in pts) b.Encapsulate(p);
                if (Mathf.Abs(b.center.x) < .25f && b.center.y > .7f && b.center.y < 1.2f && b.center.z > .7f && b.center.z < 1.25f && b.size.magnitude < .6f)
                    sb.AppendLine($"{mr.name}#{s} mat={mat.name} shader={mat.shader.name} merkez={b.center:F3} boyut={b.size:F3} tri={pts.Count / 3} tex={(mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") ? mat.GetTexture("_BaseMap").name : "-")} emis={(mat.HasProperty("_EmissionMap") && mat.GetTexture("_EmissionMap") ? mat.GetTexture("_EmissionMap").name : "-")}");
            }
        }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void KonsolBak()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); GameObject go = null; RenderTexture rt = null; GameObject lg = null;
        try
        {
            var arac = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
            // dörtlü düğmesinin üstündeki bölgede üçgen yoğunluğu: alt parçalar
            foreach (var mr in arac.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue; var m = mf.sharedMesh; var v = m.vertices;
                for (int s = 0; s < m.subMeshCount && s < mr.sharedMaterials.Length; s++)
                {
                    var tr = m.GetTriangles(s); int n = 0; var b = new Bounds(); bool ilk = true;
                    for (int i = 0; i < tr.Length; i += 3) { var c = arac.InverseTransformPoint(mf.transform.TransformPoint((v[tr[i]] + v[tr[i + 1]] + v[tr[i + 2]]) / 3)); if (Mathf.Abs(c.x) < .17f && c.y > .87f && c.y < 1.08f && c.z > .78f && c.z < 1.0f) { n++; if (ilk) { b = new Bounds(c, Vector3.zero); ilk = false; } else b.Encapsulate(c); } }
                    if (n > 0) sb.AppendLine($"{mr.name}#{s} mat={mr.sharedMaterials[s]?.name} n={n} merkez={b.center:F3} boyut={b.size:F3}");
                }
            }
            go = new GameObject("VCek"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sc); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = .02f; cam.fieldOfView = 50;
            lg = new GameObject("VIsik"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lg, sc); var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 3; l.intensity = 4; lg.transform.position = arac.TransformPoint(new Vector3(0, 1.3f, .3f));
            rt = new RenderTexture(900, 600, 24); cam.targetTexture = rt; var tex = new Texture2D(900, 600, TextureFormat.RGB24, false);
            go.transform.position = arac.TransformPoint(new Vector3(0, 1.15f, .25f)); go.transform.LookAt(arac.TransformPoint(new Vector3(0, .93f, .9f)));
            cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 900, 600), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + "konsol.png", tex.EncodeToPNG());
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (go) Object.DestroyImmediate(go); if (lg) Object.DestroyImmediate(lg); if (rt) rt.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void EkranKose()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); GameObject go = null;
        try
        {
            var arac = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracIsik>(true)).First().transform;
            go = new GameObject("VCek"); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = .02f; cam.fieldOfView = 50; cam.targetTexture = new RenderTexture(900, 600, 24);
            go.transform.position = arac.TransformPoint(new Vector3(0, 1.15f, .25f)); go.transform.LookAt(arac.TransformPoint(new Vector3(0, .93f, .9f)));
            var tris = new System.Collections.Generic.List<(Vector3, Vector3, Vector3)>();
            foreach (var mf in arac.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || !mf.sharedMesh.isReadable || !mf.GetComponent<MeshRenderer>()) continue; var v = mf.sharedMesh.vertices; var t = mf.sharedMesh.triangles;
                for (int i = 0; i < t.Length; i += 3) { var a = mf.transform.TransformPoint(v[t[i]]); var l = arac.InverseTransformPoint(a); if (Mathf.Abs(l.x) > .4f || l.y < .6f || l.y > 1.2f || l.z < .6f || l.z > 1.2f) continue; tris.Add((a, mf.transform.TransformPoint(v[t[i + 1]]), mf.transform.TransformPoint(v[t[i + 2]]))); }
            }
            foreach (var px in new[] { new Vector2(452, 445), new Vector2(372, 400), new Vector2(536, 400), new Vector2(372, 494), new Vector2(536, 494) })
            {
                var ray = cam.ScreenPointToRay(new Vector3(px.x, 600 - px.y, 0)); float en = 99; Vector3 nn = Vector3.zero;
                foreach (var (a, b, c) in tris)
                {
                    var e1 = b - a; var e2 = c - a; var p = Vector3.Cross(ray.direction, e2); float det = Vector3.Dot(e1, p); if (Mathf.Abs(det) < 1e-9f) continue; float inv = 1 / det;
                    var tv = ray.origin - a; float u = Vector3.Dot(tv, p) * inv; if (u < 0 || u > 1) continue; var q = Vector3.Cross(tv, e1); float w = Vector3.Dot(ray.direction, q) * inv; if (w < 0 || u + w > 1) continue;
                    float d = Vector3.Dot(e2, q) * inv; if (d > .05f && d < en) { en = d; nn = Vector3.Cross(e1, e2).normalized; }
                }
                var hp = ray.origin + ray.direction * en; sb.AppendLine($"{px} -> yerel={arac.InverseTransformPoint(hp):F3} normal={arac.InverseTransformDirection(nn):F2} d={en:F2}");
            }
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (go) Object.DestroyImmediate(go); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void RadyoKur()
    {
        var sb = new System.Text.StringBuilder();
        string[] ad = { "RadioSongTr1", "RadioSongEn2", "RadioSongEn3", "RadioSongEn4" }; string[] fr = { "94.2", "101.5", "88.3", "104.7" }; string[] isim = { "Göl FM", "Night Drive", "Pine Radio", "Storm 104" };
        var ist = new Radyo.Istasyon[ad.Length];
        for (int i = 0; i < ad.Length; i++)
        {
            var yol = "Assets/Orman/Radyo/" + ad[i] + ".mp3"; var imp = (AudioImporter)AssetImporter.GetAtPath(yol);
            var ay = imp.defaultSampleSettings; ay.loadType = AudioClipLoadType.Streaming; imp.defaultSampleSettings = ay; imp.forceToMono = false; imp.SaveAndReimport();
            ist[i] = new Radyo.Istasyon { frekans = fr[i], ad = isim[i], sarki = AssetDatabase.LoadAssetAtPath<AudioClip>(yol) };
            sb.AppendLine($"{ad[i]} uzunluk={(ist[i].sarki ? ist[i].sarki.length : -1):F0}s");
        }
        var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try { var r = pk.GetComponent<Radyo>() ?? pk.AddComponent<Radyo>(); r.istasyonlar = ist; PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab); sb.AppendLine("kok=" + pk.name + " arac=" + (pk.GetComponent<AracKontrol>() != null)); }
        finally { PrefabUtility.UnloadPrefabContents(pk); }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void RadyoKis()
    {
        var pk = PrefabUtility.LoadPrefabContents(AracPrefab);
        try { var r = pk.GetComponent<Radyo>(); r.kabinSes = .3f; r.disSes = .18f; PrefabUtility.SaveAsPrefabAsset(pk, AracPrefab); File.WriteAllText(D + "orman.txt", $"kabin={r.kabinSes} dis={r.disSes}"); }
        finally { PrefabUtility.UnloadPrefabContents(pk); }
    }
}
public static partial class VOrman
{
    public static void CikisBak()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); GameObject go = null; RenderTexture rt = null;
        try
        {
            var rota = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).First(t => t.name == "Rota");
            foreach (Transform c in rota) sb.AppendLine($"{c.name} {c.position:F1}");
            foreach (var t in Terrain.activeTerrains) sb.AppendLine($"terrain {t.name} {t.transform.position:F0} {t.terrainData.size:F0}");
            var cik = rota.Find("5_Cikis"); var yok = rota.Find("4_Camur");
            go = new GameObject("VCek"); var cam = go.AddComponent<Camera>(); cam.fieldOfView = 60; cam.farClipPlane = 2000; rt = new RenderTexture(960, 540, 24); cam.targetTexture = rt; var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            var yon = (cik.position - yok.position); yon.y = 0; yon.Normalize();
            int i = 0;
            foreach (var (p, l) in new[] { (cik.position - yon * 25 + Vector3.up * 3, cik.position + yon * 30), (cik.position + Vector3.up * 2, cik.position + yon * 100), (cik.position + Vector3.up * 40 - yon * 60, cik.position + yon * 40) })
            {
                go.transform.position = p; go.transform.LookAt(l); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + $"cikis_{i++}.png", tex.EncodeToPNG());
            }
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (go) Object.DestroyImmediate(go); if (rt) rt.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
