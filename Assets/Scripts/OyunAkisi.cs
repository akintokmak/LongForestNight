using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Başlangıç akışı: oyuncu (Bob) kampta; araca yaklaşınca E ile biner, dururken E ile iner.
public class OyunAkisi : MonoBehaviour
{
    public GameObject oyuncu;            // Bob Player
    public AracKontrol arac;
    public Camera aracKamera;
    public GameObject sahneKamerasi;     // eski Main Camera (ölçüm için)
    public Transform binmeNoktasi, inmeNoktasi;
    public TextMeshProUGUI ipucu;
    public float binmeMesafe = 2.6f;
    public bool aractaBasla;
    public AudioClip fenerKlik; public GameObject fenerModel;
    Silecek silecek;
    // fener hikâye gereği ancak çamura saplanınca (ya da sonrasında) alınır
    bool FenerAlinabilir => camur && (camur.sapli || camur.kurtuldu);
    public Vector3 fenerYer = new Vector3(.005f, .878f, 1.025f), fenerAci = new Vector3(-3, 52, 0);   // konsol tepesindeki girintinin içi, çapraz yatık

    bool aracta, gecis; GameObject surucu; SurucuAnim sa; HavaKontrol hava; AracKamera ak;
    public bool Aracta => aracta;
    Radyo radyo; Bitis bitis; Ayarlar ayarlar;

    void Start()
    {
        hava = FindAnyObjectByType<HavaKontrol>();
        var st = arac.transform.Find("Surucu"); surucu = st ? st.gameObject : null; sa = st ? st.GetComponent<SurucuAnim>() : null; if (surucu) surucu.SetActive(false);
        ak = aracKamera.GetComponent<AracKamera>();
        if (!GetComponent<Ayarlar>()) gameObject.AddComponent<Ayarlar>(); if (!GetComponent<Giris>()) gameObject.AddComponent<Giris>();
        bool olcum = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-olcum") >= 0;
        if (olcum) { oyuncu.SetActive(false); aracKamera.gameObject.SetActive(false); if (sahneKamerasi) sahneKamerasi.SetActive(true); enabled = false; if (ipucu) ipucu.text = ""; return; }
        if (sahneKamerasi) sahneKamerasi.SetActive(false);
        // karakter yalnızca FPS: kamera modu değiştirme kapalı
        var pi = oyuncu.GetComponent<UnityEngine.InputSystem.PlayerInput>(); var cm = pi ? pi.actions.FindAction("ChangeMode") : null; if (cm != null) cm.Disable();
        aracKamera.gameObject.SetActive(false); arac.kontrolde = false;
        if (aractaBasla) BinAninda();
        var arg = System.Environment.GetCommandLineArgs();
        if (System.Array.IndexOf(arg, "-camurTest") >= 0) StartCoroutine(CamurTesti());
        else if (System.Array.IndexOf(arg, "-profilTest") >= 0) StartCoroutine(ProfilTesti());
        else if (System.Array.IndexOf(arg, "-surusTest") >= 0) StartCoroutine(SurusTesti());
        else if (System.Array.IndexOf(arg, "-kurtarmaTest") >= 0) StartCoroutine(KurtarmaTesti());
        else if (System.Array.IndexOf(arg, "-asfaltTest") >= 0) StartCoroutine(AsfaltTesti());
        else if (System.Array.IndexOf(arg, "-bitisTest") >= 0) StartCoroutine(BitisTesti());
        else if (System.Array.IndexOf(arg, "-ayarTest") >= 0) StartCoroutine(AyarTesti());
    }

    KampAtesi ates; ElFeneri fener; bool egiliyor;

    // ateşi söndürürken çömel: Bob'un kendi çömelme durumu (animasyon + kamera) kullanılır
    void Comel(bool c)
    {
        var inp = oyuncu ? oyuncu.GetComponentInChildren<FlipGameDev.BobCharacterFramework.Character.InputsSystem>(true) : null;
        if (inp) typeof(FlipGameDev.BobCharacterFramework.Character.InputsSystem).GetProperty("CrouchHold").SetValue(inp, c);
    }
    System.Collections.IEnumerator EgilSondur()
    {
        egiliyor = true; Comel(true);
        yield return new WaitForSeconds(.55f);
        ates.Sondur();
        yield return new WaitForSeconds(1.5f);
        Comel(false); egiliyor = false;
    } TextMeshProUGUI kontrolPanel, gorevYazi; public float atesMesafe = 3.2f;

    TextMeshProUGUI Yazi(string ad, Vector2 capa, Vector2 konum, TextAlignmentOptions hiza, float boy)
    {
        var var_ = ipucu.canvas.transform.Find(ad); if (var_) return var_.GetComponent<TextMeshProUGUI>();   // sahnede hazırsa onu kullan (Akin düzenleyebilir)
        var g = new GameObject(ad, typeof(RectTransform)); g.transform.SetParent(ipucu.canvas.transform, false);
        var rt = (RectTransform)g.transform; rt.anchorMin = rt.anchorMax = rt.pivot = capa; rt.anchoredPosition = konum; rt.sizeDelta = new Vector2(420, 400);
        rt.pivot = capa; var t = g.AddComponent<TextMeshProUGUI>(); t.font = ipucu.font; t.fontSize = boy; t.alignment = hiza; t.color = new Color(1, 1, 1, .92f); t.text = "";
        t.outlineWidth = .18f; t.outlineColor = new Color32(0, 0, 0, 200); return t;
    }

    void Update()
    {
        if (!ayarlar) { ayarlar = GetComponent<Ayarlar>(); if (!ayarlar) ayarlar = gameObject.AddComponent<Ayarlar>(); }
        if (Ayarlar.Acik || Giris.Aktif) return;
        if (hava) hava.disKameraKat = Mathf.MoveTowards(hava.disKameraKat, aracta && ak && !ak.kabin && !ak.sekans ? 1.33f : 1, Time.deltaTime * 2);
        if (hava) hava.icerde = aracta && (!sa || sa.KapiKapali) && (!ak || ak.kabin || ak.sekans);   // dış kamerada dış sesler net
        if (!ates) ates = FindAnyObjectByType<KampAtesi>();
        if (ipucu && !kontrolPanel) { kontrolPanel = Yazi("KontrolPanel", new Vector2(1, .5f), new Vector2(-30, 0), TextAlignmentOptions.Right, 28); gorevYazi = Yazi("Gorev", new Vector2(0, 1), new Vector2(30, -60), TextAlignmentOptions.TopLeft, 28); gorevYazi.rectTransform.pivot = new Vector2(0, 1); }
        if (!fener) { fener = GetComponent<ElFeneri>(); if (!fener) fener = gameObject.AddComponent<ElFeneri>(); fener.klik = fenerKlik; if (fenerModel) fener.modelPrefab = fenerModel; var oc = oyuncu.GetComponentInChildren<Camera>(true); if (!oc && Camera.main != aracKamera) oc = Camera.main; if (oc) fener.Kur(oc.transform);
            // fener konsolun üstünde, dörtlü düğmesinin üzerinde (görünür)
            fener.KoltugaKoy(arac.transform, fenerYer, fenerAci); }
        if (!camur && arac) { camur = arac.GetComponent<AracCamur>(); if (!camur) camur = arac.gameObject.AddComponent<AracCamur>(); }
        if (!radyo && arac) radyo = arac.GetComponent<Radyo>();
        if (!bitis) { bitis = GetComponent<Bitis>(); if (!bitis) bitis = gameObject.AddComponent<Bitis>(); }
        if (!kurtarma) { kurtarma = GetComponent<Kurtarma>(); if (!kurtarma) kurtarma = gameObject.AddComponent<Kurtarma>(); }
        if (!silecek && arac) silecek = arac.GetComponentInChildren<Silecek>(true);
        if (fener && !fener.alindi) fener.vurgu = camur && camur.sapli ? 1 : 0;
        bool atesBitti = !ates || ates.Sondu;
        // yağmur bastırınca kamp ateşi kendiliğinden söner
        if (ates && !ates.Sondu && hava && hava.yagmur > .35f && !aracta) { ates.Sondur(); atesYagmurla = true; }
        if (gorevYazi) { var h = Hedef(atesBitti); gorevYazi.text = h == null ? "" : "<b>Görev</b>\n<size=85%>" + h + "</size>"; }
        IcSesGoster(Dusunce(atesBitti));
        // bitiş sinematiği: HUD ve girdi kapanır, yalnızca iç ses kalır
        if (bitis && bitis.Aktif) { if (kontrolPanel) kontrolPanel.text = ""; if (gorevYazi) gorevYazi.text = ""; if (ipucu) ipucu.text = ""; return; }
        if (kontrolPanel) kontrolPanel.text = aracta && !gecis ?
            $"<b>E</b>  Motor {(arac.motorAcik ? "durdur" : "çalıştır")}\n<b>W</b>  Gaz\n<b>S</b>  Fren / geri\n<b>A / D</b>  Sol / sağ\n<b>Space</b>  El freni\n<b>L</b>  Farlar: {FarDurum}\n<b>Q</b>  Dörtlü {(Dortlu ? "<color=#ffb347>açık</color>" : "kapalı")}\n<b>I</b>  İç ışık {(IcIsik ? "<color=#ffe08a>açık</color>" : "kapalı")}\n<b>Y</b>  Silecek: {(silecek ? silecek.ModAd : "-")}\n{(radyo ? $"<b>R</b>  Radyo {(radyo.Acik ? "<color=#8fc8ff>" + radyo.IstasyonAd + "</color>" : "kapalı")}\n" + (radyo.Acik ? $"<b>T</b>  İstasyon değiştir\n<b>Tekerlek</b>  Radyo sesi {radyo.Kademe}/10\n" : "") : "")}<b>C</b>  Kamera\n<b>Sağ tık</b>  Yakınlaştır\n<b>F</b>  Araçtan in{(fener && !fener.alindi && FenerAlinabilir ? "\n<b>G</b>  El fenerini al <size=80%>(konsol üstü)</size>" : "")}" : (!gecis && fener && fener.alindi ? $"<b>G</b>  Feneri {(fener.elde ? "kaldır" : "eline al")}\n<b>F</b>  Işık {(fener.acik ? "<color=#ffe08a>açık</color>" : "kapalı")}" : "");
        if (gecis) { if (ipucu) ipucu.text = ""; return; }
        var k = Keyboard.current; bool e = k != null && k.eKey.wasPressedThisFrame, f = k != null && k.fKey.wasPressedThisFrame;
        if (!aracta)
        {
            if (f && fener) fener.Degistir();
            if (k != null && k.gKey.wasPressedThisFrame && fener) fener.EleAlKaldir();
            if (kurtarma && kurtarma.Etkilesim(e, out var kip)) { if (ipucu) ipucu.text = kip; return; }
            bool fenerYakin = false;
            bool atesYakin = ates && !ates.Sondu && Vector3.Distance(oyuncu.transform.position, ates.transform.position) < atesMesafe;
            float d = Vector3.Distance(oyuncu.transform.position, binmeNoktasi.position);
            bool yakin = d < binmeMesafe;
            if (fenerYakin)
            {
                if (ipucu) ipucu.text = "<b>E</b>  El fenerini al";
                if (e) { fener.Al(); e = false; }
            }
            else if (atesYakin)
            {
                if (ipucu) ipucu.text = "<b>Sol tık</b>  Ateşi söndür";
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !egiliyor) StartCoroutine(EgilSondur());
            }
            else if (ipucu) ipucu.text = yakin ? (atesBitti ? "<b>E</b>  Araca bin" : "Önce kamp ateşini söndür") : "";
            if (yakin && e && atesBitti) StartCoroutine(Bin());
        }
        else
        {
            bool durgun = arac.Hiz < 3;
            if (ipucu) ipucu.text = !arac.motorAcik ? "<b>E</b>  Motoru çalıştır" : kurtarma && kurtarma.AracIpucu != null ? kurtarma.AracIpucu : "";
            if (e) { if (!arac.motorAcik) arac.motorAcik = true; else if (durgun) arac.motorAcik = false; }
            if (durgun && f) StartCoroutine(In());
            if (k != null && k.gKey.wasPressedThisFrame && fener && !fener.alindi && FenerAlinabilir) { fener.Al(); fener.EleAlKaldir(); }   // alınır, inene kadar elde değil
        }
    }
    AracCamur camur; Kurtarma kurtarma;
    bool atesYagmurla;
    // iç ses: ekranın ortasında, biraz üstte; düşünce değişince belirir, bir süre kalıp söner
    TextMeshProUGUI icSesYazi; string sonDusunce; float dusunceT = -99; readonly System.Collections.Generic.HashSet<string> gosterilen = new System.Collections.Generic.HashSet<string>();
    public float dusunceSure = 6;
    void IcSesGoster(string d)
    {
        if (!ipucu) return;
        if (!icSesYazi)
        {
            icSesYazi = Yazi("IcSes", new Vector2(.5f, .72f), Vector2.zero, TextAlignmentOptions.Center, 34);
            icSesYazi.rectTransform.sizeDelta = new Vector2(1100, 220); icSesYazi.fontStyle = FontStyles.Italic; icSesYazi.color = new Color32(0xd9, 0xa5, 0x20, 0xff); icSesYazi.outlineWidth = .22f;
        }
        if (!string.IsNullOrEmpty(d) && d != sonDusunce && gosterilen.Add(d)) { sonDusunce = d; dusunceT = Time.time; icSesYazi.text = d; }
        float g = Time.time - dusunceT; icSesYazi.alpha = g < .5f ? g / .5f : g < dusunceSure ? 1 : Mathf.Clamp01(1 - (g - dusunceSure) / 1.5f);
    }
    string Hedef(bool atesBitti)
    {
        bool fenerYok = fener && !fener.alindi && camur && camur.sapli;
        string h;
        if (!atesBitti) h = "Kamp ateşini söndür";
        else if (!aracta && (!camur || (!camur.sapli && !camur.kurtuldu))) h = "Araca bin";
        else if (aracta && !arac.motorAcik && !(camur && (camur.sapli || camur.kurtuldu))) h = "Motoru çalıştır";
        else if (kurtarma && kurtarma.Hedef != null) h = kurtarma.Hedef;
        else h = "Orman yolundan şehre ulaş";
        if (fenerYok) h += "\nKonsoldaki el fenerini al (G)";
        return h;
    }
    // yalnızca hikâyenin önemli anları; her düşünce bir kez
    string Dusunce(bool atesBitti)
    {
        if (bitis && bitis.Aktif) return "Asfalt... Sonunda.";
        if (!atesBitti) return hava && hava.yagmur > .05f ? "Yağmur başlıyor... Ateşi söndürüp hemen gitmeliyim." : "Fırtına geliyor. Ateşi söndürüp gitmeliyim.";
        if (atesYagmurla && !aracta && !(camur && (camur.sapli || camur.kurtuldu))) return "Yağmur ateşi söndürdü. Artık gitmem lazım.";
        if (kurtarma && kurtarma.Gorev != null)
        {
            var g = kurtarma.Gorev;
            if (fener && !fener.alindi && kurtarma.asama == Kurtarma.Asama.Taslar) g += "\nDışarısı zifiri karanlık... Konsoldaki feneri almalıyım.";
            return g;
        }
        return null;
    }
    bool IcIsik { get { var ai = arac.GetComponent<AracIsik>(); return ai && ai.icAcik; } }
    bool Dortlu { get { var ai = arac.GetComponent<AracIsik>(); return ai && ai.dortlu; } }
    string FarDurum { get { var ai = arac.GetComponent<AracIsik>(); return !ai || ai.far == AracIsik.Far.Kapali ? "kapalı" : ai.far == AracIsik.Far.Kisa ? "<color=#ffd76a>kısa</color>" : "<color=#9fd3ff>uzun</color>"; } }

    System.Collections.IEnumerator SurusTesti()
    {
        var kok = System.IO.Path.GetDirectoryName(Application.dataPath);
        void Cek(string ad) => ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(kok, "surus_" + ad + ".png"));
        var sb = new System.Text.StringBuilder();
        yield return new WaitForSeconds(2); Cek("0_bob");
        if (!ates) ates = FindAnyObjectByType<KampAtesi>();
        if (ates) { var cc0 = oyuncu.GetComponent<CharacterController>(); if (cc0) cc0.enabled = false; oyuncu.transform.position = ates.transform.position + Vector3.right * 2; oyuncu.transform.LookAt(new Vector3(ates.transform.position.x, oyuncu.transform.position.y, ates.transform.position.z)); if (cc0) cc0.enabled = true; yield return new WaitForSeconds(1); Cek("0_ates"); StartCoroutine(EgilSondur()); yield return new WaitForSeconds(.8f); Cek("0_egilme"); yield return new WaitForSeconds(2.7f); Cek("0_ates_sondu");  sb.AppendLine("ates sondu=" + ates.Sondu); }
        yield return new WaitForSeconds(1);
        var cc = oyuncu.GetComponent<CharacterController>(); if (cc) cc.enabled = false; oyuncu.transform.position = binmeNoktasi.position; if (cc) cc.enabled = true;
        float t0 = Time.time; StartCoroutine(Bin()); yield return null;
        var anlar = new[] { .4f, .9f, 1.4f, 1.9f }; int ci = 0;
        while (gecis) { float t = Time.time - t0; if (ci < anlar.Length && t > anlar[ci]) { Cek("1_binis_" + ci); ci++; } yield return null; }
        sb.AppendLine($"binis {Time.time - t0:F1} sn, ic ses={hava?.icerde}");
        yield return new WaitForSeconds(.5f); Cek("2_motor_kapali"); arac.motorAcik = true; var ai2 = arac.GetComponent<AracIsik>(); if (ai2) ai2.far = AracIsik.Far.Kisa; if (ai2) ai2.icAcik = true; if (silecek) silecek.mod = 1; yield return new WaitForSeconds(2.5f); Cek("3_kabin_eller"); var rd = arac.GetComponent<Radyo>(); if (rd) { rd.TestAc(); yield return new WaitForSeconds(1.6f); Cek("3r_radyo"); sb.AppendLine("RADYO " + rd.Durum); rd.TestSonraki(); yield return new WaitForSeconds(1.2f); sb.AppendLine("RADYO2 " + rd.Durum); } yield return new WaitForSeconds(.45f); Cek("3b_silecek"); yield return null; if (ai2) ai2.icAcik = false; if (silecek) silecek.mod = 0;
        if (silecek && hava)
        {   // yağmur: sileceksiz cam bulanır, silecek açılınca süpürdüğü yer temizlenir
            var ha = FindAnyObjectByType<HavaAkisi>(); bool hc = ha && ha.calis; if (ha) ha.calis = false; float y0 = hava.yagmur; var yc = arac.GetComponentInChildren<YagmurCam>();
            hava.yagmur = 1; silecek.otomatik = false; silecek.mod = 0; yield return new WaitForSeconds(5f); Cek("3c_yagmur_sileceksiz");
            sb.AppendLine($"yagmur cam: kaplama={(yc ? yc.name : "yok")} su orta={(yc ? yc.Su(32 * 128 + 64) : -1):F2}");
            silecek.otomatik = true; yield return new WaitForSeconds(.55f); Cek("3d_yagmur_supurme"); yield return new WaitForSeconds(1.6f); Cek("3e_yagmur_temiz");
            sb.AppendLine($"silecek oto: {silecek.ModAd} su orta={(yc ? yc.Su(32 * 128 + 64) : -1):F2}");
            silecek.otomatik = false; silecek.mod = 0; hava.yagmur = y0; if (ha) ha.calis = hc; if (yc) yc.Temizle(); yield return new WaitForSeconds(1.3f); silecek.otomatik = true;
        }
        {   // önden: uzun far + dörtlü hâlesi (yolda, sürüşten önce)
            yield return null; yield return null;   // önceki kare yakalansın
            if (ai2) { ai2.far = AracIsik.Far.Uzun; ai2.dortlu = true; }
            var cm = Camera.main.transform; ak.enabled = false; var eP = cm.position; var eR = cm.rotation;
            cm.position = arac.transform.TransformPoint(new Vector3(2f, 1.4f, 11f)); cm.LookAt(arac.transform.TransformPoint(new Vector3(0, .7f, 1.5f)));
            yield return new WaitForSeconds(.4f); Cek("4d_dis_on"); yield return null; yield return null;
            cm.SetPositionAndRotation(eP, eR); ak.enabled = true; if (ai2) { ai2.far = AracIsik.Far.Kisa; ai2.dortlu = false; }
        }
        for (int i = 0; i < 9; i++)
        {
            arac.testGaz = i < 5 ? 1 : (i < 7 ? -1 : 0); arac.testDir = i >= 2 && i < 4 ? .6f : 0;
            yield return new WaitForSeconds(1);
            sb.AppendLine($"t={i + 1} hiz={arac.Hiz:F1} fps={1 / Time.smoothDeltaTime:F0} orman={hava?.ormanSes?.volume:F2} yagmur={hava?.yagmurSes?.volume:F2} | {arac.Durum}");
            if (i == 3) { Cek("4_kabin_donus"); if (ai2) { ai2.far = AracIsik.Far.Uzun; ai2.dortlu = true; } ak.kabin = false; }
            if (i == 5) { Cek("4b_dis_fren"); var ai5 = arac.GetComponent<AracIsik>(); sb.AppendLine($"STOP fren={arac.Frenliyor} kontrolde={arac.kontrolde} sol={ai5.stopSol?.enabled}/{ai5.stopSol?.intensity} sag={ai5.stopSag?.enabled}/{ai5.stopSag?.intensity} far={ai5.far} isikSiniri={UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset?.maxAdditionalLightsCount} kalite={QualitySettings.names[QualitySettings.GetQualityLevel()]}"); }
            if (i == 7) Cek("4c_dis_dortlu");
        }
        ak.kabin = false; yield return new WaitForSeconds(1.5f); Cek("5_dis");
        ak.kabin = true; yield return new WaitForSeconds(.5f);
        float t1 = Time.time; StartCoroutine(In()); yield return null; var anl2 = new[] { .5f, 1f, 1.6f }; int cj = 0;
        while (gecis) { if (cj < anl2.Length && Time.time - t1 > anl2[cj]) { Cek("6_inis_" + cj); cj++; } yield return null; }
        sb.AppendLine($"inis {Time.time - t1:F1} sn, oyuncu {oyuncu.transform.position:F2} arac {arac.transform.position:F2}");
        yield return new WaitForSeconds(1); Cek("7_disarida"); if (fener) { fener.Al(); fener.acik = false; fener.Degistir(); yield return new WaitForSeconds(.6f); Cek("8_fener"); fener.Degistir(); }
        System.IO.File.WriteAllText(System.IO.Path.Combine(kok, "surus_test.txt"), sb.ToString()); Application.Quit();
    }

    // çamur testi: aracı çamurun 16 m gerisine koy, 45 km/h ile sür, saplanmayı ve tekerlekleri çek
    // çıkış asfaltı: gece + yağmurda aracı kavşağın önüne koyup kareler alır
    System.Collections.IEnumerator AsfaltTesti()
    {
        var kok = System.IO.Path.GetDirectoryName(Application.dataPath);
        void Cek(string ad) => ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(kok, "asfalt_" + ad + ".png"));
        yield return new WaitForSeconds(1.5f); if (ates) ates.Sondur();
        var asf = FindAnyObjectByType<Asfalt>(); var rb = arac.GetComponent<Rigidbody>();
        Vector3 Zemin(Vector3 p) { foreach (var h in Physics.RaycastAll(p + Vector3.up * 30, Vector3.down, 80, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) if (!h.collider.transform.IsChildOf(arac.transform)) return h.point; return p; }
        var bas = Zemin(asf.kavsak - asf.ileri * 26); var q = Quaternion.LookRotation(asf.ileri);
        rb.isKinematic = true; arac.transform.SetPositionAndRotation(bas + Vector3.up * .9f, q); rb.position = bas + Vector3.up * .9f; rb.rotation = q; Physics.SyncTransforms(); yield return new WaitForFixedUpdate(); rb.isKinematic = false;
        BinAninda(); arac.motorAcik = true; var ai = arac.GetComponent<AracIsik>(); if (ai) ai.far = AracIsik.Far.Kisa;
        if (hava) { var ha = hava.GetComponent<HavaAkisi>(); if (ha) ha.enabled = false; var ag = System.Environment.GetCommandLineArgs(); int ki = System.Array.IndexOf(ag, "-karanlik"); hava.karanlik = ki >= 0 ? float.Parse(ag[ki + 1], System.Globalization.CultureInfo.InvariantCulture) : .9f; hava.yagmur = 1; }
        yield return new WaitForSeconds(3f); Cek("0_kabin_yaklasma");
        ak.kabin = false; yield return new WaitForSeconds(1.5f); Cek("1_dis_yaklasma");
        arac.testGaz = .5f; float t0 = Time.time; while (Time.time - t0 < 8 && Vector3.Dot(arac.transform.position - asf.kavsak, asf.ileri) < -9) yield return null; arac.testGaz = 0; arac.testDir = 0; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
        yield return new WaitForSeconds(2f); Cek("2_dis_kavsak"); ak.kabin = true; yield return new WaitForSeconds(1f); Cek("3_kabin_kavsak");
        var cm = Camera.main.transform; ak.enabled = false; cm.position = asf.kavsak + asf.yolYon * 30 + Vector3.up * 2.2f - asf.ileri * 1.5f; cm.LookAt(asf.kavsak + Vector3.up * 1); yield return new WaitForSeconds(.5f); Cek("4_yoldan_kavsak");
        cm.position = asf.kavsak - asf.ileri * 14 + Vector3.up * 9; cm.LookAt(asf.kavsak + asf.ileri * 3); yield return new WaitForSeconds(.5f); Cek("5_ustten");
        yield return new WaitForSeconds(.5f); Application.Quit();
    }

    // bitiş: aracı asfaltta kavşak çıkışına koyar, Kütahya yönüne sürer; sinematik kareleri
    System.Collections.IEnumerator BitisTesti()
    {
        var kok = System.IO.Path.GetDirectoryName(Application.dataPath);
        void Cek(string ad) => ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(kok, "bitis_" + ad + ".png"));
        var sb = new System.Text.StringBuilder(); yield return new WaitForSeconds(1.5f); if (ates) ates.Sondur();
        var asf = FindAnyObjectByType<Asfalt>(); var rb = arac.GetComponent<Rigidbody>();
        Vector3 Zemin(Vector3 p) { foreach (var h in Physics.RaycastAll(p + Vector3.up * 30, Vector3.down, 80, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) if (!h.collider.transform.IsChildOf(arac.transform)) return h.point; return p; }
        var sagY = new Vector3(asf.yolYon.z, 0, -asf.yolYon.x); var bas = Zemin(asf.kavsak + asf.yolYon * 4 + sagY * 1.75f); var q = Quaternion.LookRotation(asf.yolYon);
        rb.isKinematic = true; arac.transform.SetPositionAndRotation(bas + Vector3.up * .9f, q); rb.position = bas + Vector3.up * .9f; rb.rotation = q; Physics.SyncTransforms(); yield return new WaitForFixedUpdate(); rb.isKinematic = false;
        BinAninda(); arac.motorAcik = true; var ai = arac.GetComponent<AracIsik>(); if (ai) ai.far = AracIsik.Far.Kisa;
        if (hava) { var ha = hava.GetComponent<HavaAkisi>(); if (ha) ha.enabled = false; hava.karanlik = .9f; hava.yagmur = 1; }
        yield return new WaitForSeconds(2f); ak.kabin = false; arac.testGaz = .6f; arac.testDir = 0;
        float t0 = Time.time; while (!bitis.Aktif && Time.time - t0 < 15) yield return null;
        sb.AppendLine($"bitis aktif={bitis.Aktif} sure={Time.time - t0:F1}");
        float tb = Time.time; bitis.jenerikHiz = 160; float[] anlar = { .2f, 2, 4.5f, 7, 9.5f, 11.5f, 16, 30, 40, 50 }; int ci = 0;
        while (Time.time - tb < 72)
        {
            if (ci < anlar.Length && Time.time - tb > anlar[ci]) { Cek(ci + "_" + anlar[ci].ToString("F0")); sb.AppendLine("sonMenu=" + bitis.SonMenuBilgi); var p = arac.transform.position; sb.AppendLine($"t={anlar[ci]} hiz={arac.IleriHiz:F0} poz={p:F1} yanal={Vector3.Dot(p - asf.kavsak, asf.ileri):F1} dir={arac.testDir:F2} ses={AudioListener.volume:F2} muzik={bitis.MuzikDurum}"); var kc = Camera.main; var kr = GameObject.Find("Kasaba")?.GetComponent<Renderer>(); sb.AppendLine($"   kam={kc.name} far={kc.farClipPlane} kasaba={(kr ? kr.isVisible + " ekran=" + kc.WorldToViewportPoint(kr.bounds.center).ToString("F2") : "yok")} kamPoz={kc.transform.position:F0} kamIleri={kc.transform.forward:F2}"); System.IO.File.WriteAllText(System.IO.Path.Combine(kok, "bitis_test.txt"), sb.ToString()); ci++; }
            yield return null;
        }
        sb.AppendLine("bitti=" + bitis.Bitti + " sonMenu=" + bitis.SonMenuAcik);
        System.IO.File.WriteAllText(System.IO.Path.Combine(kok, "bitis_test.txt"), sb.ToString()); Application.Quit();
    }

    System.Collections.IEnumerator AyarTesti()
    {
        var kok = System.IO.Path.GetDirectoryName(Application.dataPath); var sb = new System.Text.StringBuilder();
        yield return new WaitForSeconds(3); while (!ayarlar) yield return null;
        sb.AppendLine("once " + ayarlar.Durum); float t0 = Time.time;
        ayarlar.Ac(); yield return new WaitForSecondsRealtime(1); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(kok, "ayar_0_panel.png")); yield return new WaitForSecondsRealtime(.5f);
        sb.AppendLine($"acikken {ayarlar.Durum} oyunZamaniIlerledi={Time.time - t0:F2} imlec={Cursor.lockState}/{Cursor.visible} es={UnityEngine.EventSystems.EventSystem.current != null}");
        ayarlar.Kapat(); yield return new WaitForSeconds(1); sb.AppendLine($"kapali {ayarlar.Durum} imlec={Cursor.lockState}");
        System.IO.File.WriteAllText(System.IO.Path.Combine(kok, "ayar_test.txt"), sb.ToString()); Application.Quit();
    }

    System.Collections.IEnumerator CamurTesti()
    {
        var kok = System.IO.Path.GetDirectoryName(Application.dataPath);
        void Cek(string ad) => ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(kok, "camur_" + ad + ".png"));
        var sb = new System.Text.StringBuilder(); yield return new WaitForSeconds(1.5f);
        StartCoroutine(Bekci(40, () => { sb.AppendLine("ZAMAN ASIMI"); System.IO.File.WriteAllText(System.IO.Path.Combine(kok, "camur_test.txt"), sb.ToString()); }));
        var ca = GameObject.Find("CamurAlani").transform; var rb = arac.GetComponent<Rigidbody>();
        if (ates) ates.Sondur();
        Vector3 Zemin(Vector3 p) { foreach (var h in Physics.RaycastAll(p + Vector3.up * 30, Vector3.down, 80, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) if (!h.collider.transform.IsChildOf(arac.transform)) return h.point; return p; }
        var bas = Zemin(ca.TransformPoint(new Vector3(0, 0, -16)));
        var hedefR = Quaternion.LookRotation(ca.forward); rb.isKinematic = true; arac.transform.SetPositionAndRotation(bas + Vector3.up * .9f, hedefR); rb.position = bas + Vector3.up * .9f; rb.rotation = hedefR; Physics.SyncTransforms(); yield return new WaitForFixedUpdate(); rb.isKinematic = false; rb.linearVelocity = Vector3.zero;
        sb.AppendLine("baslangic yerel=" + ca.InverseTransformPoint(arac.transform.position).ToString("F1"));
        BinAninda(); arac.motorAcik = true; var ai = arac.GetComponent<AracIsik>(); if (ai) ai.far = AracIsik.Far.Uzun;
        yield return new WaitForSeconds(1.5f);
        rb.linearVelocity = ca.forward * 12.5f; arac.testGaz = 1; float t0 = Time.time; bool cekildi = false;
        while (Time.time - t0 < 9)
        {
            var y = ca.InverseTransformPoint(arac.transform.position);
            sb.AppendLine($"t={Time.time - t0:F1} z={y.z:F1} x={y.x:F1} hiz={arac.IleriHiz:F1} sapli={camur.sapli} batma={camur.batma:F2} kayma={arac.TekerKayma:F2}");
            if (!cekildi && camur.SinematikteMi) { yield return new WaitForSeconds(1.5f); Cek("1_sinematik"); cekildi = true; continue; }
            yield return new WaitForSeconds(.5f);
        }
        Cek("2_kabin_sapli"); yield return null; yield return null;
        var cm = Camera.main.transform; ak.enabled = false;
        void Bak(Vector3 yer, Vector3 hedef) { cm.position = arac.transform.TransformPoint(yer); cm.LookAt(arac.transform.TransformPoint(hedef)); }
        { float bek = (1.1f - Time.time % 2.2f + 2.2f) % 2.2f; Bak(new Vector3(.38f, 1.12f, .05f), new Vector3(.005f, .878f, 1.025f)); yield return new WaitForSeconds(bek); Cek("2b_fener_parilti"); yield return null; yield return null; }
        if (ai) ai.dortlu = true;
        Bak(new Vector3(4.2f, 1.1f, -1.2f), new Vector3(0, .3f, -.6f)); yield return new WaitForSeconds(.4f); Cek("3_yandan"); yield return null; yield return null;
        Bak(new Vector3(2.2f, .55f, -3.6f), new Vector3(.9f, .2f, -1.75f)); yield return new WaitForSeconds(.4f); Cek("4_arka_teker"); yield return null; yield return null;
        Bak(new Vector3(2.2f, .55f, 3.6f), new Vector3(.9f, .2f, 1.6f)); yield return new WaitForSeconds(.4f); Cek("5_on_teker"); yield return null; yield return null;
        foreach (var t in arac.tekerler) { t.c.GetWorldPose(out var p, out _); var zy = Zemin(p).y; var tg = t.gorsel ? t.gorsel.GetComponentInChildren<Renderer>() : null; sb.AppendLine($"teker {t.c.name} on={t.on} merkez-zemin={p.y - zy:F3} lastikAlti-zemin={(tg ? tg.bounds.min.y - zy : 0):F3} yaricap={t.c.radius:F3} rpm={t.c.rpm:F0}"); }
        foreach (Transform c in arac.transform) if (c.name.StartsWith("CamurTumsek") || c.name.StartsWith("CamurSicrama")) { var ps = c.GetComponent<ParticleSystem>(); var rr = c.GetComponent<Renderer>(); sb.AppendLine($"{c.name} aktif={c.gameObject.activeInHierarchy} yer={c.localPosition:F2} olcek={c.localScale:F2} mat={(rr ? rr.sharedMaterial?.shader.name : "-")} parcacik={(ps ? ps.particleCount : -1)}"); }
        sb.AppendLine("gaz=" + arac.GazGirdisi + " motor=" + arac.motorAcik);
        camur.Kurtul(); arac.testGaz = 1; yield return new WaitForSeconds(3); sb.AppendLine($"kurtul sonrasi hiz={arac.IleriHiz:F1}");
        System.IO.File.WriteAllText(System.IO.Path.Combine(kok, "camur_test.txt"), sb.ToString()); Application.Quit();
    }

    // Kurtarma akışı: saplan, taşları koy, gaz (umut + gömülme), ağaca bağla, vinç, kurtuluş
    System.Collections.IEnumerator KurtarmaTesti()
    {
        var kok = System.IO.Path.GetDirectoryName(Application.dataPath); Application.runInBackground = true;
        void Cek(string ad) => ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(kok, "kurtar_" + ad + ".png"));
        var sb = new System.Text.StringBuilder(); yield return new WaitForSeconds(1.5f);
        StartCoroutine(Bekci(90, () => { sb.AppendLine("ZAMAN ASIMI"); System.IO.File.WriteAllText(System.IO.Path.Combine(kok, "kurtar_test.txt"), sb.ToString()); }));
        var ca = GameObject.Find("CamurAlani").transform; var rb = arac.GetComponent<Rigidbody>();
        if (ates) ates.Sondur();
        Vector3 Zemin(Vector3 p) { foreach (var h in Physics.RaycastAll(p + Vector3.up * 30, Vector3.down, 80, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) if (!h.collider.transform.IsChildOf(arac.transform)) return h.point; return p; }
        var bas = Zemin(ca.TransformPoint(new Vector3(0, 0, -16)));
        var hedefR = Quaternion.LookRotation(ca.forward); rb.isKinematic = true; arac.transform.SetPositionAndRotation(bas + Vector3.up * .9f, hedefR); rb.position = bas + Vector3.up * .9f; rb.rotation = hedefR; Physics.SyncTransforms(); yield return new WaitForFixedUpdate(); rb.isKinematic = false; rb.linearVelocity = Vector3.zero;
        BinAninda(); arac.motorAcik = true; var ai = arac.GetComponent<AracIsik>(); if (ai) ai.far = AracIsik.Far.Uzun;
        if (hava) { var ha = hava.GetComponent<HavaAkisi>(); if (ha) ha.enabled = false; var ag = System.Environment.GetCommandLineArgs(); int ki = System.Array.IndexOf(ag, "-karanlik"); hava.karanlik = ki >= 0 && ki + 1 < ag.Length ? float.Parse(ag[ki + 1], System.Globalization.CultureInfo.InvariantCulture) : .9f; }
        yield return new WaitForSeconds(1.5f);
        rb.linearVelocity = ca.forward * 12.5f; arac.testGaz = 1; yield return new WaitForSeconds(9); arac.testGaz = 0;
        string Z() { var y = ca.InverseTransformPoint(arac.transform.position); return $"z={y.z:F2} x={y.x:F2} batma={camur.batma:F2} sapli={camur.sapli} asama={kurtarma.asama}"; }
        sb.AppendLine("saplandi " + Z()); yield return new WaitForSeconds(1);
        var cm = Camera.main.transform; ak.enabled = false;
        void Bak(Vector3 yer, Vector3 hedef) { cm.position = arac.transform.TransformPoint(yer); cm.LookAt(arac.transform.TransformPoint(hedef)); }
        Bak(new Vector3(-3.2f, 1.6f, 3f), new Vector3(0, -.3f, 0)); yield return new WaitForSeconds(.3f); Cek("0_taslar_yerde"); yield return null;
        // oyuncu gibi: taşın yanına git, E; arka tekere git, E
        var occ = oyuncu.GetComponent<CharacterController>();
        void Isinla(Vector3 p) { if (occ) occ.enabled = false; oyuncu.transform.position = p; if (occ) occ.enabled = true; }
        { ak.enabled = false; var tp0 = kurtarma.TasPoz(2); cm.position = tp0 + new Vector3(.9f, .9f, .6f); cm.LookAt(tp0); yield return new WaitForSeconds(1.1f); Cek("0b_tas_yakin"); yield return null; }
        for (int ti = 0; ti < 2; ti++)
        {
            Isinla(kurtarma.TasPoz(ti) + Vector3.right * .8f);
            kurtarma.Etkilesim(false, out var ip1); kurtarma.Etkilesim(true, out _); sb.AppendLine($"tas{ti} yaninda ipucu='{ip1}' elde={kurtarma.TasElde}");
            if (ti == 0) { var ok0 = kurtarma.OyuncuKam; ok0.rotation = Quaternion.LookRotation(arac.transform.position - ok0.position); var anaK = Camera.main; float eskiFov = anaK.fieldOfView; var pcam = ok0.GetComponent<Camera>(); anaK.fieldOfView = pcam ? pcam.fieldOfView : 60; sb.AppendLine($"fov arac={eskiFov:F0} oyuncu={(pcam ? pcam.fieldOfView : -1):F0}"); yield return null; cm.SetPositionAndRotation(ok0.position, ok0.rotation); yield return new WaitForSeconds(.3f); cm.SetPositionAndRotation(ok0.position, ok0.rotation); yield return null; Cek("0c_tas_elde"); yield return null; anaK.fieldOfView = eskiFov; sb.AppendLine("ELDE " + kurtarma.TasDurum(Camera.main) + " kamPoz=" + Camera.main.transform.position.ToString("F2") + " okPoz=" + ok0.position.ToString("F2")); }
            var tekerler = arac.tekerler.Where(w => !w.on).ToArray(); tekerler[ti].c.GetWorldPose(out var tp, out _);
            Isinla(tp + arac.transform.right * (tekerler[ti].c.transform.localPosition.x > 0 ? 1.1f : -1.1f));
            kurtarma.Etkilesim(false, out var ip2); kurtarma.Etkilesim(true, out _); sb.AppendLine($"teker{ti} yaninda ipucu='{ip2}' elde={kurtarma.TasElde}");
        }
        sb.AppendLine("gorev: " + kurtarma.Gorev);
        if (kurtarma.Hedef != null && kurtarma.Hedef.Contains("(")) kurtarma.TestTaslariKoy();
        ak.enabled = false; Bak(new Vector3(-2.5f, .45f, .4f), new Vector3(-.9f, -.6f, -1.2f)); yield return new WaitForSeconds(.4f); Cek("1_tas_teker"); yield return null; sb.AppendLine("TEKER " + kurtarma.TasDurum(Camera.main));
        ak.enabled = true; float z0 = ca.InverseTransformPoint(arac.transform.position).z;
        arac.testGaz = 1; yield return new WaitForSeconds(.3f); sb.AppendLine("gaz " + Z());
        yield return new WaitForSeconds(1.4f); sb.AppendLine($"itme sonu {Z()} ilerleme={ca.InverseTransformPoint(arac.transform.position).z - z0:F2}");
        arac.testGaz = 0; yield return new WaitForSeconds(3); sb.AppendLine("gomuldu " + Z()); sb.AppendLine("gorev: " + kurtarma.Gorev);
        arac.testGaz = 1; yield return new WaitForSeconds(2); sb.AppendLine("tekrar gaz " + Z()); arac.testGaz = 0;
        sb.AppendLine("agac baglandi=" + kurtarma.TestBagla() + " aday=" + kurtarma.AgacSayisi + " yerel=" + kurtarma.BagliAgacYerel.ToString("F1"));
        ak.enabled = false; Bak(new Vector3(3.5f, 2.2f, -2.5f), new Vector3(0, 0, 6)); yield return new WaitForSeconds(.5f); Cek("2_halat_bagli"); yield return null;
        Bak(new Vector3(-1.6f, 1.2f, 4.6f), new Vector3(0, -.2f, 2.7f)); yield return new WaitForSeconds(.3f); Cek("2b_kanca"); yield return null; ak.enabled = true;
        yield return new WaitForSeconds(.3f); kurtarma.TestCek(); float t0 = Time.time; bool cekildi = false;
        while (kurtarma.asama == Kurtarma.Asama.Cekiliyor && Time.time - t0 < 30)
        {
            sb.AppendLine($"t={Time.time - t0:F1} {Z()} hiz={arac.IleriHiz:F2}");
            if (!cekildi && Time.time - t0 > 3) { Cek("3_cekme_sinematik"); cekildi = true; }
            if (Time.time - t0 > 2.5f && Time.time - t0 < 3.1f)
            {
                sb.AppendLine($"  rb kin={rb.isKinematic} kisit={rb.constraints} kutle={rb.mass} hiz={rb.linearVelocity:F2} uyku={rb.IsSleeping()} cekme={camur.cekme:F2}");
                foreach (var w in arac.tekerler) { w.c.GetGroundHit(out var gh); sb.AppendLine($"  teker {w.c.name} fren={w.c.brakeTorque:F0} motor={w.c.motorTorque:F0} yer={w.c.isGrounded} kuvvet={gh.force:F0} ileriKayma={gh.forwardSlip:F2} yanKayma={gh.sidewaysSlip:F2} yaricap={w.c.radius:F2}"); }
                foreach (var c in arac.GetComponentsInChildren<Collider>()) { if (c is WheelCollider || !c.enabled || c.isTrigger) continue; var b = c.bounds; foreach (var o in Physics.OverlapBox(b.center, b.extents * .98f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) if (!o.transform.IsChildOf(arac.transform)) sb.AppendLine($"  temas {c.name} -> {o.name} ({o.GetType().Name})"); }
            }
            yield return new WaitForSeconds(.5f);
        }
        sb.AppendLine("bitti " + Z() + $" kurtuldu={camur.kurtuldu} sure={Time.time - t0:F1}");
        yield return new WaitForSeconds(2.5f); Cek("4_sonra"); yield return null;
        sb.AppendLine("gorev: " + kurtarma.Gorev);
        arac.testGaz = 1; yield return new WaitForSeconds(3); sb.AppendLine($"halat bagliyken surus hiz={arac.IleriHiz:F1} " + Z()); arac.testGaz = 0;
        ak.enabled = false; Bak(new Vector3(2.5f, 2f, 4f), new Vector3(0, 0, 9)); yield return new WaitForSeconds(.4f); Cek("4b_agac_halka"); yield return null; ak.enabled = true;
        { var ag = arac.transform.TransformPoint(kurtarma.BagliAgacYerel); var yon = (arac.transform.position - ag); yon.y = 0; yon.Normalize(); ak.enabled = false; cm.position = ag + yon * 1.7f + Vector3.up * 1.5f + Vector3.Cross(Vector3.up, yon) * .6f; cm.LookAt(ag + Vector3.up * .9f); yield return new WaitForSeconds(.4f); Cek("4c_agac_yakin"); yield return null; ak.enabled = true; }
        kurtarma.TestCoz(); yield return new WaitForSeconds(4); sb.AppendLine($"cozuldu asama={kurtarma.asama} kancaEvde={kurtarma.KancaEvde}");
        arac.testGaz = 1; yield return new WaitForSeconds(3); sb.AppendLine($"surus hiz={arac.IleriHiz:F1} " + Z()); arac.testGaz = 0;
        System.IO.File.WriteAllText(System.IO.Path.Combine(kok, "kurtar_test.txt"), sb.ToString()); Application.Quit();
    }

    // FPS profili: araç yolda, kabin görüşü, gece; her bileşen tek tek kapatılıp 6 sn ölçülür
    System.Collections.IEnumerator ProfilTesti()
    {
        var kok = System.IO.Path.GetDirectoryName(Application.dataPath); Application.runInBackground = true; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
        var sb = new System.Text.StringBuilder(); StartCoroutine(Bekci(200, () => { sb.AppendLine("ZAMAN ASIMI"); System.IO.File.WriteAllText(System.IO.Path.Combine(kok, "profil.txt"), sb.ToString()); }));
        yield return new WaitForSeconds(1.5f); if (ates) ates.Sondur();
        var ca = GameObject.Find("CamurAlani").transform; var rb = arac.GetComponent<Rigidbody>();
        Vector3 Zemin(Vector3 p) { foreach (var h in Physics.RaycastAll(p + Vector3.up * 30, Vector3.down, 80, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) if (!h.collider.transform.IsChildOf(arac.transform)) return h.point; return p; }
        var bas = Zemin(ca.TransformPoint(new Vector3(0, 0, -40))); var hr = Quaternion.LookRotation(ca.forward);
        rb.isKinematic = true; arac.transform.SetPositionAndRotation(bas + Vector3.up * .9f, hr); rb.position = bas + Vector3.up * .9f; rb.rotation = hr; Physics.SyncTransforms(); yield return new WaitForFixedUpdate(); rb.isKinematic = false;
        BinAninda(); arac.motorAcik = true; var ai = arac.GetComponent<AracIsik>(); if (ai) ai.far = AracIsik.Far.Kisa;
        if (hava) { hava.karanlik = 1; hava.yagmur = 1; }
        var ha = FindAnyObjectByType<HavaAkisi>(); if (ha) ha.enabled = false;
        yield return new WaitForSeconds(4);
        System.Collections.Generic.List<float> kare = new System.Collections.Generic.List<float>();
        System.Collections.IEnumerator Olc(string ad)
        {
            yield return new WaitForSeconds(1.5f); kare.Clear(); float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 5) { kare.Add(Time.unscaledDeltaTime); yield return null; }
            var s2 = kare.OrderBy(x => x).ToList(); sb.AppendLine($"{ad,-22} medyan={1 / s2[s2.Count / 2]:F1} ort={kare.Count / kare.Sum():F1}");
        }
        var araziler = FindObjectsByType<Terrain>(FindObjectsSortMode.None);
        var aynalar = arac.GetComponentsInChildren<Ayna>(true);
        var isiklar = arac.GetComponentsInChildren<Light>(true);
        var aracR = arac.GetComponentsInChildren<Renderer>(true).Where(x => x.enabled).ToArray();
        var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        ak.kabin = true; yield return Olc("TEMEL_kabin");
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-profil2") >= 0)
        {
            var gr2 = FindAnyObjectByType<GrafikAyar>(); yield return Olc("TEMEL_2");
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-profil3") >= 0)
            {
                var mats = new System.Collections.Generic.HashSet<Material>();
                foreach (var t in araziler) foreach (var tp in t.terrainData.treePrototypes) if (tp.prefab) foreach (var r in tp.prefab.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m && m.shader.name.Contains("SpeedTree")) mats.Add(m);
                var eski = mats.ToDictionary(m => m, m => m.shaderKeywords);
                foreach (var m in mats) { foreach (var kw in m.shaderKeywords.Where(x => x.StartsWith("_WINDQUALITY"))) m.DisableKeyword(kw); m.EnableKeyword("_WINDQUALITY_NONE"); }
                yield return Olc("ruzgar_yok(" + mats.Count + "mat)");
                foreach (var kv in eski) kv.Key.shaderKeywords = kv.Value; yield return Olc("ruzgar_geri");
                foreach (var t in araziler) t.treeDistance = 0; gr2.enabled = false; yield return Olc("agac_yok"); gr2.enabled = true; yield return Olc("agac_geri");
                sb.AppendLine("ornek keyword: " + string.Join(" ", eski.Values.FirstOrDefault() ?? new string[0]));
                System.IO.File.WriteAllText(System.IO.Path.Combine(kok, "profil.txt"), sb.ToString()); Application.Quit(); yield break;
            }
            foreach (var m in new[] { 90f, 70f }) { gr2.geceAgac = m; yield return Olc("agac_gece_" + m); } gr2.geceAgac = 120;
            var pe = araziler.Select(t => t.heightmapPixelError).ToArray(); foreach (var pv in new[] { 15f, 30f }) { foreach (var t in araziler) t.heightmapPixelError = pv; yield return Olc("pikselHata_" + pv); } for (int i = 0; i < araziler.Length; i++) araziler[i].heightmapPixelError = pe[i];
            var bm = araziler.Select(t => t.basemapDistance).ToArray(); foreach (var bv in new[] { 50f, 20f }) { foreach (var t in araziler) t.basemapDistance = bv; yield return Olc("basemap_" + bv); } for (int i = 0; i < araziler.Length; i++) araziler[i].basemapDistance = bm[i];
            foreach (var t in araziler) { t.basemapDistance = 30; t.heightmapPixelError = 15; } gr2.geceAgac = 90; yield return Olc("BIRLESIK_30_15_90");
            gr2.geceKesme = 100; yield return Olc("BIRLESIK+kesme100");
            sb.AppendLine("agacMes=" + araziler[0].treeDistance + " kesme=" + Camera.main.farClipPlane);
            System.IO.File.WriteAllText(System.IO.Path.Combine(kok, "profil.txt"), sb.ToString()); Application.Quit(); yield break;
        }
        ak.kabin = false; yield return Olc("TEMEL_dis"); ak.kabin = true;
        foreach (var a in aynalar) a.enabled = false; yield return Olc("ayna_yok"); foreach (var a in aynalar) a.enabled = true;
        if (ai) { ai.enabled = false; foreach (var l in isiklar) l.enabled = false; } yield return Olc("arac_isiklari_yok"); if (ai) ai.enabled = true;
        foreach (var x in aracR) x.enabled = false; yield return Olc("arac_modeli_yok"); foreach (var x in aracR) x.enabled = true;
        var dd = araziler.Select(t => t.detailObjectDistance).ToArray(); foreach (var t in araziler) t.detailObjectDistance = 0; yield return Olc("cimen_yok"); for (int i = 0; i < araziler.Length; i++) araziler[i].detailObjectDistance = dd[i];
        var gr = FindAnyObjectByType<GrafikAyar>(); if (gr) gr.enabled = false; var td = araziler.Select(t => t.treeDistance).ToArray(); foreach (var t in araziler) t.treeDistance = 0; yield return Olc("agac_yok"); for (int i = 0; i < araziler.Length; i++) araziler[i].treeDistance = td[i]; if (gr) gr.enabled = true;
        foreach (var t in araziler) t.drawHeightmap = false; yield return Olc("arazi_zemini_yok"); foreach (var t in araziler) t.drawHeightmap = true;
        if (hava && hava.yagmurPS) { hava.yagmurPS.gameObject.SetActive(false); yield return Olc("yagmur_yok"); hava.yagmurPS.gameObject.SetActive(true); }
        if (rp) { float sd = rp.shadowDistance; rp.shadowDistance = 0; yield return Olc("golge_yok"); rp.shadowDistance = sd; float rs = rp.renderScale; rp.renderScale = .5f; yield return Olc("cozunurluk_0.5"); rp.renderScale = rs; }
        var vol = FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None); foreach (var v in vol) v.enabled = false; yield return Olc("postfx_yok"); foreach (var v in vol) v.enabled = true;
        var dig = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(x => x.enabled && !x.transform.IsChildOf(arac.transform)).ToArray(); foreach (var x in dig) x.enabled = false; yield return Olc("sahne_nesneleri_yok"); foreach (var x in dig) x.enabled = true;
        ak.kabin = true; yield return Olc("TEMEL_tekrar");
        sb.AppendLine($"kalite={QualitySettings.names[QualitySettings.GetQualityLevel()]} olcek={rp?.renderScale} golge={rp?.shadowDistance} ekIsik={rp?.maxAdditionalLightsCount} isik(arac)={isiklar.Length} ayna={aynalar.Length} sahneMR={dig.Length} cozunurluk={Screen.width}x{Screen.height}");
        System.IO.File.WriteAllText(System.IO.Path.Combine(kok, "profil.txt"), sb.ToString()); Application.Quit();
    }

    System.Collections.IEnumerator Bekci(float sn, System.Action once) { yield return new WaitForSecondsRealtime(sn); once?.Invoke(); Application.Quit(); }

    void BinAninda()
    {
        aracta = true; oyuncu.SetActive(false); if (surucu) { surucu.SetActive(true); if (sa) sa.Oturt(); }
        aracKamera.gameObject.SetActive(true); if (ak) ak.sekans = false; arac.kontrolde = true;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    public float binmeSure = 2.2f, inmeSure = 2f;
    Vector3 A(Vector3 yerel) => arac.transform.TransformPoint(yerel);
    Vector3 Y(Vector3 dunya) => arac.transform.InverseTransformPoint(dunya);

    // Gözden binme: kamera oyuncunun gözünden kapıya, kapı açılır, koltuğa süzülür, kapı kapanır. Sürücü gövdesi bu sırada görünmez.
    System.Collections.IEnumerator Bin()
    {
        if (!sa || !ak) { BinAninda(); yield break; }
        gecis = true; aracta = true; if (fener && fener.acik) fener.Degistir();
        var oc = oyuncu.GetComponentInChildren<Camera>(); var cp = oc ? oc.transform.position : oyuncu.transform.position + Vector3.up * 1.6f; var cf = oc ? oc.transform.forward : oyuncu.transform.forward;
        oyuncu.SetActive(false); if (surucu) surucu.SetActive(false);
        aracKamera.gameObject.SetActive(true); ak.kabin = true;
        var kabin = ak.kabinNokta.localPosition;
        var nok = new[] { Y(cp), new Vector3(-1.75f, kabin.y + .15f, .15f), new Vector3(-1.2f, kabin.y + .05f, .2f), new Vector3(-.75f, kabin.y - .02f, .22f), kabin };
        var bak = new[] { Y(cp + cf * 3), new Vector3(-1.0f, .7f, .35f), new Vector3(-.3f, .9f, 1.2f), new Vector3(-.4f, 1f, 3f), kabin + new Vector3(0, -.3f, 3) };
        for (float t = 0; t < 1; t += Time.deltaTime / binmeSure)
        {
            sa.Kapi(Mathf.Clamp01(t / .3f) * (1 - Mathf.Clamp01((t - .78f) / .2f)));
            ak.YolAyarla(nok, bak, Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - .1f) / .72f)));
            yield return null;
        }
        sa.Kapi(0); ak.yol = false; ak.sekans = false;
        if (surucu) { surucu.SetActive(true); sa.Oturt(); }
        arac.kontrolde = true; gecis = false;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    System.Collections.IEnumerator In()
    {
        gecis = true; arac.kontrolde = false;
        Vector3 p; Quaternion r;
        if (sa && ak)
        {
            if (surucu) surucu.SetActive(false);
            var bas = Y(aracKamera.transform.position); var bb = Y(aracKamera.transform.position + aracKamera.transform.forward * 3);
            var cik = new Vector3(-1.95f, bas.y + .1f, .3f);
            var nok = new[] { bas, new Vector3(-.75f, bas.y, .22f), new Vector3(-1.25f, bas.y + .05f, .2f), cik };
            var bak = new[] { bb, new Vector3(-1.4f, .9f, .9f), new Vector3(-3f, 1f, .6f), new Vector3(-5f, 1f, -.2f) };
            for (float t = 0; t < 1; t += Time.deltaTime / inmeSure)
            {
                sa.Kapi(Mathf.Clamp01(t / .25f) * (1 - Mathf.Clamp01((t - .8f) / .2f)));
                ak.YolAyarla(nok, bak, Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - .12f) / .62f)));
                yield return null;
            }
            sa.Kapi(0); ak.yol = false;
            p = A(new Vector3(cik.x, 0, cik.z)); r = Quaternion.LookRotation(Vector3.ProjectOnPlane(A(new Vector3(-5, 0, -.2f)) - A(new Vector3(cik.x, 0, cik.z)), Vector3.up));
        }
        else { p = inmeNoktasi.position; r = Quaternion.LookRotation(-arac.transform.right); }
        aracta = false; if (surucu) surucu.SetActive(false); aracKamera.gameObject.SetActive(false); if (ak) ak.sekans = false;
        if (Physics.Raycast(p + Vector3.up * 2, Vector3.down, out var h, 6, ~0, QueryTriggerInteraction.Ignore) && !h.transform.IsChildOf(arac.transform)) p = h.point + Vector3.up * .05f;
        var cc = oyuncu.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
        oyuncu.transform.SetPositionAndRotation(p, r);
        if (cc) cc.enabled = true;
        oyuncu.SetActive(true); gecis = false;
    }
}
