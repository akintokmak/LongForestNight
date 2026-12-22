using System.IO; using System.Linq; using UnityEditor; using UnityEngine;
public static partial class VOrman
{
    public static void SahneBak()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); sb.AppendLine($"sahne kirli={sc.isDirty} yol={sc.path}");
        foreach (var g in sc.GetRootGameObjects()) sb.AppendLine($"kok {g.name} poz={g.transform.position:F1}");
        foreach (var a in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AudioSource>(true))) sb.AppendLine($"ses {a.transform.parent?.name}/{a.name} klip={a.clip?.name} vol={a.volume} loop={a.loop} play={a.playOnAwake} 3d={a.spatialBlend}");
        foreach (var t in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)))
        { var src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(t.gameObject); var yol = src ? AssetDatabase.GetAssetPath(src) : ""; if (yol.Contains("camp-fire")) sb.AppendLine($"kamp atesi {t.name} poz={t.position:F2} olcek={t.lossyScale:F2} yol={yol} kok={t.root.name}"); }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    static Texture2D YumusakDoku(string yol, int n, float sertlik)
    {
        if (!File.Exists(yol))
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f - .5f, n / 2f - .5f)) / (n / 2f); float a = Mathf.Pow(Mathf.Clamp01(1 - d), sertlik); t.SetPixel(x, y, new Color(1, 1, 1, a)); }
            t.Apply(); File.WriteAllBytes(yol, t.EncodeToPNG()); AssetDatabase.ImportAsset(yol);
            var ti = (TextureImporter)AssetImporter.GetAtPath(yol); ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
    }
    static Material ParcacikMat(string yol, Texture2D t, bool toplamali, Color c)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetTexture("_BaseMap", t); m.SetColor("_BaseColor", c); m.SetFloat("_Surface", 1); m.SetFloat("_Blend", toplamali ? 2 : 0);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", toplamali ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; m.SetOverrideTag("RenderType", "Transparent"); EditorUtility.SetDirty(m); return m;
    }
    static ParticleSystem Parcacik(Transform ust, string ad, Material m, System.Action<ParticleSystem> ayar)
    {
        var g = new GameObject(ad); g.transform.SetParent(ust, false); g.transform.localRotation = Quaternion.Euler(-90, 0, 0);
        var ps = g.AddComponent<ParticleSystem>(); var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        var main = ps.main; main.simulationSpace = ParticleSystemSimulationSpace.World; main.playOnAwake = true; main.loop = true;
        ayar(ps); return ps;
    }

    public static void KampAtesiKur()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); var onceki = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEngine.SceneManagement.SceneManager.SetActiveScene(sc);
        try
        {
            var kok = sc.GetRootGameObjects().FirstOrDefault(g => g.name == "KampAtesi" || g.name == "model"); if (!kok) { sb.AppendLine("kamp atesi yok"); return; }
            kok.name = "KampAtesi";
            foreach (var c in kok.transform.Cast<Transform>().Where(c => c.name == "Efekt").ToArray()) Object.DestroyImmediate(c.gameObject);
            const string k = "Assets/Orman/camp-fire/";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(k + "KampAtesi.mat"); if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, k + "KampAtesi.mat"); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(k + "08_-_Default_albedo.jpg")); mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(k + "textures/08_-_Default_AO.jpg")); mat.SetFloat("_Smoothness", .2f); mat.SetFloat("_Metallic", 0);
            mat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(k + "textures/08_-_Default_emissive.jpg")); mat.SetColor("_EmissionColor", new Color(1f, .42f, .12f) * 2.5f); mat.EnableKeyword("_EMISSION"); mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; EditorUtility.SetDirty(mat);
            var rs = kok.GetComponentsInChildren<MeshRenderer>().ToArray(); foreach (var r in rs) r.sharedMaterials = r.sharedMaterials.Select(_ => mat).ToArray();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); sb.AppendLine($"ates sinir {b.center:F2} {b.size:F2}");
            var ef = new GameObject("Efekt").transform; ef.SetParent(kok.transform, false); ef.position = new Vector3(b.center.x, b.min.y + b.size.y * .35f, b.center.z); ef.rotation = Quaternion.identity; ef.localScale = Vector3.one / kok.transform.lossyScale.x;
            float yar = Mathf.Min(b.extents.x, b.extents.z) * .45f;
            var lg = new GameObject("Isik"); lg.transform.SetParent(ef, false); lg.transform.localPosition = Vector3.up * .5f; var li = lg.AddComponent<Light>(); li.type = LightType.Point; li.color = new Color(1, .55f, .25f); li.range = 9; li.intensity = 2.2f; li.shadows = LightShadows.None;
            var alevT = YumusakDoku("Assets/Orman/camp-fire/Alev.png", 64, 1.6f); var dumanT = YumusakDoku("Assets/Orman/camp-fire/Duman.png", 64, 2.5f);
            var alevM = ParcacikMat(k + "Alev.mat", alevT, true, new Color(1, .6f, .25f, 1)); var dumanM = ParcacikMat(k + "Duman.mat", dumanT, false, new Color(.35f, .33f, .32f, .35f));
            var alev = Parcacik(ef, "Alev", alevM, ps =>
            {
                var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(.5f, .9f); m.startSpeed = new ParticleSystem.MinMaxCurve(.6f, 1.2f); m.startSize = new ParticleSystem.MinMaxCurve(.35f, .65f); m.maxParticles = 80;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8; sh.radius = yar;
                var e = ps.emission; e.rateOverTime = 26;
                var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(new Color(1, .85f, .4f), 0), new GradientColorKey(new Color(1, .45f, .1f), .45f), new GradientColorKey(new Color(.6f, .1f, .02f), 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.9f, .12f), new GradientAlphaKey(.5f, .6f), new GradientAlphaKey(0, 1) }); col.color = gr;
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, .2f));
                var no = ps.noise; no.enabled = true; no.strength = .35f; no.frequency = 1.5f;
            });
            var kiv = Parcacik(ef, "Kivilcim", alevM, ps =>
            {
                var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(.8f, 1.8f); m.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.6f); m.startSize = new ParticleSystem.MinMaxCurve(.03f, .06f); m.gravityModifier = -.05f; m.maxParticles = 30; m.startColor = new Color(1, .7f, .3f);
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 20; sh.radius = yar * .6f; var e = ps.emission; e.rateOverTime = 3;
                var no = ps.noise; no.enabled = true; no.strength = .8f; no.frequency = 2;
            });
            var dum = Parcacik(ef, "Duman", dumanM, ps =>
            {
                var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(3, 5); m.startSpeed = new ParticleSystem.MinMaxCurve(.4f, .8f); m.startSize = new ParticleSystem.MinMaxCurve(.6f, 1.1f); m.maxParticles = 40; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 10; sh.radius = yar; sh.position = new Vector3(0, 0, .6f);
                var e = ps.emission; e.rateOverTime = 2;
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 3));
                var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.6f, .2f), new GradientAlphaKey(0, 1) }); col.color = gr;
                var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(.2f, .5f); vel.y = new ParticleSystem.MinMaxCurve(0, 0); vel.z = new ParticleSystem.MinMaxCurve(0, .2f);
            });
            void SesKur(string yol) { var ai = (AudioImporter)AssetImporter.GetAtPath(yol); var ss = ai.defaultSampleSettings; ss.loadType = AudioClipLoadType.CompressedInMemory; ss.compressionFormat = AudioCompressionFormat.Vorbis; ss.quality = .6f; ai.defaultSampleSettings = ss; ai.SaveAndReimport(); }
            SesKur("Assets/Orman/AtesSes/619040__mrrap4food__small-camp-fire.mp3"); SesKur("Assets/Orman/AtesSes/freesound_community-match-sizzle-03-86273 (1).mp3");
            AudioSource Ses(string ad, string yol, bool dongu) { var g = new GameObject(ad); g.transform.SetParent(ef, false); var a = g.AddComponent<AudioSource>(); a.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(yol); a.loop = dongu; a.playOnAwake = dongu; a.spatialBlend = 1; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 1.5f; a.maxDistance = 18; a.dopplerLevel = 0; return a; }
            var ca = Ses("CitirtiSesi", "Assets/Orman/AtesSes/619040__mrrap4food__small-camp-fire.mp3", true); var cz = Ses("CizirtiSesi", "Assets/Orman/AtesSes/freesound_community-match-sizzle-03-86273 (1).mp3", false);
            var ka = kok.GetComponent<KampAtesi>(); if (!ka) ka = kok.AddComponent<KampAtesi>(); ka.isik = li; ka.alev = alev; ka.kivilcim = kiv; ka.duman = dum; ka.citirti = ca; ka.cizirti = cz;
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
            sb.AppendLine($"tamam, ses {ca.clip?.length:F0}sn / {cz.clip?.length:F1}sn");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (onceki.IsValid()) UnityEngine.SceneManagement.SceneManager.SetActiveScene(onceki); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }

    public static void KampAtesiCek()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); GameObject go = null; RenderTexture rt = null;
        try
        {
            var kok = sc.GetRootGameObjects().First(g => g.name == "KampAtesi"); var hk = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HavaKontrol>()).First();
            foreach (var ps in kok.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(3, false, true);
            go = new GameObject("VCek"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sc); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = .05f; cam.farClipPlane = 400; go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            rt = new RenderTexture(960, 540, 24); cam.targetTexture = rt; var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            var c = kok.transform.Find("Efekt").position;
            void Cek(string ad, float kar, Vector3 p) { hk.karanlik = kar; hk.FlasAyarla(0); go.transform.position = p; go.transform.LookAt(c + Vector3.up * .3f); cam.fieldOfView = 50; for (int i = 0; i < 2; i++) cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + "ates_" + ad + ".png", tex.EncodeToPNG()); }
            Cek("1_aksam", 0, c + new Vector3(2.5f, 1.6f, -2.5f)); Cek("2_gece", .8f, c + new Vector3(2.5f, 1.6f, -2.5f));
            hk.karanlik = 0; hk.FlasAyarla(0); sb.AppendLine("tamam");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (go) Object.DestroyImmediate(go); if (rt) rt.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
