using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Oyunun gerçek grafik ayarı: arazi, ağaç, çimen, çözünürlük, gölge, görüş mesafesi. Gece görüş kısalır (sis zaten örter).
[DefaultExecutionOrder(-50)]
public class GrafikAyar : MonoBehaviour
{
    public float lodBias = .8f, agacMesafe = 180, cimenMesafe = 45, cimenYogunluk = .6f, pikselHata = 8, basemap = 120;
    public float uzakKesme = 230, geceKesme = 130, geceAgac = 120;
    public float renderOlcek = .7f; public bool fsr = true; public float golgeMesafe = 35;
    public HavaKontrol hava;

    Terrain[] araziler; UniversalRenderPipelineAsset rp; float eskiOlcek, eskiGolge; UpscalingFilterSelection eskiFiltre; bool kapali;

    static string Arg(string ad) { var a = System.Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == ad) return a[i + 1]; return null; }
    static float ArgF(string ad, float v) { var s = Arg(ad); return s != null ? float.Parse(s, System.Globalization.CultureInfo.InvariantCulture) : v; }

    void Awake()
    {
        if (Arg("-g") == "ham") { kapali = true; enabled = false; return; }
        lodBias = ArgF("-g_lod", lodBias); renderOlcek = ArgF("-g_olcek", renderOlcek); fsr = ArgF("-g_fsr", fsr ? 1 : 0) > 0; golgeMesafe = ArgF("-g_golge", golgeMesafe);
        agacMesafe = ArgF("-g_agac", agacMesafe); cimenMesafe = ArgF("-g_cimen", cimenMesafe); geceKesme = ArgF("-g_gece", geceKesme);
        araziler = FindObjectsByType<Terrain>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var t in araziler) { t.detailObjectDistance = cimenMesafe; t.detailObjectDensity = cimenYogunluk; t.heightmapPixelError = pikselHata; t.basemapDistance = basemap; t.treeDistance = agacMesafe; t.treeBillboardDistance = Mathf.Min(t.treeBillboardDistance, agacMesafe); }
        QualitySettings.lodBias = lodBias;
        rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (rp) { eskiOlcek = rp.renderScale; eskiGolge = rp.shadowDistance; eskiFiltre = rp.upscalingFilter; rp.renderScale = renderOlcek; rp.upscalingFilter = fsr ? UpscalingFilterSelection.FSR : UpscalingFilterSelection.Auto; rp.shadowDistance = golgeMesafe; }
        if (!hava) hava = FindAnyObjectByType<HavaKontrol>();
    }

    public static bool UzakSerbest;
    void LateUpdate()
    {
        float k = hava ? hava.karanlik : 0;
        if (UzakSerbest) return;   // bitiş sinematiği: ufuktaki kasaba görünsün
        float kes = Mathf.Lerp(uzakKesme, geceKesme, k), agac = Mathf.Lerp(agacMesafe, geceAgac, k);
        foreach (var c in Camera.allCameras) if (c.cameraType == CameraType.Game && c.targetTexture == null) c.farClipPlane = kes;
        if (araziler != null) foreach (var t in araziler) if (t) t.treeDistance = agac;
    }

    void OnDestroy()
    {
        // editörde URP varlığı kalıcı değişmesin
        if (!kapali && rp) { rp.renderScale = eskiOlcek; rp.shadowDistance = eskiGolge; rp.upscalingFilter = eskiFiltre; }
    }
}
