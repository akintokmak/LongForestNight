using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

// Giriş jeneriği + ana menü. Oyun sahnesinin içinde: kamp alanında yavaş kayan kamera, karartmadan açılış,
// "Akın Tokmak sunar" → başlık → menü (Başla / Ayarlar / Çıkış). Başla: kamera oyuncunun gözüne iner, kontrol açılır.
public class Giris : MonoBehaviour
{
    public static bool Aktif { get; private set; }

    public float kayisSure = 50;
    OyunAkisi akis; Camera kam, oyuncuKam; Behaviour[] kapatilanlar; Canvas hudTuval;
    Transform arac; Vector3 golYon, yan, p0, p1, bakis; float t0;
    CanvasGroup karart, sunar, baslik, menu; Ayarlar ayarlar; TMP_FontAsset font;
    bool basladi; System.Collections.Generic.List<Renderer> kafalar = new(); AudioListener oyuncuKulak; AudioSource citirti; float cMin, cMax;

    void Awake() { Aktif = false; }
    void OnDestroy() { Aktif = false; }

    public static bool Atlanir()
    {
        var a = System.Environment.GetCommandLineArgs();
        if (a.Contains("-girisTest")) return false;
        return a.Any(x => x == "-olcum" || x == "-karanlik" || (x.StartsWith("-") && x.EndsWith("Test")));
    }

    void Start()
    {
        akis = GetComponent<OyunAkisi>(); ayarlar = GetComponent<Ayarlar>();
        if (Atlanir() || !akis || akis.aractaBasla) { enabled = false; return; }
        Aktif = true;
        if (akis.ipucu) font = akis.ipucu.font;
        arac = akis.arac.transform;
        // oyuncunun kamerası ve girdisi menü boyunca kapalı
        oyuncuKam = akis.oyuncu.GetComponentsInChildren<Camera>(true).FirstOrDefault(c => c.targetTexture == null);
        if (!oyuncuKam) oyuncuKam = Camera.main;
        var pi = akis.oyuncu.GetComponent<PlayerInput>(); if (pi) pi.DeactivateInput();
        hudTuval = akis.ipucu ? akis.ipucu.canvas.rootCanvas : null; if (hudTuval) hudTuval.enabled = false;
        var ha = FindAnyObjectByType<HavaAkisi>(); if (ha) ha.enabled = false;   // gece saati menüde işlemez

        // giriş kamerası: arabanın arkasından göle doğru, yavaşça alçalıp yaklaşır
        var go = new GameObject("GirisKamera"); go.tag = "MainCamera"; kam = go.AddComponent<Camera>();
        kam.nearClipPlane = .1f; kam.farClipPlane = 1200; kam.fieldOfView = 42;
        var ucd = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); ucd.renderPostProcessing = true;
        if (oyuncuKam) { oyuncuKam.enabled = false; oyuncuKam.tag = "Untagged"; }
        var gol = new Vector3(-265, -38, 566);
        golYon = gol - arac.position; golYon.y = 0; golYon.Normalize(); yan = Vector3.Cross(Vector3.up, golYon);
        p0 = Zemin(arac.position - golYon * 24 - yan * 7, 4.5f);
        p1 = Zemin(arac.position - golYon * 11 - yan * 3.5f, 1.7f);
        bakis = arac.position + golYon * 22 + Vector3.up * 1.2f;
        // Bob FPS'te kafasını gizler (yalnız gölge); girişte dışarıdan görüldüğü için açılır
        foreach (var r in akis.oyuncu.GetComponentsInChildren<Renderer>(true))
            if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; kafalar.Add(r); }
        // dinleyici giriş kamerasında; ateşin çıtırtısı buradan da duyulsun
        oyuncuKulak = akis.oyuncu.GetComponentsInChildren<AudioListener>(true).FirstOrDefault(); if (!oyuncuKulak && oyuncuKam) oyuncuKulak = oyuncuKam.GetComponent<AudioListener>();
        if (oyuncuKulak) oyuncuKulak.enabled = false; go.AddComponent<AudioListener>();
        var ka = FindAnyObjectByType<KampAtesi>(); citirti = ka ? ka.citirti : null;
        if (citirti) { cMin = citirti.minDistance; cMax = citirti.maxDistance; citirti.minDistance = Mathf.Max(cMin, 9); citirti.maxDistance = Mathf.Max(cMax, 60); }
        Kur(); t0 = Time.time; KameraYerlestir(0);
        StartCoroutine(Akis());
        if (System.Environment.GetCommandLineArgs().Contains("-girisTest")) StartCoroutine(Test());
    }

    static Vector3 Zemin(Vector3 p, float h)
    {
        var ter = Terrain.activeTerrains.FirstOrDefault(t => { var tp = t.transform.position; var s = t.terrainData.size; return p.x >= tp.x && p.x <= tp.x + s.x && p.z >= tp.z && p.z <= tp.z + s.z; });
        p.y = (ter ? ter.SampleHeight(p) + ter.transform.position.y : p.y) + h; return p;
    }

    void KameraYerlestir(float u)
    {
        float s = Mathf.SmoothStep(0, 1, Mathf.Clamp01(u));
        var p = Vector3.Lerp(p0, p1, s) + yan * Mathf.Sin(Time.time * .21f) * .25f + Vector3.up * Mathf.Sin(Time.time * .33f) * .08f;
        kam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(bakis - p));
    }

    void LateUpdate()
    {
        if (!Aktif || basladi || !kam) return;
        KameraYerlestir((Time.time - t0) / kayisSure);
        Cursor.lockState = CursorLockMode.None; Cursor.visible = menu.alpha > .5f;
    }

    IEnumerator Akis()
    {
        karart.alpha = 1; sunar.alpha = baslik.alpha = menu.alpha = 0; menu.interactable = menu.blocksRaycasts = false;
        yield return new WaitForSeconds(1);
        yield return Sol(karart, 1, 0, 3.5f);
        yield return Sol(sunar, 0, 1, 1.5f); yield return new WaitForSeconds(2); yield return Sol(sunar, 1, 0, 1.5f);
        yield return new WaitForSeconds(.6f);
        yield return Sol(baslik, 0, 1, 2.5f);
        yield return new WaitForSeconds(.8f);
        yield return Sol(menu, 0, 1, 1.2f); menu.interactable = menu.blocksRaycasts = true;
    }

    static IEnumerator Sol(CanvasGroup g, float a, float b, float sure)
    {
        for (float t = 0; t < sure; t += Time.unscaledDeltaTime) { g.alpha = Mathf.Lerp(a, b, Mathf.SmoothStep(0, 1, t / sure)); yield return null; }
        g.alpha = b;
    }

    public void Basla() { if (!basladi) StartCoroutine(BaslaAkis()); }

    IEnumerator BaslaAkis()
    {
        basladi = true; menu.interactable = menu.blocksRaycasts = false;
        StartCoroutine(Sol(menu, menu.alpha, 0, .8f)); StartCoroutine(Sol(baslik, baslik.alpha, 0, 1.6f));
        Cursor.visible = false;
        // kamera oyuncunun gözüne iner
        var bP = kam.transform.position; var bR = kam.transform.rotation; float bF = kam.fieldOfView;
        var hP = oyuncuKam ? oyuncuKam.transform.position : bP; var hR = oyuncuKam ? oyuncuKam.transform.rotation : bR; float hF = oyuncuKam ? oyuncuKam.fieldOfView : bF;
        var orta = Vector3.Lerp(bP, hP, .5f) + Vector3.up * 1.5f;
        const float sure = 3.2f;
        for (float t = 0; t < sure; t += Time.deltaTime)
        {
            float s = Mathf.SmoothStep(0, 1, t / sure);
            // son anda göz kırpar gibi kararır: kafa ancak ekran tamamen siyahken gizlenir
            karart.alpha = Mathf.InverseLerp(.72f, .96f, s);
            if (karart.alpha > .99f) foreach (var r in kafalar) if (r) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            var a = Vector3.Lerp(bP, orta, s); var b = Vector3.Lerp(orta, hP, s);
            kam.transform.SetPositionAndRotation(Vector3.Lerp(a, b, s), Quaternion.Slerp(bR, hR, s)); kam.fieldOfView = Mathf.Lerp(bF, hF, s);
            yield return null;
        }
        if (oyuncuKam) { oyuncuKam.tag = "MainCamera"; oyuncuKam.enabled = true; }
        foreach (var r in kafalar) if (r) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        if (citirti) { citirti.minDistance = cMin; citirti.maxDistance = cMax; }
        DestroyImmediate(kam.gameObject.GetComponent<AudioListener>()); if (oyuncuKulak) oyuncuKulak.enabled = true;
        Destroy(kam.gameObject);
        var pi = akis.oyuncu.GetComponent<PlayerInput>(); if (pi) pi.ActivateInput();
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        var ha = FindAnyObjectByType<HavaAkisi>(); if (ha) { ha.enabled = true; ha.Sifirla(); }   // gece saati menüde değil, oyunla başlar
        Aktif = false; if (hudTuval) hudTuval.enabled = true;
        karart.alpha = 1; yield return new WaitForSeconds(.25f);
        yield return Sol(karart, 1, 0, 1.1f);
        Destroy(tuval.gameObject);
    }

    // ---------- arayüz ----------
    Canvas tuval;
    static readonly Color Sari = new Color32(0xd9, 0xa5, 0x20, 0xff), Acik2 = new Color(.92f, .9f, .86f);

    void Kur()
    {
        var cg = new GameObject("GirisTuval"); cg.transform.SetParent(transform, false); tuval = cg.AddComponent<Canvas>(); tuval.renderMode = RenderMode.ScreenSpaceOverlay; tuval.sortingOrder = 400;
        var cs = cg.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = .5f; cg.AddComponent<GraphicRaycaster>();

        // alttan yukarı hafif karartma (yazılar okunsun)
        var gol = Grup(cg.transform, "Golge"); var gi = gol.gameObject.AddComponent<RawImage>(); gi.texture = Gradyan(); gi.raycastTarget = false; gol.alpha = 1;

        baslik = Grup(cg.transform, "Baslik");
        var b1 = Yazi(baslik.transform, "LONG FOREST NIGHT", 96, Acik2); b1.characterSpacing = 18; b1.fontStyle = FontStyles.Bold; Yer(b1.rectTransform, new Vector2(.5f, .5f), new Vector2(0, 120), new Vector2(1700, 130));

        sunar = Grup(cg.transform, "Sunar");
        var s1 = Yazi(sunar.transform, "Akın Tokmak <color=#9a9a9a>sunar</color>", 40, Acik2); s1.characterSpacing = 6; Yer(s1.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1200, 80));

        menu = Grup(cg.transform, "Menu");
        float y = -250;
        Dugme(menu.transform, "BAŞLA", y, Basla); y -= 76;
        Dugme(menu.transform, "AYARLAR", y, () => { if (ayarlar) ayarlar.Ac(); }); y -= 76;
        Dugme(menu.transform, "ÇIKIŞ", y, Application.Quit);
        var k = Yazi(menu.transform, "Kulaklıkla oynaman önerilir", 20, new Color(.6f, .6f, .6f)); Yer(k.rectTransform, new Vector2(.5f, 0), new Vector2(0, 50), new Vector2(800, 40));

        karart = Grup(cg.transform, "Karart"); var ki = karart.gameObject.AddComponent<Image>(); ki.color = Color.black; ki.raycastTarget = false; karart.blocksRaycasts = false;
    }

    static Texture2D Gradyan()
    {
        var t = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int i = 0; i < 64; i++) { float u = i / 63f; t.SetPixel(0, i, new Color(0, 0, 0, Mathf.Lerp(.8f, .35f, Mathf.SmoothStep(0, 1, u)))); }
        t.Apply(); return t;
    }

    CanvasGroup Grup(Transform ust, string ad)
    {
        var g = new GameObject(ad); g.transform.SetParent(ust, false); var r = g.AddComponent<RectTransform>(); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        return g.AddComponent<CanvasGroup>();
    }

    TextMeshProUGUI Yazi(Transform ust, string metin, float punto, Color renk)
    {
        var g = new GameObject("Yazi"); g.transform.SetParent(ust, false); var t = g.AddComponent<TextMeshProUGUI>(); if (font) t.font = font;
        t.text = metin; t.fontSize = punto; t.color = renk; t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false; return t;
    }

    static void Yer(RectTransform r, Vector2 capa, Vector2 konum, Vector2 boyut) { r.anchorMin = r.anchorMax = capa; r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = konum; r.sizeDelta = boyut; }

    void Dugme(Transform ust, string metin, float y, UnityEngine.Events.UnityAction tik)
    {
        var g = new GameObject("Dugme_" + metin); g.transform.SetParent(ust, false); var r = g.AddComponent<RectTransform>(); Yer(r, new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(320, 60));
        var img = g.AddComponent<Image>(); img.color = new Color(0, 0, 0, .5f);
        var b = g.AddComponent<Button>(); b.targetGraphic = img; var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(2.2f, 1.7f, .5f, 1.6f); cb.pressedColor = new Color(1.4f, 1.1f, .3f, 2f); cb.colorMultiplier = 1; b.colors = cb;
        b.onClick.AddListener(tik);
        var t = Yazi(g.transform, metin, 30, Acik2); t.characterSpacing = 10; var tr = t.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
    }

    // test: açılışı çeker, Başla'ya basar, inişi çeker
    IEnumerator Test()
    {
        var kok = System.IO.Path.GetDirectoryName(Application.dataPath); var sb = new System.Text.StringBuilder();
        float[] anlar = { 2.5f, 7, 11.5f, 15.5f };
        float bas = Time.time; int i = 0;
        foreach (var a in anlar) { while (Time.time - bas < a) yield return null; ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(kok, $"giris_{i++}_{a}.png")); sb.AppendLine($"t={a} kam={kam.transform.position} menu={menu.alpha:F2} baslik={baslik.alpha:F2} aktif={Aktif}"); System.IO.File.WriteAllText(System.IO.Path.Combine(kok, "giris_test.txt"), sb.ToString()); }
        Basla(); bas = Time.time;
        foreach (var a in new[] { 1.5f, 3.6f, 6f })
        {
            while (Time.time - bas < a) yield return null; ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(kok, $"giris_{i++}_b{a}.png"));
            sb.AppendLine($"basla+{a} aktif={Aktif} anaKam={(Camera.main ? Camera.main.name : "yok")} hud={(hudTuval ? hudTuval.enabled : false)} imlec={Cursor.lockState}");
            System.IO.File.WriteAllText(System.IO.Path.Combine(kok, "giris_test.txt"), sb.ToString());
        }
    }
}
// derleme
