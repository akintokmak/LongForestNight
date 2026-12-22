using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class VOrman
{
    // Gece/yağmur altyapısı: gündüz bake verisini kapat, gece volume, yağmur, şimşek ışığı, HavaKontrol
    public static void Hava()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var onceki = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEngine.SceneManagement.SceneManager.SetActiveScene(sc);
        try
        {
            // 1) gündüz pişirilmiş ışık: lightmap/probe/yansıma kapat (gece parlamasın)
            Lightmapping.lightingDataAsset = null; LightmapSettings.lightmaps = new LightmapData[0];
            var ls = Lightmapping.lightingSettings; if (ls != null) { var kopya = Object.Instantiate(ls); kopya.bakedGI = false; kopya.realtimeGI = false; var lyol = "Assets/Orman/OrmanIsik.lighting"; AssetDatabase.DeleteAsset(lyol); AssetDatabase.CreateAsset(kopya, lyol); Lightmapping.lightingSettings = kopya; }
            foreach (var p in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ReflectionProbe>(true))) p.gameObject.SetActive(false);
            int lmT = 0, lmR = 0;
            foreach (var t in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Terrain>(true))) { t.lightmapIndex = -1; t.realtimeLightmapIndex = -1; lmT++; var f = GameObjectUtility.GetStaticEditorFlags(t.gameObject); GameObjectUtility.SetStaticEditorFlags(t.gameObject, f & ~StaticEditorFlags.ContributeGI); }
            foreach (var mr in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(true))) { if (mr.lightmapIndex >= 0 && mr.lightmapIndex < 0xFFFE) { mr.lightmapIndex = -1; lmR++; } var f = GameObjectUtility.GetStaticEditorFlags(mr.gameObject); if ((f & StaticEditorFlags.ContributeGI) != 0) GameObjectUtility.SetStaticEditorFlags(mr.gameObject, f & ~StaticEditorFlags.ContributeGI); mr.receiveGI = ReceiveGI.LightProbes; }
            sb.AppendLine($"lightmap sifirlanan arazi {lmT}, renderer {lmR}");
            foreach (var g in sc.GetRootGameObjects().Where(g => g.name == "LightProbes")) g.SetActive(false);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = null; RenderSettings.reflectionIntensity = 0.4f;
            // 2) gökyüzü malzemesinin kopyası (demo malzemesi değişmesin)
            var gokYol = "Assets/Orman/GokOrman.mat";
            if (!File.Exists(gokYol)) AssetDatabase.CreateAsset(new Material(RenderSettings.skybox), gokYol);
            var gok = AssetDatabase.LoadAssetAtPath<Material>(gokYol); RenderSettings.skybox = gok;
            // 3) gece volume profili
            var prYol = "Assets/Orman/GeceProfil.asset";
            var pr = AssetDatabase.LoadAssetAtPath<VolumeProfile>(prYol);
            if (!pr)
            {
                pr = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(pr, prYol);
                var ca = pr.Add<ColorAdjustments>(true); ca.saturation.value = -28; ca.postExposure.value = 0.15f; ca.colorFilter.value = new Color(.82f, .9f, 1f);
                var vg = pr.Add<Vignette>(true); vg.intensity.value = .42f; vg.smoothness.value = .5f;
                var bl = pr.Add<Bloom>(true); bl.threshold.value = 1.1f; bl.intensity.value = .9f; bl.tint.value = new Color(.85f, .9f, 1f);
                foreach (var c in pr.components) AssetDatabase.AddObjectToAsset(c, pr);
                EditorUtility.SetDirty(pr); AssetDatabase.SaveAssets();
            }
            foreach (var g in sc.GetRootGameObjects().Where(g => g.name == "Hava")) Object.DestroyImmediate(g);
            var kok = new GameObject("Hava"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(kok, sc);
            var vgo = new GameObject("GeceVolume"); vgo.transform.SetParent(kok.transform); var vol = vgo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 5; vol.sharedProfile = pr; vol.weight = 0;
            // 4) şimşek ışığı
            var sgo = new GameObject("SimsekIsigi"); sgo.transform.SetParent(kok.transform); sgo.transform.rotation = Quaternion.Euler(55, 150, 0);
            var sl = sgo.AddComponent<Light>(); sl.type = LightType.Directional; sl.color = new Color(.78f, .85f, 1f); sl.intensity = 0; sl.shadows = LightShadows.None; sl.enabled = false;
            // 5) yağmur
            var yYol = "Assets/Orman/YagmurDamla.png";
            if (!File.Exists(yYol))
            {
                var t = new Texture2D(8, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++) for (int x = 0; x < 8; x++) { float a = Mathf.Clamp01(1 - Mathf.Abs(x - 3.5f) / 3.5f) * Mathf.Sin(Mathf.PI * y / 63f); t.SetPixel(x, y, new Color(1, 1, 1, a * a)); }
                t.Apply(); File.WriteAllBytes(yYol, t.EncodeToPNG()); AssetDatabase.ImportAsset(yYol);
                var ti = (TextureImporter)AssetImporter.GetAtPath(yYol); ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
            }
            var mYol = "Assets/Orman/Yagmur.mat";
            var ym = AssetDatabase.LoadAssetAtPath<Material>(mYol);
            if (!ym) { ym = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(ym, mYol); }
            ym.SetFloat("_Surface", 1); ym.SetFloat("_Blend", 0); ym.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(yYol)); ym.SetColor("_BaseColor", new Color(.75f, .8f, .9f, .5f));
            ym.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); ym.renderQueue = 3000; ym.SetOverrideTag("RenderType", "Transparent");
            ym.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); ym.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); ym.SetFloat("_ZWrite", 0); EditorUtility.SetDirty(ym);
            var pgo = new GameObject("Yagmur"); pgo.transform.SetParent(kok.transform); pgo.transform.rotation = Quaternion.Euler(90, 0, 0);
            var ps = pgo.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.duration = 5; main.loop = true; main.startLifetime = 1.1f; main.startSpeed = new ParticleSystem.MinMaxCurve(15, 19); main.startSize = new ParticleSystem.MinMaxCurve(.02f, .035f);
            main.startColor = new Color(.8f, .85f, .95f, .55f); main.maxParticles = 4000; main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = .4f; main.playOnAwake = true;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(34, 34, 1);
            var em = ps.emission; em.rateOverTime = 0;
            var ve = ps.velocityOverLifetime; ve.enabled = true; ve.space = ParticleSystemSimulationSpace.World; ve.x = new ParticleSystem.MinMaxCurve(1.2f, 2f); ve.y = new ParticleSystem.MinMaxCurve(0, 0); ve.z = new ParticleSystem.MinMaxCurve(.4f, .8f);
            var pr2 = pgo.GetComponent<ParticleSystemRenderer>(); pr2.renderMode = ParticleSystemRenderMode.Stretch; pr2.velocityScale = .055f; pr2.lengthScale = 1.5f; pr2.sharedMaterial = ym; pr2.shadowCastingMode = ShadowCastingMode.Off; pr2.receiveShadows = false;
            // 6) kontrol
            var hk = kok.AddComponent<HavaKontrol>();
            hk.gunes = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(true)).First(l => l.name == "MorningSun");
            sb.AppendLine($"gunes eski mod={hk.gunes.lightmapBakeType}"); hk.gunes.lightmapBakeType = LightmapBakeType.Realtime; sl.lightmapBakeType = LightmapBakeType.Realtime;
            hk.simsekIsigi = sl; hk.geceVolume = vol; hk.yagmurPS = ps; hk.gokyuzu = gok;
            hk.karanlik = 0; hk.yagmur = 0; hk.Uygula();
            // sesler
            void SesAyar(string yol, AudioClipLoadType tip) { var ai = (AudioImporter)AssetImporter.GetAtPath(yol); var ss = ai.defaultSampleSettings; ss.loadType = tip; ss.compressionFormat = AudioCompressionFormat.Vorbis; ss.quality = .6f; ai.defaultSampleSettings = ss; ai.SaveAndReimport(); }
            SesAyar("Assets/Orman/Sesler/Yagmur.mp3", AudioClipLoadType.Streaming); SesAyar("Assets/Orman/Sesler/GokGurultusu.wav", AudioClipLoadType.CompressedInMemory);
            var ys = new GameObject("YagmurSesi").AddComponent<AudioSource>(); ys.transform.SetParent(kok.transform); ys.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Orman/Sesler/Yagmur.mp3"); ys.loop = true; ys.playOnAwake = false; ys.spatialBlend = 0; ys.volume = 0;
            var gs = new GameObject("GokGurultusu").AddComponent<AudioSource>(); gs.transform.SetParent(kok.transform); gs.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Orman/Sesler/GokGurultusu.wav"); gs.loop = false; gs.playOnAwake = false; gs.spatialBlend = 0;
            SesAyar("Assets/Orman/Sesler/ormanses.wav", AudioClipLoadType.Streaming);
            var os = new GameObject("OrmanSesi").AddComponent<AudioSource>(); os.transform.SetParent(kok.transform); os.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Orman/Sesler/ormanses.wav"); os.loop = true; os.playOnAwake = true; os.spatialBlend = 0; os.volume = .55f;
            hk.yagmurSes = ys; hk.gokGurultusu = gs; hk.ormanSes = os; sb.AppendLine($"ses yagmur={ys.clip?.length:F0}sn gok={gs.clip?.length:F0}sn");
            var ha = kok.AddComponent<HavaAkisi>();
            { var ts = MerkezAraziler(sc); var r = Rota(); var yy = YolYukseklik(ts, r, out int ci); ha.rota = r.Select((q, i) => new Vector3(q.x, yy[i], q.y)).ToArray(); sb.AppendLine($"akis rota {ha.rota.Length} nokta, camur {ci}"); }
            EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
            sb.AppendLine("tamam");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (onceki.IsValid()) UnityEngine.SceneManagement.SceneManager.SetActiveScene(onceki); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }

    // Hava durumlarını sırayla çek
    public static void HavaCek()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); var eskiAktif = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        GameObject go = null; RenderTexture rt = null; HavaKontrol hk = null;
        try
        {
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(sc);
            hk = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HavaKontrol>()).First();
            var ts = MerkezAraziler(sc); var r = Rota(); var yy = YolYukseklik(ts, r, out int ci); var K = KampNokta(); float ky = ZeminY(ts, K);
            var anaKam = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>()).First();
            go = new GameObject("VCekKamera"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sc);
            var cam = go.AddComponent<Camera>(); cam.fieldOfView = 60; cam.farClipPlane = 600; cam.nearClipPlane = .1f; go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            anaKam.tag = "Untagged"; go.tag = "MainCamera";
            void Cek(string ad, Vector3 g, Vector3 h, float k, float y, float flas = 0)
            {
                go.transform.position = g; go.transform.LookAt(h);
                hk.karanlik = k; hk.yagmur = y; hk.FlasAyarla(flas);
                if (y > 0) { hk.LateUpdateDisi(); hk.yagmurPS.Clear(); var em = hk.yagmurPS.emission; hk.yagmurPS.Simulate(1.5f, true, true); }
                else hk.yagmurPS.Clear();
                for (int i = 0; i < 3; i++) cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(D + "hava_" + ad + ".png", tex.EncodeToPNG());
            }
            Vector3 P(int i, float h) => new Vector3(r[i].x, yy[i] + h, r[i].y);
            if (File.Exists(D + "hava_test.txt"))
            {
                foreach (var satir in File.ReadAllLines(D + "hava_test.txt")) { var a = satir.Split(' ').Select(float.Parse).ToArray(); Cek($"t_{a[0]}_{a[1]}_{a[2]}", P(ci - 14, 1.8f), P(ci, 1f), a[0], a[1], a[2]); sb.AppendLine($"t {satir} gunes={hk.gunes.intensity:F2} amb={RenderSettings.ambientSkyColor} probe={RenderSettings.ambientProbe[0, 0]:F3} sis={RenderSettings.fogDensity:F3} vol={hk.geceVolume.weight:F2} rot={hk.gunes.transform.eulerAngles}"); }
                return;
            }
            Cek("1_kamp_aksam", new Vector3(K.x + 8, ky + 1.7f, K.y - 6), new Vector3(-150, ky - 3, 380), 0, 0);
            Cek("2_kamp_araca", new Vector3(K.x - 10, ky + 1.7f, K.y + 6), P(3, .5f), 0.1f, 0);
            Cek("3_orman_kararma", P(90, 1.8f), P(104, 1.4f), .55f, .5f);
            Cek("4_yol_gece_yagmur", P(180, 1.8f), P(194, 1.4f), .9f, 1f);
            Cek("5_camur_gece", P(ci - 14, 1.8f), P(ci, 1f), 1f, 1f);
            Cek("6_camur_simsek", P(ci - 14, 1.8f), P(ci, 1f), 1f, 1f, .9f);
            sb.AppendLine("tamam");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally
        {
            if (hk) { hk.karanlik = 0; hk.yagmur = 0; hk.FlasAyarla(0); hk.yagmurPS.Clear(); }
            var ana = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>()).FirstOrDefault(c => c.gameObject != go); if (ana) ana.tag = "MainCamera";
            if (go) Object.DestroyImmediate(go); if (rt) rt.Release();
            if (eskiAktif.IsValid() && eskiAktif.isLoaded) UnityEngine.SceneManagement.SceneManager.SetActiveScene(eskiAktif);
            File.WriteAllText(D + "orman.txt", sb.ToString());
        }
    }
}
