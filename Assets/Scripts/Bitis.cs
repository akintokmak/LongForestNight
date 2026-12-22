using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using UnityEngine.InputSystem;

// Oyunun sonu: araç asfaltta kavşaktan ~22 m uzaklaşınca kontrol bırakılır, araç kendi şeridinde
// sürer, kamera vinç gibi yükselip aracı uzaklaşırken izler, yağmur diner, ekran kararır, başlık gelir.
public class Bitis : MonoBehaviour
{
    public float tetikMesafe = 22, hedefHiz = 34, kararmaBasla = 10, kararmaSure = 3;
    public bool Aktif { get; private set; }
    public bool Bitti { get; private set; }
    public float DunyaKat { get; private set; } = 1;   // dünya seslerinin bitişteki sessizleşmesi (Ayarlar dinleyiciye uygular)
    AracKontrol arac; AracKamera ak; HavaKontrol hava; Asfalt asf; Rigidbody rb;
    float yon = 1, t0; bool radyoAcildi; Vector3 kamBas; Quaternion kamBasQ; float fovBas; Camera kam;
    Image karartma; TextMeshProUGUI baslik, jenerik, cikis; Vector3 vincP; AudioSource muzik; AudioLowPassFilter muzikFiltre;
    // zaman çizelgesi (sn, sinematik başından)
    const float muzikGir = 2.5f, sesKisBas = 3, sesKisSon = 9, baslikGir = 13.5f, baslikCik = 19.5f, jenerikGir = 21;
    [HideInInspector] public float jenerikHiz = 62;
    const string JenerikMetin =
        "<size=150%><b>LONG FOREST NIGHT</b></size>\n\n\n" +
        "<color=#9a9a9a>Yapım</color>\nAkın Tokmak\n\n" +
        "<color=#9a9a9a>Programlama, Tasarım, Ses</color>\nAkın Tokmak\n\n" +
        "<color=#9a9a9a>Programlama desteği</color>\nClaude (Anthropic)\n\n\n" +
        "<color=#d9a520>Modeller</color>\n" +
        "Ford F-150 Raptor  <color=#9a9a9a>Vehsource (Sketchfab), CC BY 4.0</color>\n" +
        "Kütük  <color=#9a9a9a>Julian Malik (Sketchfab), CC BY 4.0</color>\n" +
        "Bob Character Framework  <color=#9a9a9a>FlipGameDev</color>\n" +
        "Arazi ve ağaçlar  <color=#9a9a9a>Unity URP Terrain Demo</color>\n\n" +
        "<color=#d9a520>Dokular</color>\n" +
        "Çamur, Asfalt  <color=#9a9a9a>Poly Haven, CC0</color>\n\n" +
        "<color=#d9a520>Animasyon</color>\n" +
        "Sürüş, binme, inme  <color=#9a9a9a>Mixamo (Adobe)</color>\n\n" +
        "<color=#d9a520>Sesler</color>\n" +
        "Gök gürültüsü  <color=#9a9a9a>Sam80 (Freesound), CC BY-NC 4.0</color>\n" +
        "Yağmur  <color=#9a9a9a>INNORECORDS (Pixabay)</color>\n" +
        "Kabin yağmuru  <color=#9a9a9a>pulswelle (Freesound), CC0</color>\n" +
        "Çamurda patinaj  <color=#9a9a9a>craigsmith (Freesound), CC0</color>\n" +
        "Geri vites  <color=#9a9a9a>Soundholder (Freesound), CC BY 3.0</color>\n" +
        "Silecek  <color=#9a9a9a>nhumphrey (Freesound)</color>\n" +
        "El freni  <color=#9a9a9a>audible-edge (Freesound)</color>\n" +
        "Diğer sesler  <color=#9a9a9a>Freesound topluluğu</color>\n\n" +
        "<color=#d9a520>Müzik</color>\n" +
        "Turkish Music  <color=#9a9a9a>jonasblakewood (Pixabay)</color>\n" +
        "Action Music, Powerful Metal  <color=#9a9a9a>strawberry_candy (Pixabay)</color>\n" +
        "Inspiring Emotions  <color=#9a9a9a>momotmusic (Pixabay)</color>\n" +
        "Summer Music  <color=#9a9a9a>Twisterium (Pixabay)</color>\n\n\n" +
        "Unity 6 · Universal Render Pipeline\n\n\n\n" +
        "<size=130%>Oynadığın için teşekkürler.</size>";
    const float Kavis = 1200;   // VOrmanAsfalt ile aynı

    void Start()
    {
        arac = FindAnyObjectByType<AracKontrol>(); ak = FindAnyObjectByType<AracKamera>(FindObjectsInactive.Include); hava = FindAnyObjectByType<HavaKontrol>(); asf = FindAnyObjectByType<Asfalt>();
        if (arac) rb = arac.GetComponent<Rigidbody>();
    }

    // asfalt ekseni (s: kavşaktan uzaklık, + Kütahya yönü)
    Vector3 Eksen(float s) => asf.kavsak + asf.yolYon * s + asf.ileri * (s * s / Kavis);
    Vector3 Teget(float s) => (asf.yolYon + asf.ileri * (2 * s / Kavis)).normalized;
    float S(Vector3 p) { float s = Vector3.Dot(p - asf.kavsak, asf.yolYon); for (int i = 0; i < 3; i++) s += Vector3.Dot(Duz(p - Eksen(s)), Teget(s)); return s; }
    static Vector3 Duz(Vector3 v) { v.y = 0; return v; }

    void Update()
    {
        if (!asf || !arac) return;
        if (!Aktif)
        {
            if (!arac.kontrolde) return;
            var p = arac.transform.position; float s = S(p); float yanal = Duz(p - Eksen(s)).magnitude;
            bool asfaltta = Mathf.Abs(s) < 150 && yanal < 6;
            // asfalta çıkınca radyo kendiliğinden Storm'u baştan çalar; sinematik aynı şarkıyla sürer
            if (asfaltta && !radyoAcildi) { radyoAcildi = true; var rd0 = arac.GetComponent<Radyo>(); if (rd0) rd0.IstasyonAc("Storm"); }
            if (asfaltta && Mathf.Abs(s) > tetikMesafe) Basla(Mathf.Sign(s));
            return;
        }
        Otopilot();
        Kamera();
        float t = Time.time - t0;
        if (hava) { hava.yagmur = Mathf.MoveTowards(hava.yagmur, .25f, Time.deltaTime * .08f); }
        float k = Mathf.Clamp01((t - kararmaBasla) / kararmaSure);
        if (karartma) karartma.color = new Color(0, 0, 0, Mathf.SmoothStep(0, 1, k));
        // araç uzaklaşırken dünya sessizleşir, müzik (dinleyici sesinden bağımsız) yavaşça girer, kararmada yükselir
        DunyaKat = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - sesKisBas) / (sesKisSon - sesKisBas)));
        if (muzik)
        {
            // şarkı önce kapalı kabinden gelen boğuk radyo; kamera uzaklaştıkça açılıp yükselir, kararmada tam müziğe döner
                        float ac = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - muzikGir) / (kararmaBasla + kararmaSure - muzikGir)));
            muzikFiltre.cutoffFrequency = 520 * Mathf.Pow(22000f / 520, ac);
            float m = Mathf.Lerp(.32f, .85f, ac);
            float jSon = jenerik ? JenerikSon() : 1e9f; m *= 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - jSon + 2) / 6f));
            muzik.volume = m * Ayarlar.MuzikKat;
        }
        if (baslik) baslik.alpha = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - baslikGir) / 2f)) * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - baslikCik) / 1.5f)));
        if (jenerik && t > jenerikGir)
        {
            float h = jenerik.preferredHeight; float y = -540 - h / 2 + (t - jenerikGir) * jenerikHiz;
            // son satır (teşekkür) ekran ortasına gelince durur
            jenerik.rectTransform.anchoredPosition = new Vector2(0, Mathf.Min(y, h / 2 - 40));
            jenerik.alpha = 1;
        }
        if (cikis) cikis.alpha = Mathf.Clamp01((t - jenerikGir) / 2f) * .6f;
        if (Bitti && jenerik && t > JenerikSon() + 1.5f && !sonMenu) SonMenuKur();
        if (sonMenu) { sonMenu.alpha = Mathf.MoveTowards(sonMenu.alpha, 1, Time.deltaTime); Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (k >= 1 && !Bitti && t > kararmaBasla + kararmaSure + 1) { Bitti = true; arac.testGaz = 0; arac.testDir = 0; }
    }

    Transform katman; CanvasGroup sonMenu;
    public bool SonMenuAcik => sonMenu;
    public string SonMenuBilgi => sonMenu ? $"a={sonMenu.alpha:F2} akt={sonMenu.gameObject.activeInHierarchy} " + string.Join(",", sonMenu.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true).Select(x => $"{x.text}:{x.alpha:F2}@{x.rectTransform.position}")) : "yok";

    // jenerik bitince: Yeniden başla / Çıkış
    void SonMenuKur()
    {
        var g = new GameObject("SonMenu"); g.transform.SetParent(katman, false); var r = g.AddComponent<RectTransform>(); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        sonMenu = g.AddComponent<CanvasGroup>(); sonMenu.alpha = 0;
        SonDugme(g.transform, "YENİDEN BAŞLA", -230, () => Yukleme.Yukle(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name));
        SonDugme(g.transform, "ÇIKIŞ", -306, Application.Quit);
    }

    void SonDugme(Transform ust, string metin, float y, UnityEngine.Events.UnityAction tik)
    {
        var g = new GameObject("Dugme_" + metin); g.transform.SetParent(ust, false); var r = g.AddComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.anchoredPosition = new Vector2(0, y); r.sizeDelta = new Vector2(340, 60);
        var img = g.AddComponent<Image>(); img.color = new Color(1, 1, 1, .06f);
        var b = g.AddComponent<Button>(); b.targetGraphic = img; var cb = b.colors; cb.highlightedColor = new Color(2.2f, 1.7f, .5f, 3f); cb.pressedColor = new Color(1.4f, 1.1f, .3f, 4f); b.colors = cb; b.onClick.AddListener(tik);
        var t = Metin(g.transform, "Yazi", new Vector2(.5f, .5f), new Vector2(340, 60), 28); t.text = metin; t.characterSpacing = 10; t.alpha = 1; t.raycastTarget = false;
        var tr = t.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
    }

    public string MuzikDurum => muzik ? $"{muzik.clip.name} calan={muzik.isPlaying} ses={muzik.volume:F2} kesim={muzikFiltre.cutoffFrequency:F0}" : "yok";
    float JenerikSon() { float h = jenerik.preferredHeight; return jenerikGir + (h - 40 + 540) / jenerikHiz; }

    TextMeshProUGUI Metin(Transform ust, string ad, Vector2 capa, Vector2 boyut, float punto)
    {
        var g = new GameObject(ad); g.transform.SetParent(ust, false); var t = g.AddComponent<TextMeshProUGUI>(); var r = t.rectTransform; r.anchorMin = r.anchorMax = capa; r.pivot = new Vector2(.5f, .5f); r.sizeDelta = boyut;
        var akis = FindAnyObjectByType<OyunAkisi>(); if (akis && akis.ipucu) t.font = akis.ipucu.font;
        t.alignment = TextAlignmentOptions.Center; t.fontSize = punto; t.color = new Color(.92f, .9f, .86f); t.alpha = 0; return t;
    }

    void Basla(float isaret)
    {
        Aktif = true; yon = isaret; t0 = Time.time;
        var ha = hava ? hava.GetComponent<HavaAkisi>() : null; if (ha) ha.enabled = false;
        kam = Camera.main; if (ak) ak.enabled = false;
        kamBas = kam.transform.position; kamBasQ = kam.transform.rotation; fovBas = kam.fieldOfView;
        // karartma ve başlık katmanı
        var cg = new GameObject("BitisKatman"); var c = cg.AddComponent<Canvas>(); cg.AddComponent<GraphicRaycaster>(); katman = cg.transform; c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 999; var cs = cg.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080);
        var ig = new GameObject("Kararma"); ig.transform.SetParent(cg.transform, false); karartma = ig.AddComponent<Image>(); karartma.color = new Color(0, 0, 0, 0); var r = karartma.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        baslik = Metin(cg.transform, "Baslik", new Vector2(.5f, .5f), new Vector2(1600, 300), 64); baslik.characterSpacing = 12;
        jenerik = Metin(cg.transform, "Jenerik", new Vector2(.5f, .5f), new Vector2(1500, 100), 30); jenerik.text = JenerikMetin; jenerik.lineSpacing = 12; jenerik.ForceMeshUpdate();
        jenerik.rectTransform.sizeDelta = new Vector2(1500, jenerik.preferredHeight); jenerik.rectTransform.anchoredPosition = new Vector2(0, -3000);
        cikis = Metin(cg.transform, "Cikis", new Vector2(1, 0), new Vector2(300, 60), 22); cikis.rectTransform.anchoredPosition = new Vector2(-170, 50); cikis.text = "";
        // radyo susar; kapanış müziği: radyodaki "Storm" istasyonunun şarkısı
        var rd = arac.GetComponent<Radyo>(); float sarkiT = rd ? rd.SarkiZamani : 0; if (rd) rd.Sustur();
        var klip = rd && rd.istasyonlar != null ? rd.istasyonlar.Where(i => i.ad.StartsWith("Storm")).Select(i => i.sarki).FirstOrDefault() : null;
        if (klip) { muzik = gameObject.AddComponent<AudioSource>(); muzik.clip = klip; muzik.spatialBlend = 0; muzik.ignoreListenerVolume = true; muzik.volume = .32f; muzik.playOnAwake = false; muzikFiltre = gameObject.AddComponent<AudioLowPassFilter>(); muzikFiltre.cutoffFrequency = 520; muzik.Play(); muzik.time = Mathf.Min(sarkiT, klip.length - 1); }
        baslik.text = "LONG FOREST NIGHT";
    }

    void Otopilot()
    {
        if (Bitti) return;
        var p = arac.transform.position; float s = S(p);
        var ileri = Teget(s) * yon; var sag = new Vector3(ileri.z, 0, -ileri.x);
        var hedef = Eksen(s + yon * 11) + sag * 1.75f;
        float aci = Vector3.SignedAngle(Duz(arac.transform.forward), Duz(hedef - p), Vector3.up);
        arac.testDir = Mathf.Clamp(aci / 22f, -1, 1);
        float hiz = arac.IleriHiz; arac.testGaz = hiz < hedefHiz - 3 ? .55f : hiz > hedefHiz + 4 ? -.2f : .12f;
    }

    void Kamera()
    {
        float t = Time.time - t0; var car = arac.transform.position;
        // vinç çekimi: arkadan ve yukarıdan izler, zamanla yükselip geri çekilir; kadraj yolun ilerisine ve ufka bakar
        var f = Duz(arac.transform.forward).normalized; var sg = new Vector3(f.z, 0, -f.x); float u = Mathf.Max(0, t - 3);
        var vinc = car - f * (9 + u * 1.3f) + Vector3.up * (4.5f + u * 1.0f) - sg * 2.5f;
        vincP = t < .05f ? vinc : Vector3.Lerp(vincP, vinc, Time.deltaTime * 3);
        float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 4f));
        kam.transform.position = Vector3.Lerp(kamBas, vincP, k);
        var hedefBak = Vector3.Lerp(car + Vector3.up, car + f * 45 + Vector3.up * 3, Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 2) / 5f)));
        var bak = Quaternion.LookRotation(hedefBak - kam.transform.position);
        kam.transform.rotation = Quaternion.Slerp(kamBasQ, bak, Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 2.5f)));
        kam.fieldOfView = Mathf.Lerp(fovBas, 48, Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 3) / 6f)));
    }
}
