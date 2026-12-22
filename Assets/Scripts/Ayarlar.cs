using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using TMPro;

// ESC ile açılan ayarlar / duraklatma paneli. Grafik (3 kademe), ana-ortam-müzik sesi, fare hassasiyeti; PlayerPrefs'te saklanır.
// Ses grupları: dünya sesleri AudioListener.volume = ana*ortam; radyo ve kapanış müziği dinleyiciden bağımsız, ana*müzik.
public class Ayarlar : MonoBehaviour
{
    public static float Ana = 1, Ortam = 1, Muzik = 1, Fare = 1;
    public static bool Acik { get; private set; }
    public static float MuzikKat => Ana * Muzik;

    Canvas tuval; GameObject panel; TextMeshProUGUI ipucuYazi; TMP_FontAsset font;
    Button[] grafikBtn = new Button[3]; Bitis bitis;
    CursorLockMode eskiKilit; bool eskiGorunur;
    static readonly Color Sari = new Color32(0xd9, 0xa5, 0x20, 0xff), Koyu = new Color(.12f, .12f, .13f, .95f), Acik2 = new Color(.92f, .9f, .86f);

    void Awake()
    {
        Ana = PlayerPrefs.GetFloat("ses_ana", 1); Ortam = PlayerPrefs.GetFloat("ses_ortam", 1); Muzik = PlayerPrefs.GetFloat("ses_muzik", 1); Fare = PlayerPrefs.GetFloat("fare", 1);
        int q = PlayerPrefs.GetInt("grafik", -1); if (q >= 0 && q < QualitySettings.names.Length) QualitySettings.SetQualityLevel(q, true);
        Acik = false;
    }

    void Start()
    {
        bitis = FindAnyObjectByType<Bitis>();
        var akis = FindAnyObjectByType<OyunAkisi>(); if (akis && akis.ipucu) font = akis.ipucu.font;
        if (!FindAnyObjectByType<EventSystem>()) { var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>(); }
        Kur();
    }

    void Update()
    {
        if (!bitis) bitis = FindAnyObjectByType<Bitis>();
        var k = Keyboard.current;
        bool bitti = bitis && bitis.Bitti;
        if (k != null && k.escapeKey.wasPressedThisFrame && !bitti && (!Giris.Aktif || Acik)) { if (Acik) Kapat(); else Ac(); }
        if (ipucuYazi) ipucuYazi.alpha = Acik || Giris.Aktif || (bitis && bitis.Aktif) ? 0 : .45f;
    }

    void LateUpdate()
    {
        // dünya sesleri (bitişteki sessizleşme de buradan çarpılır)
        AudioListener.volume = Ana * Ortam * (bitis ? bitis.DunyaKat : 1);
    }

    public void Ac()
    {
        if (Acik) return; Acik = true; panel.SetActive(true);
        eskiKilit = Cursor.lockState; eskiGorunur = Cursor.visible; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        Time.timeScale = 0; AudioListener.pause = true; GrafikVurgu();
    }

    public void Kapat()
    {
        if (!Acik) return; Acik = false; panel.SetActive(false);
        if (!Giris.Aktif) { Cursor.lockState = eskiKilit; Cursor.visible = eskiGorunur; } Time.timeScale = 1; AudioListener.pause = false;
        PlayerPrefs.SetFloat("ses_ana", Ana); PlayerPrefs.SetFloat("ses_ortam", Ortam); PlayerPrefs.SetFloat("ses_muzik", Muzik); PlayerPrefs.SetFloat("fare", Fare); PlayerPrefs.Save();
    }

    void Bastan() { Kapat(); Yukleme.Yukle(SceneManager.GetActiveScene().name); }

    // ---------- arayüz ----------
    void Kur()
    {
        var cg = new GameObject("AyarlarTuval"); cg.transform.SetParent(transform, false); tuval = cg.AddComponent<Canvas>(); tuval.renderMode = RenderMode.ScreenSpaceOverlay; tuval.sortingOrder = 500;
        var cs = cg.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = .5f; cg.AddComponent<GraphicRaycaster>();

        ipucuYazi = Yazi(cg.transform, "<b>ESC</b>  Ayarlar", 20, Acik2, TextAlignmentOptions.BottomLeft); Yerles(ipucuYazi.rectTransform, new Vector2(0, 0), new Vector2(30, 24), new Vector2(300, 40), new Vector2(0, 0));

        // karartma + panel
        panel = new GameObject("Panel"); panel.transform.SetParent(cg.transform, false); var pr = panel.AddComponent<RectTransform>(); pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one; pr.offsetMin = pr.offsetMax = Vector2.zero;
        panel.AddComponent<Image>().color = new Color(0, 0, 0, .65f);
        var kutu = Kutu(panel.transform, "Kutu", new Vector2(780, 680), new Color(.05f, .05f, .06f, .97f));
        var baslik = Yazi(kutu, "AYARLAR", 46, Sari, TextAlignmentOptions.Center); baslik.characterSpacing = 10; Yerles(baslik.rectTransform, new Vector2(.5f, 1), new Vector2(0, -60), new Vector2(700, 70), new Vector2(.5f, .5f));

        float y = -150;
        Etiket(kutu, "Grafik", y);
        string[] ad = { "Düşük", "Orta", "Yüksek" };
        for (int i = 0; i < 3; i++) { int q = i; grafikBtn[i] = Dugme(kutu, ad[i], new Vector2(-10 + i * 130, y), new Vector2(122, 46), () => { QualitySettings.SetQualityLevel(q, true); PlayerPrefs.SetInt("grafik", q); GrafikVurgu(); }); }
        y -= 90; Kaydirici(kutu, "Ana ses", y, Ana, 0, 1, v => Ana = v);
        y -= 80; Kaydirici(kutu, "Ortam sesi", y, Ortam, 0, 1, v => Ortam = v);
        y -= 80; Kaydirici(kutu, "Müzik", y, Muzik, 0, 1, v => Muzik = v);
        y -= 80; Kaydirici(kutu, "Fare hassasiyeti", y, Fare, .3f, 2.5f, v => Fare = v);
        y -= 115;
        Dugme(kutu, "Devam", new Vector2(-220, y), new Vector2(200, 60), Kapat, true);
        Dugme(kutu, "Baştan başla", new Vector2(0, y), new Vector2(200, 60), Bastan, true);
        Dugme(kutu, "Çıkış", new Vector2(220, y), new Vector2(200, 60), Application.Quit, true);
        panel.SetActive(false);
    }

    void GrafikVurgu()
    {
        int q = QualitySettings.GetQualityLevel();
        for (int i = 0; i < 3; i++) if (grafikBtn[i]) { var s = i == q; grafikBtn[i].GetComponent<Image>().color = s ? Sari : Koyu; grafikBtn[i].GetComponentInChildren<TextMeshProUGUI>().color = s ? Color.black : Acik2; }
    }

    TextMeshProUGUI Yazi(Transform ust, string metin, float punto, Color renk, TextAlignmentOptions hiza)
    {
        var g = new GameObject("Yazi"); g.transform.SetParent(ust, false); var t = g.AddComponent<TextMeshProUGUI>(); if (font) t.font = font;
        t.text = metin; t.fontSize = punto; t.color = renk; t.alignment = hiza; t.raycastTarget = false; return t;
    }
    static void Yerles(RectTransform r, Vector2 capa, Vector2 konum, Vector2 boyut, Vector2 pivot) { r.anchorMin = r.anchorMax = capa; r.pivot = pivot; r.anchoredPosition = konum; r.sizeDelta = boyut; }
    Transform Kutu(Transform ust, string ad, Vector2 boyut, Color renk)
    {
        var g = new GameObject(ad); g.transform.SetParent(ust, false); var r = g.AddComponent<RectTransform>(); Yerles(r, new Vector2(.5f, .5f), Vector2.zero, boyut, new Vector2(.5f, .5f)); g.AddComponent<Image>().color = renk; return g.transform;
    }
    void Etiket(Transform kutu, string metin, float y) { var t = Yazi(kutu, metin, 28, Acik2, TextAlignmentOptions.Left); Yerles(t.rectTransform, new Vector2(.5f, 1), new Vector2(-330, y), new Vector2(260, 46), new Vector2(0, .5f)); }

    Button Dugme(Transform kutu, string metin, Vector2 konum, Vector2 boyut, UnityEngine.Events.UnityAction tik, bool alt = false)
    {
        var g = new GameObject("Dugme_" + metin); g.transform.SetParent(kutu, false); var r = g.AddComponent<RectTransform>(); Yerles(r, new Vector2(.5f, 1), konum, boyut, new Vector2(alt ? .5f : 0, .5f));
        var img = g.AddComponent<Image>(); img.color = Koyu; var b = g.AddComponent<Button>(); b.targetGraphic = img;
        var cb = b.colors; cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f); cb.pressedColor = new Color(.8f, .8f, .8f); b.colors = cb; b.onClick.AddListener(tik);
        var t = Yazi(g.transform, metin, 26, Acik2, TextAlignmentOptions.Center); var tr = t.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
        return b;
    }

    void Kaydirici(Transform kutu, string metin, float y, float deger, float min, float max, System.Action<float> degisti)
    {
        Etiket(kutu, metin, y);
        var s = DefaultControls.CreateSlider(new DefaultControls.Resources()); s.transform.SetParent(kutu, false); s.name = "Kaydirici_" + metin;
        Yerles(s.GetComponent<RectTransform>(), new Vector2(.5f, 1), new Vector2(-10, y), new Vector2(285, 14), new Vector2(0, .5f));
        var sl = s.GetComponent<Slider>(); sl.minValue = min; sl.maxValue = max; sl.value = deger;
        foreach (var im in s.GetComponentsInChildren<Image>()) im.color = im.name == "Fill" ? Sari : im.name == "Handle" ? Acik2 : new Color(.25f, .25f, .27f);
        var h = s.transform.Find("Handle Slide Area/Handle") as RectTransform; if (h) h.sizeDelta = new Vector2(22, 0);
        var deg = Yazi(kutu, "", 24, new Color(.7f, .7f, .7f), TextAlignmentOptions.Right); Yerles(deg.rectTransform, new Vector2(.5f, 1), new Vector2(360, y), new Vector2(70, 40), new Vector2(1, .5f));
        void Yaz(float v) { deg.text = max > 1.01f ? v.ToString("F1") + "x" : Mathf.RoundToInt(v * 100) + "%"; }
        Yaz(deger); sl.onValueChanged.AddListener(v => { degisti(v); Yaz(v); });
    }

    // test: paneli açıp kapatmadan durumu yazar
    public string Durum => $"acik={Acik} timeScale={Time.timeScale} pause={AudioListener.pause} kalite={QualitySettings.names[QualitySettings.GetQualityLevel()]} ana={Ana} ortam={Ortam} muzik={Muzik} fare={Fare} dinleyici={AudioListener.volume:F2}";
}
