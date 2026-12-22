using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// Çamurdan kurtulma (12-18):
// 1) Taş: fenerle çamur kenarındaki yassı taşları bul (ışık değince parlar), E ile al, arka tekerlerin önüne koy (2 taş).
// 2) Umut: araca binip gaz verince araç ~1 m kıpırdar, sonra taşlar çamura gömülür, yine saplanır.
// 3) Vinç: ön tampondaki kancayı sol tık basılı tutarak çek (bırakırsan vinç halatı geri sarar),
//    önde sağlam bir ağaca E ile bağla, araca bin, V ile vinci çalıştır; araç çamurdan çekilir.
public class Kurtarma : MonoBehaviour
{
    public enum Asama { Bekle, Taslar, TasDene, Vinc, Cekiliyor, Coz, Bitti }
    public Asama asama;
    public Transform tasKok;                       // sahnede CamurAlani/Taslar
    public int gerekenTas = 2;
    public float alMesafe = 1.9f, tekerMesafe = 1.6f, halatBoy = 25, agacMesafe = 2.0f, kancaMesafe = 1.7f;
    public Vector3 kancaYerel = new Vector3(0, .55f, 2.9f);   // ön tampon ortası (editörde modelden ölçülür)
    public Material halatMat, kancaMat;
    public AudioClip tasAlSes, tasKoySes, vincSes, sarmaSes, baglaSes;
    public float cekmeHiz = 1.1f;
    public string[] agacAd; public float[] agacR;   // ağaç türlerinin 0.9 m'deki gövde yarıçapı (editörde modelden ölçülür)

    OyunAkisi akis; AracKontrol arac; AracCamur camur; ElFeneri fener; Transform oyuncu, oyuncuKam; CharacterController cc;
    class Tas { public Transform t; public Light isaret; public bool kondu, gomuldu; public Vector3 olcek; }
    readonly List<Tas> taslar = new List<Tas>(); Tas eldeki; int konan; bool[] tekerDolu;
    enum Kanca { Aracta, Elde, Sariliyor, Agacta }
    Kanca kanca = Kanca.Aracta; Transform kancaT; LineRenderer halat; Vector3 kancaPoz; float halatGergin;
    class Agac { public Vector3 p; public float r; public Light isaret; public bool duzgun; }
    List<Agac> agaclar; Agac bagliAgac, onerilen;   // önerilen: ışıltıyla işaretlenen ağaç (en düz önde olan)
    AudioSource vincKaynak; bool sinematik;
    Transform kancaEv; Vector3 kancaEvPoz; Quaternion kancaEvRot;   // modelin kendi kırmızı çeki kancası ve yuvası
    LineRenderer halka; float halkaU; Rigidbody rb; float ipBoy;

    public bool TasElde => eldeki != null;
    public bool KancaElde => kanca == Kanca.Elde;

    void Start()
    {
        akis = GetComponent<OyunAkisi>(); arac = akis.arac; fener = GetComponent<ElFeneri>();
        oyuncu = akis.oyuncu.transform; cc = akis.oyuncu.GetComponent<CharacterController>();
        var oc = akis.oyuncu.GetComponentInChildren<Camera>(true); oyuncuKam = oc ? oc.transform : Camera.main.transform;
        if (!tasKok) { var g = GameObject.Find("CamurAlani"); if (g) tasKok = g.transform.Find("Taslar"); }
        if (tasKok) foreach (Transform c in tasKok) { var tas = new Tas { t = c, olcek = c.localScale }; tas.isaret = Isaret(c, Vector3.up * .3f, 1.4f); taslar.Add(tas); }
        // kanca: modelin sağ öndeki kırmızı çeki kancası (yoksa küçük kırmızı kutu)
        rb = arac.GetComponent<Rigidbody>();
        kancaT = arac.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "CekiKanca");
        if (kancaT) { kancaEv = kancaT.parent; kancaEvPoz = kancaT.localPosition; kancaEvRot = kancaT.localRotation; kancaYerel = arac.transform.InverseTransformPoint(kancaT.position); }
        else
        {
            kancaT = GameObject.CreatePrimitive(PrimitiveType.Cube).transform; Destroy(kancaT.GetComponent<Collider>()); kancaT.name = "VincKanca"; kancaT.localScale = new Vector3(.07f, .12f, .07f);
            if (kancaMat) kancaT.GetComponent<Renderer>().sharedMaterial = kancaMat;
        }
        var hk = new GameObject("VincHalka"); halka = hk.AddComponent<LineRenderer>(); halka.positionCount = 40; halka.widthMultiplier = .03f; if (halatMat) halka.sharedMaterial = halatMat; halka.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; halka.enabled = false;
        var hg = new GameObject("VincHalat"); halat = hg.AddComponent<LineRenderer>(); halat.positionCount = 24; halat.widthMultiplier = .034f; halat.numCapVertices = 2;
        if (halatMat) halat.sharedMaterial = halatMat; halat.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; halat.enabled = false;
        var vs = new GameObject("VincSes"); vs.transform.SetParent(arac.transform, false); vs.transform.localPosition = kancaYerel; vincKaynak = vs.AddComponent<AudioSource>(); vincKaynak.spatialBlend = 1; vincKaynak.minDistance = 2; vincKaynak.maxDistance = 30; vincKaynak.rolloffMode = AudioRolloffMode.Linear; vincKaynak.playOnAwake = false;
    }

    Light Isaret(Transform ust, Vector3 yerel, float menzil)
    {
        var g = new GameObject("Isaret"); g.transform.SetParent(ust, false); g.transform.localPosition = yerel;
        var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1, .78f, .42f); l.range = menzil; l.intensity = 0; l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel; l.enabled = false; return l;
    }
    Light IsaretDunya(Vector3 p, float menzil) { var g = new GameObject("AgacIsaret"); g.transform.position = p; var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1, .78f, .42f); l.range = menzil; l.intensity = 0; l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel; l.enabled = false; return l; }

    // fenerin ışık konisi bu noktaya değiyor mu
    bool Aydinlik(Vector3 p)
    {
        var l = fener ? fener.Isik : null; if (!l || !l.enabled) return false;
        var v = p - l.transform.position; return v.magnitude < 22 && Vector3.Angle(l.transform.forward, v) < l.spotAngle * .5f;
    }
    // fenerdeki gibi sarımsı, nefes alır gibi ışıltı; fener değince daha parlak
    static float Nefes => .5f + .5f * Mathf.Sin(Time.time * 2 * Mathf.PI / 2.2f);
    void Parilti(Light l, bool aktif, bool aydinlik, float taban, float tepe)
    {
        if (!l) return; float h = aktif ? Mathf.Lerp(taban, tepe, Nefes) * (aydinlik ? 1.6f : 1) : 0;
        l.intensity = Mathf.MoveTowards(l.intensity, h, Time.deltaTime * 4); l.enabled = l.intensity > .01f;
    }

    Vector3 KancaYuva => arac.transform.TransformPoint(kancaYerel);
    Vector3 El => oyuncuKam.TransformPoint(new Vector3(.22f, -.32f, .45f));

    void Update()
    {
        if (Ayarlar.Acik) return;
        if (!camur) camur = arac.GetComponent<AracCamur>();
        if (!fener) fener = GetComponent<ElFeneri>();
        if (!camur) return;
        if (asama == Asama.Bekle && camur.sapli) asama = Asama.Taslar;
        foreach (var t in taslar)
        {
            // ışık taşın dışında: yerde/tekerde üstte, elde göze doğru (içinde kalırsa yüzeyi aydınlatmaz)
            if (t.isaret) t.isaret.transform.position = t == eldeki ? t.t.position + (oyuncuKam.position - t.t.position).normalized * .28f : t.t.position + Vector3.up * .38f;
            if (t == eldeki || (t.kondu && !t.gomuldu))
            {
                // elde ve tekerde de seçilsin: sabit, hafif ışıltı (karanlıkta siyah taş kayboluyor)
                if (!t.isaret) continue; float h = t == eldeki ? .35f : .95f; t.isaret.range = t == eldeki ? .7f : 1.1f;
                t.isaret.intensity = Mathf.MoveTowards(t.isaret.intensity, h, Time.deltaTime * 4); t.isaret.enabled = true;
            }
            else Parilti(t.isaret, asama == Asama.Taslar && !t.kondu, Aydinlik(t.t.position), .35f, 1.5f);
        }
        if (asama == Asama.Vinc && agaclar == null) AgaclariBul();
        if (onerilen != null) Parilti(onerilen.isaret, asama == Asama.Vinc && kanca != Kanca.Agacta, Aydinlik(onerilen.p + Vector3.up), .7f, 2.4f);

        // taşları dene: ikisi yerinde, araçta, gaz
        if (asama == Asama.Taslar && konan >= gerekenTas && akis.Aracta && arac.motorAcik && Mathf.Abs(arac.GazGirdisi) > .3f) StartCoroutine(TasDene());
        // vinç: araçta, halat bağlı, V
        var k = Keyboard.current;
        if (asama == Asama.Vinc && kanca == Kanca.Agacta && akis.Aracta && k != null && k.vKey.wasPressedThisFrame) StartCoroutine(Cek());
        KancaGuncelle();
    }

    // çözülmemiş halat aracı ağaca bağlı tutar
    void FixedUpdate()
    {
        if (asama != Asama.Coz || kanca != Kanca.Agacta || !rb) return;
        var d = Duz(kancaPoz - KancaYuva); float L = d.magnitude; if (L <= ipBoy) return;
        var yon = d / L; float uzak = -Vector3.Dot(rb.linearVelocity, yon);
        if (uzak > 0) rb.AddForce(yon * uzak, ForceMode.VelocityChange);
        rb.AddForce(yon * (L - ipBoy) * 20, ForceMode.Acceleration);
    }

    // taş sol elde, fenerin aynası: görüşün sol alt köşesi
    public Vector3 tasElKonum = new Vector3(-.27f, -.3f, .75f); public float tasElOlcek = .6f;
    void LateUpdate() { if (eldeki != null) { eldeki.t.position = oyuncuKam.TransformPoint(tasElKonum); eldeki.t.rotation = oyuncuKam.rotation * Quaternion.Euler(-15, 25, 8); } HalatCiz(); }

    // araç dışındayken etkileşim; true dönerse OyunAkisi kendi ipucunu/binmeyi atlar
    public bool Etkilesim(bool e, out string ipucu)
    {
        ipucu = null; if (!camur || asama == Asama.Bitti || asama == Asama.Bekle) return false;
        var op = oyuncu.position; var ms = Mouse.current; bool solBasili = ms != null && ms.leftButton.isPressed;
        if (asama == Asama.Taslar)
        {
            if (eldeki != null)
            {
                int w = EnYakinArkaTeker(op, out var yer, out var yon);
                if (w >= 0) { ipucu = "<b>E</b>  Taşı tekerin önüne koy"; if (e) TasKoy(w, yer, yon); }
                else ipucu = "Taşı arka tekerin önüne götür";
                return true;
            }
            var en = taslar.Where(t => !t.kondu && !t.gomuldu).OrderBy(t => Vector3.Distance(t.t.position, op)).FirstOrDefault();
            if (en != null && Vector3.Distance(Duz(en.t.position), Duz(op)) < alMesafe) { ipucu = "<b>E</b>  Taşı al"; if (e) TasAl(en); return true; }
            return false;
        }
        if (asama == Asama.Vinc)
        {
            if (kanca == Kanca.Elde)
            {
                if (!solBasili) { kanca = Kanca.Sariliyor; Oynat(sarmaSes, .8f); return false; }
                var a = agaclar.OrderBy(x => Vector3.Distance(Duz(x.p), Duz(op))).FirstOrDefault();
                float uz = Vector3.Distance(Duz(KancaYuva), Duz(op));
                if (a != null && Vector3.Distance(Duz(a.p), Duz(op)) < agacMesafe + a.r) { ipucu = "<b>E</b>  Halatı ağaca bağla"; if (e) Bagla(a); }
                else ipucu = uz > halatBoy - 1 ? "<color=#ff9a7a>Halat yetmiyor</color>" : "Önde sağlam bir ağaç bul  <size=80%>(sol tık basılı)</size>";
                return true;
            }
            if (kanca == Kanca.Aracta && Vector3.Distance(Duz(KancaYuva), Duz(op)) < kancaMesafe)
            {
                ipucu = "<b>Sol tık</b> basılı tut  Vinç halatını çek";
                if (solBasili) { kanca = Kanca.Elde; Oynat(sarmaSes, .5f); }
                return true;
            }
        }
        if (asama == Asama.Coz && kanca == Kanca.Agacta && bagliAgac != null && Vector3.Distance(Duz(bagliAgac.p), Duz(op)) < agacMesafe + bagliAgac.r + .4f)
        {
            ipucu = "<b>E</b>  Halatı ağaçtan çöz";
            if (e) Coz();
            return true;
        }
        return false;
    }
    void Coz()
    {
        kanca = Kanca.Sariliyor; halkaU = 0; halka.enabled = false; halatGergin = 0; Oynat(sarmaSes, .8f, null, true);
        asama = Asama.Bitti; foreach (var x in agaclar) if (x.isaret) Destroy(x.isaret.gameObject);
    }
    public string AracIpucu => asama == Asama.Vinc && kanca == Kanca.Agacta ? "<b>V</b>  Vinci çalıştır" : asama == Asama.Taslar && konan >= gerekenTas ? "<b>W</b>  Yavaşça gaz ver" : asama == Asama.Coz ? "<b>F</b>  Araçtan in" : null;

    // görev = karakterin iç sesi
    public string Gorev
    {
        get
        {
            switch (asama)
            {
                case Asama.Taslar: return konan == 0 && eldeki == null ? "Lanet olsun, saplandım... Arka tekerlerin önüne taş koyarsam belki tutunur." : null;
                case Asama.Vinc: return kanca == Kanca.Aracta ? "Taşlar da gömüldü... Önde vinç var, halatı sağlam bir ağaca bağlayabilirim." : null;
                case Asama.Coz: return "Çıktım! Halatı ağaçtan çözmeliyim.";
            }
            return null;
        }
    }

    // sol üstteki kısa ana görev
    public string Hedef
    {
        get
        {
            switch (asama)
            {
                case Asama.Taslar: return konan >= gerekenTas ? "Araca bin ve yavaşça gaz ver" : $"Arka tekerlerin önüne taş koy ({konan}/{gerekenTas})";
                case Asama.TasDene: return "Gaz ver";
                case Asama.Vinc: return kanca == Kanca.Agacta ? "Araca bin, vinci çalıştır (V)" : "Vinç halatını öndeki ağaca bağla";
                case Asama.Cekiliyor: return "Vinç çekiyor";
                case Asama.Coz: return "Araçtan in, halatı ağaçtan çöz";
            }
            return null;
        }
    }

    static Vector3 Duz(Vector3 v) => new Vector3(v.x, 0, v.z);

    int EnYakinArkaTeker(Vector3 op, out Vector3 yer, out Quaternion yon)
    {
        yer = default; yon = Quaternion.identity; int en = -1; float enD = tekerMesafe;
        if (tekerDolu == null) tekerDolu = new bool[arac.tekerler.Length];
        for (int i = 0; i < arac.tekerler.Length; i++)
        {
            var t = arac.tekerler[i]; if (t.on || tekerDolu[i]) continue;
            t.c.GetWorldPose(out var p, out _); float d = Vector3.Distance(Duz(p), Duz(op));
            if (d < enD) { enD = d; en = i; yer = TasYeri(t, p); yon = arac.transform.rotation; }
        }
        return en;
    }
    // tekerin önü, çamur yüzeyinde (gömülü tekerin altına değil)
    Vector3 TasYeri(AracKontrol.Teker t, Vector3 merkez)
    {
        // tekerin etrafındaki çamur tümseğinin hemen önü (içinde kalırsa görünmüyor), tekere dayalı
        var y = merkez + arac.transform.forward * .64f;
        var ter = Terrain.activeTerrains.FirstOrDefault(x => { var tp = x.transform.position; var s = x.terrainData.size; return y.x >= tp.x && y.x <= tp.x + s.x && y.z >= tp.z && y.z <= tp.z + s.z; });
        if (ter) y.y = ter.SampleHeight(y) + ter.transform.position.y + .02f; return y;
    }
    void TasAl(Tas t) { eldeki = t; t.t.localScale = t.olcek * tasElOlcek; foreach (var c in t.t.GetComponentsInChildren<Collider>()) c.enabled = false; Oynat(tasAlSes, .7f, t.t.position); }
    void TasKoy(int w, Vector3 yer, Quaternion yon)
    {
        var t = eldeki; eldeki = null; t.kondu = true; t.t.localScale = t.olcek; foreach (var c in t.t.GetComponentsInChildren<Collider>()) c.enabled = false; tekerDolu[w] = true; konan++;
        t.t.SetPositionAndRotation(yer, yon * Quaternion.Euler(-14, Random.Range(-20f, 20f), 0)); t.t.SetParent(arac.transform, true);
        Oynat(tasKoySes, 1, yer);
    }

    IEnumerator TasDene()
    {
        asama = Asama.TasDene; camur.itmeYon = arac.GazGirdisi >= 0 ? 1 : -1; camur.itme = 1;
        yield return new WaitForSeconds(1.3f);
        camur.itme = 0;
        // taşlar çamura gömülür
        var gom = taslar.Where(t => t.kondu).ToList(); var bas = gom.Select(t => t.t.localPosition).ToList();
        for (float u = 0; u < 1; u += Time.deltaTime / 2.2f)
        {
            for (int i = 0; i < gom.Count; i++) gom[i].t.localPosition = bas[i] - arac.transform.InverseTransformVector(Vector3.up) * .35f * Mathf.SmoothStep(0, 1, u);
            yield return null;
        }
        foreach (var t in gom) { t.gomuldu = true; t.t.gameObject.SetActive(false); }
        asama = Asama.Vinc;
    }

    void AgaclariBul()
    {
        agaclar = new List<Agac>(); var yuva = KancaYuva; var ileri = Duz(arac.transform.forward).normalized;
        foreach (var t in Terrain.activeTerrains)
        {
            var td = t.terrainData; var tp = t.transform.position;
            foreach (var ti in td.treeInstances)
            {
                var w = Vector3.Scale(ti.position, td.size) + tp; var v = Duz(w - yuva); float d = v.magnitude;
                if (d < 5 || d > halatBoy - 1.5f || Vector3.Angle(v, ileri) > 60) continue;
                var ad = td.treePrototypes[ti.prototypeIndex].prefab ? td.treePrototypes[ti.prototypeIndex].prefab.name : "";
                int ai = agacAd == null ? -1 : System.Array.IndexOf(agacAd, ad);
                float r = (ai >= 0 ? agacR[ai] : .34f) * ti.widthScale;
                agaclar.Add(new Agac { p = w, r = r, duzgun = ad == "Pine_A" || ad == "Pine_B" || ad == "Conifer" });
            }
        }
        // önerilen ağaç: 7-18 m arası, aracın burnuna en dik bakan
        onerilen = agaclar.Where(a => { float d = Duz(a.p - yuva).magnitude; return a.duzgun && d > 7 && d < 18; }).OrderBy(a => Vector3.Angle(Duz(a.p - yuva), ileri)).FirstOrDefault() ?? agaclar.OrderBy(a => Vector3.Angle(Duz(a.p - yuva), ileri)).FirstOrDefault();
        if (onerilen != null) { var v = Duz(onerilen.p - yuva).normalized; onerilen.isaret = IsaretDunya(onerilen.p + Vector3.up * 1.1f - v * (onerilen.r + .3f), 2.6f); }
    }
    void Bagla(Agac a)
    {
        bagliAgac = a; kanca = Kanca.Agacta; var v = Duz(KancaYuva - a.p).normalized; kancaPoz = a.p + Vector3.up * .9f + v * (a.r + .03f); Klik(kancaPoz); if (baglaSes) Oynat(baglaSes, 1, kancaPoz);
        halkaU = 0; halka.enabled = true;
        foreach (var x in agaclar) if (x.isaret) x.isaret.enabled = false;
    }

    void KancaGuncelle()
    {
        var yuva = KancaYuva;
        switch (kanca)
        {
            case Kanca.Aracta: kancaPoz = yuva; break;
            case Kanca.Agacta: if (halkaU < 1) halkaU = Mathf.Min(1, halkaU + Time.deltaTime / .9f); break;
            case Kanca.Elde:
                kancaPoz = El;
                // halat boyunu aşma: oyuncu geri çekilir
                var v = Duz(oyuncu.position - yuva); float d = v.magnitude;
                if (d > halatBoy && cc && cc.enabled) cc.Move(-v.normalized * (d - halatBoy));
                if (akis.Aracta || asama != Asama.Vinc) kanca = Kanca.Sariliyor;
                break;
            case Kanca.Sariliyor:
                kancaPoz = Vector3.MoveTowards(kancaPoz, yuva, Time.deltaTime * 7) + Vector3.down * Time.deltaTime * .3f;
                if (Vector3.Distance(kancaPoz, yuva) < .1f) { kanca = Kanca.Aracta; if (vincKaynak.clip == sarmaSes) vincKaynak.Stop(); }
                break;
        }
        if (kanca == Kanca.Aracta && kancaEv)
        {
            if (kancaT.parent != kancaEv) { kancaT.SetParent(kancaEv, false); kancaT.localPosition = kancaEvPoz; kancaT.localRotation = kancaEvRot; }
        }
        else
        {
            if (kancaEv && kancaT.parent) kancaT.SetParent(null, true);
            kancaT.position = kancaPoz;
            var yon = kanca == Kanca.Agacta && bagliAgac != null ? Duz(bagliAgac.p - kancaPoz) : Duz(kancaPoz - yuva);
            kancaT.rotation = Quaternion.LookRotation(yon.sqrMagnitude > .001f ? yon.normalized : arac.transform.forward) * Quaternion.Euler(0, 0, 90);
        }
    }

    Terrain zTer;
    float ZeminY(Vector3 p)
    {
        if (!zTer || !IcInde(zTer, p)) { zTer = null; foreach (var t in Terrain.activeTerrains) if (IcInde(t, p)) { zTer = t; break; } }
        return zTer ? zTer.SampleHeight(p) + zTer.transform.position.y : -9999;
    }
    static bool IcInde(Terrain t, Vector3 p) { var tp = t.transform.position; var s = t.terrainData.size; return p.x >= tp.x && p.x <= tp.x + s.x && p.z >= tp.z && p.z <= tp.z + s.z; }
    void HalatCiz()
    {
        if (halka.enabled && bagliAgac != null)
        {
            // ağaca dolanan halat: gövdenin etrafında bir tur, hafif sarmal
            var c = bagliAgac.p + Vector3.up * .9f; var bas = Duz(kancaPoz - c).normalized; float r = bagliAgac.r + .015f; int n = halka.positionCount;
            float u = Mathf.SmoothStep(0, 1, halkaU);
            for (int i = 0; i < n; i++) { float t = i / (n - 1f) * u; var q = Quaternion.AngleAxis(t * 380, Vector3.up); halka.SetPosition(i, c + q * bas * r - Vector3.up * .06f * t); }
        }
        var a = KancaYuva; var b = kancaPoz; float L = Vector3.Distance(a, b);
        halat.enabled = L > .15f;
        if (!halat.enabled) return;
        float sark = Mathf.Lerp(Mathf.Min(.07f * L, 1.2f), .01f * L, halatGergin);
        for (int i = 0; i < halat.positionCount; i++)
        {
            float t = i / (halat.positionCount - 1f); var p = Vector3.Lerp(a, b, t) - Vector3.up * sark * 4 * t * (1 - t);
            p.y = Mathf.Max(p.y, ZeminY(p) + .03f);   // halat yere gömülmesin, üstünde yatsın
            halat.SetPosition(i, p);
        }
    }

    IEnumerator Cek()
    {
        asama = Asama.Cekiliyor; Oynat(vincSes, 1, KancaYuva, true);
        StartCoroutine(CekmeSinematik());
        for (float t = 0; t < 1; t += Time.deltaTime / .8f) { halatGergin = t; yield return null; }
        halatGergin = 1; float bas = Time.time;
        while (camur.CamurIcinde(arac.transform.position, -.3f) && Time.time - bas < 25)
        {
            camur.cekme = 1 + Mathf.Clamp01(arac.GazGirdisi) * .5f; camur.cekmeNokta = KancaYuva; camur.cekmeHedef = kancaPoz; camur.cekmeHiz = cekmeHiz;
            if (Vector3.Distance(Duz(KancaYuva), Duz(kancaPoz)) < 3) break;
            yield return null;
        }
        camur.cekme = 0; camur.Kurtul();
        vincKaynak.Stop(); halatGergin = .3f;
        ipBoy = Vector3.Distance(Duz(KancaYuva), Duz(kancaPoz)) + 1.5f;   // halat ağaçta kalır: araç bu boydan uzağa gidemez
        asama = Asama.Coz;
    }

    IEnumerator CekmeSinematik()
    {
        var kam = akis.aracKamera ? akis.aracKamera.GetComponent<AracKamera>() : null; if (!kam || !kam.isActiveAndEnabled) yield break;
        sinematik = true; var cm = kam.transform; kam.enabled = false; var eP = cm.position; var eR = cm.rotation;
        float yan = bagliAgac != null && arac.transform.InverseTransformPoint(bagliAgac.p).x > 0 ? -1 : 1;   // ağacın ters yanından bak
        float bas = Time.time;
        while (asama == Asama.Cekiliyor && Time.time - bas < 14 || Time.time - bas < 2)
        {
            float u = Mathf.Clamp01((Time.time - bas) / 8);
            var p = arac.transform.TransformPoint(new Vector3(yan * Mathf.Lerp(5.5f, 4.2f, u), Mathf.Lerp(1.0f, 1.6f, u), Mathf.Lerp(5.5f, 3.5f, u)));
            var h = Vector3.Lerp(arac.transform.TransformPoint(new Vector3(0, .6f, 1.2f)), kancaPoz, .25f);
            cm.position = Vector3.Lerp(cm.position, p, Time.time - bas < .05f ? 1 : 1 - Mathf.Exp(-4 * Time.deltaTime));
            cm.rotation = Quaternion.Slerp(cm.rotation, Quaternion.LookRotation(h - cm.position), 1 - Mathf.Exp(-5 * Time.deltaTime));
            yield return null;
        }
        yield return new WaitForSeconds(1.2f);
        cm.SetPositionAndRotation(eP, eR); kam.enabled = true; sinematik = false;
    }
    public bool SinematikteMi => sinematik;

    // halat bağlanınca kancanın kendi halatına oturma sesi: metal klik (fenerin klik sesi pesleştirilmiş)
    void Klik(Vector3 p)
    {
        var c = akis.fenerKlik; if (!c) return;
        var g = new GameObject("Klik"); g.transform.position = p; var a = g.AddComponent<AudioSource>(); a.clip = c; a.pitch = .62f; a.volume = 1; a.spatialBlend = 1; a.minDistance = 1.5f; a.maxDistance = 20; a.rolloffMode = AudioRolloffMode.Linear; a.Play();
        Destroy(g, c.length / a.pitch + .2f);
    }
    void Oynat(AudioClip c, float v, Vector3? p = null, bool dongu = false)
    {
        if (!c) return;
        if (dongu || c == sarmaSes) { vincKaynak.clip = c; vincKaynak.loop = dongu; vincKaynak.volume = v; vincKaynak.Play(); return; }
        AudioSource.PlayClipAtPoint(c, p ?? oyuncu.position, v);
    }

    // otomatik deneme için kısa yollar
    public void TestTaslariKoy()
    {
        if (asama == Asama.Bekle) asama = Asama.Taslar;
        tekerDolu = new bool[arac.tekerler.Length]; int n = 0;
        for (int i = 0; i < arac.tekerler.Length && n < gerekenTas; i++)
        {
            var w = arac.tekerler[i]; if (w.on) continue; var tas = taslar.FirstOrDefault(t => !t.kondu); if (tas == null) break;
            w.c.GetWorldPose(out var p, out _); eldeki = tas; TasKoy(i, TasYeri(w, p), arac.transform.rotation); n++;
        }
    }
    public bool TestBagla() { if (agaclar == null) AgaclariBul(); var a = onerilen; if (a == null) return false; Bagla(a); return true; }
    public void TestCek() { StartCoroutine(Cek()); }
    public void TestCoz() { if (asama == Asama.Coz) Coz(); }
    public Vector3 TasPoz(int i) => taslar[i].t.position;
    public bool KancaEvde => kanca == Kanca.Aracta;
    public Transform OyuncuKam => oyuncuKam;
    public string TasDurum(Camera c)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var t in taslar) { var r = t.t.GetComponentInChildren<Renderer>(true); sb.Append($"[{t.t.name} poz={t.t.position:F2} sinirMerkez={(r ? r.bounds.center.ToString("F2") : "-")} ekran={(c && r ? c.WorldToViewportPoint(r.bounds.center).ToString("F2") : "-")} kamUzak={(c ? Vector3.Distance(c.transform.position, t.t.position) : -1):F2} aktif={t.t.gameObject.activeInHierarchy} r={(r ? r.enabled + "/" + r.isVisible + "/" + r.bounds.size.ToString("F2") + "/" + (r.sharedMaterial ? r.sharedMaterial.shader.name : "-") : "yok")} kondu={t.kondu} elde={t == eldeki}] "); }
        return sb.ToString();
    }
    public int AgacSayisi => agaclar == null ? -1 : agaclar.Count;
    public Vector3 BagliAgacYerel => bagliAgac == null ? Vector3.zero : arac.transform.InverseTransformPoint(bagliAgac.p);
}
