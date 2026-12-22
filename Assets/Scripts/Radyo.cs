using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

// Araç radyosu: R aç/kapa, T istasyon. İstasyonlar "canlı": şarkı zamanı oyun saatine bağlı akar.
// Kabin kamerasında net, dış kamerada/dışarıda kapalı kabinden boğuk ve kısık.
public class Radyo : MonoBehaviour
{
    [System.Serializable] public class Istasyon { public string frekans, ad; public AudioClip sarki; }
    public Istasyon[] istasyonlar;
    [Range(0, 1)] public float kabinSes = .3f, disSes = .18f;
    // konsol ekranı, araç yerel uzayında (dörtlü düğmesinin altındaki büyük ekran)
    public Vector3 ekranMerkez = new Vector3(.003f, .782f, .851f), ekranNormal = new Vector3(0, .27f, -.96f);
    public Vector2 ekranBoyut = new Vector2(.168f, .094f);

    public bool Acik { get; private set; }
    public string IstasyonAd => istasyonlar != null && istasyonlar.Length > 0 ? istasyonlar[secili].frekans : "-";
    AracKontrol arac; AracKamera ak; SurucuAnim sa;
    AudioSource kaynak, cizirti; AudioLowPassFilter filtre;
    GameObject ekran; Material ekranMat; TextMeshPro yazi; Light ekranIsik;
    int secili; float parlak, gecis; float[] kayma;

    void Start()
    {
        arac = GetComponent<AracKontrol>(); ak = FindAnyObjectByType<AracKamera>(FindObjectsInactive.Include); sa = FindAnyObjectByType<SurucuAnim>(FindObjectsInactive.Include);
        var g = new GameObject("RadyoSes"); g.transform.SetParent(transform, false); g.transform.localPosition = ekranMerkez;
        kaynak = g.AddComponent<AudioSource>(); kaynak.playOnAwake = false; kaynak.loop = true; kaynak.rolloffMode = AudioRolloffMode.Linear; kaynak.minDistance = 2; kaynak.maxDistance = 24; kaynak.dopplerLevel = 0; kaynak.ignoreListenerVolume = true;
        filtre = g.AddComponent<AudioLowPassFilter>();
        cizirti = g.AddComponent<AudioSource>(); cizirti.playOnAwake = false; cizirti.clip = CizirtiUret(); cizirti.rolloffMode = AudioRolloffMode.Linear; cizirti.minDistance = 2; cizirti.maxDistance = 24; cizirti.dopplerLevel = 0; cizirti.ignoreListenerVolume = true;
        // her istasyon farklı yerinden akıyor
        kayma = new float[istasyonlar.Length]; for (int i = 0; i < kayma.Length; i++) kayma[i] = Random.Range(0f, 300f);
        EkranKur();
    }

    void EkranKur()
    {
        var n = ekranNormal.normalized; var yukari = Vector3.ProjectOnPlane(Vector3.up, n).normalized;
        ekran = GameObject.CreatePrimitive(PrimitiveType.Quad); ekran.name = "RadyoEkran"; Destroy(ekran.GetComponent<Collider>());
        ekran.transform.SetParent(transform, false); ekran.transform.localPosition = ekranMerkez + n * .004f;
        ekran.transform.localRotation = Quaternion.LookRotation(-n, yukari); ekran.transform.localScale = new Vector3(ekranBoyut.x, ekranBoyut.y, 1);
        ekranMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); ekranMat.mainTexture = ZeminUret(); ekran.GetComponent<Renderer>().sharedMaterial = ekranMat;
        ekran.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var yg = new GameObject("RadyoYazi"); yg.transform.SetParent(ekran.transform, false); yg.transform.localPosition = new Vector3(0, 0, -.01f);
        yg.transform.localScale = new Vector3(1 / ekranBoyut.x, 1 / ekranBoyut.y, 1) * .01f;
        yazi = yg.AddComponent<TextMeshPro>(); yazi.rectTransform.sizeDelta = new Vector2(ekranBoyut.x * 92, ekranBoyut.y * 88);
        yazi.alignment = TextAlignmentOptions.Center; yazi.enableAutoSizing = true; yazi.fontSizeMin = 1; yazi.fontSizeMax = 40; yazi.color = new Color(.75f, .93f, 1f);
        yazi.enableWordWrapping = false;

        var lg = new GameObject("RadyoIsik"); lg.transform.SetParent(transform, false); lg.transform.localPosition = ekranMerkez + n * .12f;
        ekranIsik = lg.AddComponent<Light>(); ekranIsik.type = LightType.Point; ekranIsik.range = .75f; ekranIsik.color = new Color(.45f, .7f, 1f); ekranIsik.shadows = LightShadows.None; ekranIsik.intensity = 0;
        ekran.SetActive(false);
    }

    // koyu lacivertten üstte hafif açılan, kenarı ince çerçeveli ekran zemini
    Texture2D ZeminUret()
    {
        int w = 128, h = 72; var t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            float v = (float)y / h; var c = Color.Lerp(new Color(.02f, .05f, .12f), new Color(.06f, .16f, .32f), v * v);
            if (x < 2 || y < 2 || x >= w - 2 || y >= h - 2) c = new Color(.12f, .3f, .5f);
            t.SetPixel(x, y, c);
        }
        t.Apply(); return t;
    }

    // istasyon arası kısa parazit
    AudioClip CizirtiUret()
    {
        int sr = 44100, n = (int)(sr * .38f); var d = new float[n]; float lp = 0;
        for (int i = 0; i < n; i++) { float r = Random.value * 2 - 1; lp += (r - lp) * .35f; float zarf = Mathf.Sin(Mathf.PI * i / n); d[i] = lp * .55f * zarf; }
        var c = AudioClip.Create("Cizirti", n, 1, sr, false); c.SetData(d, 0); return c;
    }

    void Update()
    {
        var k = Keyboard.current;
        if (arac && arac.kontrolde && k != null && !Ayarlar.Acik)
        {
            if (k.rKey.wasPressedThisFrame) { Acik = !Acik; if (Acik) Cal(true); else kaynak.Stop(); }
            if (Acik && k.tKey.wasPressedThisFrame) { secili = (secili + 1) % istasyonlar.Length; Cal(true); }
            // fare tekerleği: radyo sesi (10 kademe)
            var fare = Mouse.current; float tk = fare != null ? fare.scroll.ReadValue().y : 0;
            if (Acik && Mathf.Abs(tk) > .01f) { kademe = Mathf.Clamp(kademe + (tk > 0 ? 1 : -1), 0, 10); sesGoster = Time.time; }
        }
        float dt = Time.deltaTime;
        bool kabinde = ak && ak.isActiveAndEnabled && ak.kabin && !ak.sekans;
        bool kapiAcik = sa && !sa.KapiKapali;
        float hedef = Acik && !sus ? (kabinde ? kabinSes : disSes) * kademe / 7f * Ayarlar.MuzikKat : 0;
        gecis = Mathf.MoveTowards(gecis, 1, dt * 2.5f);
        kaynak.volume = Mathf.Lerp(kaynak.volume, hedef * gecis, dt * 6);
        kaynak.spatialBlend = cizirti.spatialBlend = kabinde ? .3f : 1;
        // kabinde araç hoparlörü (tepe hafif kesik), dışarıda kapalı kabinden boğuk
        filtre.cutoffFrequency = Mathf.Lerp(filtre.cutoffFrequency, kabinde ? 9000 : kapiAcik ? 2600 : 620, dt * 5);

        parlak = Mathf.MoveTowards(parlak, Acik ? 1 : 0, dt * 3);
        ekran.SetActive(parlak > .01f);
        if (ekran.activeSelf)
        {
            float k2 = Mathf.Lerp(.15f, 1.6f, parlak); ekranMat.color = new Color(k2, k2, k2);
            ekranIsik.intensity = .35f * parlak;
            var ist = istasyonlar[secili]; float s = kaynak.isPlaying ? kaynak.time : 0;
            yazi.text = $"<size=55%><color=#7fb6e0>FM</color></size>  <b>{ist.frekans}</b>\n<size=62%>{ist.ad}</size>\n<size=42%><color=#7fb6e0>{(Time.time - sesGoster < 2 ? "SES  " + kademe + "/10" : $"{(int)(s / 60):00}:{(int)(s % 60):00}")}   ·   {secili + 1}/{istasyonlar.Length}</color></size>";
            yazi.alpha = parlak;
        }
        else ekranIsik.intensity = 0;
    }

    bool sus; int kademe = 7; float sesGoster = -99;
    public int Kademe => kademe;
    public float SarkiZamani => kaynak && kaynak.isPlaying ? kaynak.time : 0;
    public void Sustur() { sus = true; }   // ekran yanık kalır, ses bitiş müziğine devredilir
    // belli istasyonu açıp şarkıyı baştan çalar (asfalta çıkınca)
    public void IstasyonAc(string adBas)
    {
        int i = System.Array.FindIndex(istasyonlar, x => x.ad.StartsWith(adBas)); if (i < 0) return;
        secili = i; Acik = true; var c = istasyonlar[i].sarki; if (!c) return;
        kaynak.clip = c; kaynak.time = 0; kaynak.Play(); cizirti.volume = .5f * Ayarlar.MuzikKat; cizirti.Play(); gecis = .3f;
    }
    public void Kapat() { Acik = false; if (kaynak) kaynak.Stop(); }
    public void TestAc() { Acik = true; Cal(true); }
    public void TestSonraki() { secili = (secili + 1) % istasyonlar.Length; Cal(true); }
    public string Durum => $"acik={Acik} ist={IstasyonAd} clip={(kaynak.clip ? kaynak.clip.name : "-")} calan={kaynak.isPlaying} t={kaynak.time:F1} ses={kaynak.volume:F2} blend={kaynak.spatialBlend} kesim={filtre.cutoffFrequency:F0} ekran={ekran.activeSelf}";
    void Cal(bool parazit)
    {
        var c = istasyonlar[secili].sarki; if (!c) return;
        kaynak.clip = c; kaynak.time = (Time.time + kayma[secili]) % c.length; kaynak.Play();
        if (parazit) { cizirti.volume = Acik ? .5f * Ayarlar.MuzikKat : 0; cizirti.Play(); gecis = 0; kaynak.volume = 0; }
    }
}
