using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Ekranda FPS gösterir (F1 ile aç/kapa). "-olcum" komut satırı argümanıyla açılırsa
// süre boyunca kare sürelerini toplar, sonucu exe'nin yanına olcum.txt olarak yazar ve kapanır.
public class FpsOlcer : MonoBehaviour
{
    public float olcumSuresi = 30f, isinma = 5f;
    bool goster = true, olcum;
    float yumusak, t; string ayar = "";
    readonly List<float> kareler = new List<float>();
    readonly System.Text.StringBuilder takilma = new System.Text.StringBuilder();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Kur()
    {
        if (FindAnyObjectByType<FpsOlcer>()) return;
        var g = new GameObject("FpsOlcer"); DontDestroyOnLoad(g); g.AddComponent<FpsOlcer>();
    }

    void Start()
    {
        olcum = System.Environment.GetCommandLineArgs().Contains("-olcum");
        var args = System.Environment.GetCommandLineArgs();
        goster = olcum || args.Any(x => x.StartsWith("-") && x.EndsWith("Test"));   // oyuncuya kapalı, F1 ile açılır
        int ki = System.Array.IndexOf(args, "-kalite");
        if (ki >= 0 && ki + 1 < args.Length && int.TryParse(args[ki + 1], out var q)) QualitySettings.SetQualityLevel(q, true);
        if (olcum) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Application.runInBackground = true; }
        // Deneme ayarları: -cimen 0.5 -cimenMesafe 40 -agac 300 -uzak 300
        float Arg(string ad, float vars) { int i = System.Array.IndexOf(args, ad); return i >= 0 && i + 1 < args.Length && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : vars; }
        float cimen = Arg("-cimen", -1), cm = Arg("-cimenMesafe", -1), agac = Arg("-agac", -1), uzak = Arg("-uzak", -1);
        foreach (var t in Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None))
        {
            if (cimen >= 0) t.detailObjectDensity = cimen;
            if (cm >= 0) t.detailObjectDistance = cm;
            if (agac >= 0) { t.treeDistance = agac; t.treeBillboardDistance = Mathf.Min(t.treeBillboardDistance, agac * 0.3f); }
        }
        if (uzak > 0 && Camera.main)
        {
            Camera.main.farClipPlane = uzak;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = uzak * 0.3f; RenderSettings.fogEndDistance = uzak * 0.95f;
        }
        ayar = $"cimen={cimen} cimenMesafe={cm} agac={agac} uzak={uzak} arazi={Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None).Length} ilk_cimen={(Terrain.activeTerrains.Length > 0 ? Terrain.activeTerrains[0].detailObjectDensity + "/" + Terrain.activeTerrains[0].detailObjectDistance + " agac=" + Terrain.activeTerrains[0].treeDistance : "-")}";
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        yumusak = Mathf.Lerp(yumusak, dt, 0.05f);
        var k = UnityEngine.InputSystem.Keyboard.current; if (k != null && k.f1Key.wasPressedThisFrame) goster = !goster;
        if (!olcum) return;
        t += dt;
        if (t > isinma) kareler.Add(dt);
        if (dt > 0.15f) takilma.Append($"t={t:F1} dt={dt:F2} poz={(Camera.main ? Camera.main.transform.position.ToString("F0") : "-")}; ");
        foreach (var an in new[] { 8f, 20f, 32f }) if (t - dt < an && t >= an) ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(Application.dataPath), $"kare_{Etiket()}_{an:F0}.png"));
        if (t > isinma + olcumSuresi)
        {
            var s = kareler.OrderByDescending(x => x).ToList();
            float ort = kareler.Count / kareler.Sum();
            float yuzde1 = 1f / s.Take(Mathf.Max(1, s.Count / 100)).Average();
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath), $"olcum_{Etiket()}.txt"),
                $"medyan_fps={1f / s[s.Count / 2]:F1} takilmasiz_ort={(s.Where(x => x < .15f).Count() / s.Where(x => x < .15f).Sum()):F1} ortalama_fps={ort:F1} en_kotu_%1={yuzde1:F1} kare={kareler.Count} cozunurluk={Screen.width}x{Screen.height} kalite={QualitySettings.names[QualitySettings.GetQualityLevel()]} gpu={SystemInfo.graphicsDeviceName} vram={SystemInfo.graphicsMemorySize}MB {ayar} lodBias={QualitySettings.lodBias} olcek={(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)?.renderScale} uzak={(Camera.main ? Camera.main.farClipPlane : 0)}\ntakilma: {takilma}");
            Application.Quit();
        }
    }

    string Etiket() { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-etiket"); return i >= 0 && i + 1 < a.Length ? a[i + 1] : QualitySettings.GetQualityLevel().ToString(); }

    void OnGUI()
    {
        if (!goster) return;
        GUI.Label(new Rect(12, 8, 300, 30), $"<size=22><b>{1f / Mathf.Max(yumusak, 1e-5f):F0} FPS</b></size>");
    }
}
