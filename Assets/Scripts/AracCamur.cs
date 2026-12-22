using UnityEngine;

// Çamura saplanma (12-17): araç çamurun ortasına girince hızı ne olursa olsun ağır ağır durur,
// arka tekerler derin (~22 cm), ön tekerler sığ (~8 cm) gömülür; gaz verince tekerler boşa döner.
// Kurtul() çağrılana kadar (taş / vinç adımı) araç çıkamaz.
[DefaultExecutionOrder(50)]   // AracKontrol frenlerinden sonra çalışsın (vinç çekerken fren bırakılır)
[RequireComponent(typeof(AracKontrol))]
public class AracCamur : MonoBehaviour
{
    public Transform camurAlani;                  // sahnedeki "CamurAlani" (yolun yönüne bakar)
    public float yariUzunluk = 8f, yariGenislik = 4.5f;   // saplanma bölgesi (çamur ±10 x ±5 m)
    public float durmaNoktasi = .5f;              // araç her hızda çamurun ortasında (yerel z) durur
    public float arkaGomme = .22f, onGomme = .08f, batmaSuresi = 1.6f;
    public bool sapli, kurtuldu;
    [Range(0, 1)] public float batma;             // 0..1 gömülme ilerlemesi
    public Material camurMat;                     // tekerlek çevresindeki çamur tümseği
    public Material sicramaMat;                   // URP Particles/Lit (proje dosyası: derlemede shader dışarıda kalmasın)
    public float azamiDevir = 260;                // boşa dönerken teker devri sınırı (rpm)
    Transform[] tumsek; ParticleSystem[] sicrama, topak; float[] tekerGen;
    public float Patinaj { get; private set; }    // 0..1: saplıyken gaz verilme şiddeti (kamera sarsıntısı, stop lambası)
    public bool sinematikGoster = true; public float sinematikSure = 4f;
    bool sinematikOldu; float patinajSure;
    // Kurtarma: taşla kısa itme (umut) ve vinçle çekme
    [HideInInspector] public float itme, itmeYon = 1, cekme, cekmeHiz = 1.1f;
    [HideInInspector] public Vector3 cekmeNokta, cekmeHedef;

    AracKontrol ak; Rigidbody rb;
    float[] ilkYaricap; WheelFrictionCurve[] ilkIleri, ilkYan; float ilkSonum;

    void Start()
    {
        ak = GetComponent<AracKontrol>(); rb = GetComponent<Rigidbody>();
        if (!camurAlani) { var g = GameObject.Find("CamurAlani"); if (g) camurAlani = g.transform; }
        int n = ak.tekerler.Length; ilkYaricap = new float[n]; ilkIleri = new WheelFrictionCurve[n]; ilkYan = new WheelFrictionCurve[n];
        for (int i = 0; i < n; i++) { var c = ak.tekerler[i].c; ilkYaricap[i] = c.radius; ilkIleri[i] = c.forwardFriction; ilkYan[i] = c.sidewaysFriction; }
        ilkSonum = rb.linearDamping;
        tekerGen = new float[n]; for (int i = 0; i < n; i++) { var g = ak.tekerler[i].gorsel; var rr = g ? g.GetComponentInChildren<Renderer>() : null; tekerGen[i] = .36f; }
    }

    static Texture2D yumak;
    void EfektKur()
    {
        int n = ak.tekerler.Length; tumsek = new Transform[n]; sicrama = new ParticleSystem[n]; topak = new ParticleSystem[n];
        if (!yumak) { yumak = new Texture2D(32, 32, TextureFormat.RGBA32, false); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float d = new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f; float ak2 = Mathf.PerlinNoise(x * .25f, y * .25f) * .25f; yumak.SetPixel(x, y, new Color(1 - ak2, 1 - ak2, 1 - ak2, Mathf.SmoothStep(1, 0, (d - .62f) / .38f))); } yumak.Apply(); }
        Material pm;
        if (sicramaMat) { pm = new Material(sicramaMat); pm.SetTexture("_BaseMap", yumak); }
        else
        {
            var sh = Shader.Find("Universal Render Pipeline/Particles/Lit") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            pm = new Material(sh); pm.SetTexture("_BaseMap", yumak);
        }
        for (int i = 0; i < n; i++)
        {
            var t = ak.tekerler[i];
            // tümsek: tekerin altını saran yassı çamur yığını
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(g.GetComponent<Collider>()); g.name = "CamurTumsek_" + i;
            var mr = g.GetComponent<Renderer>(); if (camurMat) mr.sharedMaterial = camurMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.transform.SetParent(transform, false); g.SetActive(false); tumsek[i] = g.transform;
            // sıçrama: tekerin arkasına (ileri gazda) fırlayan çamur damlaları
            var pg = new GameObject("CamurSicrama_" + i); pg.transform.SetParent(transform, false); var ps = pg.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(.5f, 1.0f); m.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.5f); m.startSize = new ParticleSystem.MinMaxCurve(.07f, .2f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(.3f, .22f, .14f, .95f), new Color(.45f, .34f, .22f, .9f)); m.gravityModifier = 1.6f; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 300;
            var em = ps.emission; em.rateOverTime = 0;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 22; sh.radius = .12f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, .4f));
            var pr = pg.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = pm; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play(); sicrama[i] = ps;
            // iri topaklar: az, ağır, koyu; ışıkta parlak kenarlı
            var tg = Instantiate(pg, transform); tg.name = "CamurTopak_" + i; var ts = tg.GetComponent<ParticleSystem>();
            var tm2 = ts.main; tm2.startSize = new ParticleSystem.MinMaxCurve(.14f, .3f); tm2.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 6.5f); tm2.gravityModifier = 2.2f; tm2.startLifetime = new ParticleSystem.MinMaxCurve(.6f, 1.1f);
            tm2.startColor = new ParticleSystem.MinMaxGradient(new Color(.24f, .17f, .1f, 1), new Color(.36f, .27f, .17f, 1)); tm2.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            ts.Play(); topak[i] = ts;
        }
    }

    void Update()
    {
        float hedefP = sapli && batma > .6f && ak.motorAcik && ak.kontrolde ? Mathf.Clamp01((Mathf.Abs(ak.GazGirdisi) - .15f) / .6f) : 0;
        Patinaj = Mathf.MoveTowards(Patinaj, hedefP, Time.deltaTime * 3);
        patinajSure = Patinaj > .5f ? patinajSure + Time.deltaTime : 0;
        if (sinematikGoster && !sinematikOldu && patinajSure > .5f) { sinematikOldu = true; StartCoroutine(Sinematik()); }
        if (tumsek == null || topak == null || topak[topak.Length - 1] == null || !sapli) return;
        float b = Mathf.SmoothStep(0, 1, batma), gaz = ak.motorAcik ? ak.GazGirdisi : 0;
        for (int i = 0; i < ak.tekerler.Length; i++)
        {
            var t = ak.tekerler[i]; t.c.GetWorldPose(out var p, out _); float g = t.on ? onGomme : arkaGomme; float rr = ilkYaricap[i];
            var yerel = transform.InverseTransformPoint(p); float zeminY = yerel.y - t.c.radius;   // tekerin değdiği yer
            var tm = tumsek[i]; tm.gameObject.SetActive(b > .02f);
            float yuk = (g + .05f) * b;   // tümsek tepesi zeminin üstünde
            // geniş ve yassı: lastiğin iki yanından ve önünden-arkasından taşar
            tm.localPosition = new Vector3(yerel.x, zeminY, yerel.z); tm.localRotation = Quaternion.identity;
            tm.localScale = new Vector3(tekerGen[i] + .55f, yuk * 2.2f + .02f, rr * 2.3f);
            // sıçrama: gaz yönünün tersine, tekerin arkasından yukarı
            var ps = sicrama[i]; float yon = gaz >= 0 ? -1 : 1;
            ps.transform.localPosition = new Vector3(yerel.x, zeminY + .12f, yerel.z + yon * rr * .8f);
            ps.transform.localRotation = Quaternion.LookRotation(new Vector3(0, .9f, yon), Vector3.up);
            var em = ps.emission; em.rateOverTime = b > .6f ? Mathf.Abs(gaz) * (t.on ? 70 : 110) : 0;
            var tp = topak[i]; tp.transform.localPosition = ps.transform.localPosition; tp.transform.localRotation = ps.transform.localRotation;
            var et = tp.emission; et.rateOverTime = b > .6f ? Mathf.Abs(gaz) * (t.on ? 8 : 16) : 0;
        }
    }

    public bool CamurIcinde(Vector3 p, float pay = 0)
    {
        if (!camurAlani) return false;
        var y = camurAlani.InverseTransformPoint(p);
        return Mathf.Abs(y.z) < yariUzunluk + pay && Mathf.Abs(y.x) < yariGenislik + pay;
    }

    void FixedUpdate()
    {
        if (!camurAlani || kurtuldu) return;
        if (!sapli && CamurIcinde(transform.position)) { sapli = true; if (tumsek == null) EfektKur(); }
        if (!sapli) return;

        bool yardim = itme > 0 || cekme > 0;
        batma = Mathf.MoveTowards(batma, itme > 0 ? .4f : cekme > 0 ? .25f : 1, Time.fixedDeltaTime / batmaSuresi);
        float b = Mathf.SmoothStep(0, 1, batma);
        // hızdan bağımsız durma: ortaya kalan mesafeye göre sabit yavaşlama (v² / 2d), sonra tam tutuş
        var v = rb.linearVelocity; var yatay = new Vector3(v.x, 0, v.z); float hiz = yatay.magnitude;
        if (itme > 0)
        {
            var f = transform.forward * itmeYon; float vf = Vector3.Dot(rb.linearVelocity, f);
            rb.AddForce(f * Mathf.Clamp((.6f - vf) * 5, -8, 6) * rb.mass);
        }
        else if (cekme > 0)
        {
            // vinç burundan çeker: ağırlıkla aracın kendi yönünde, ağaca doğru hafif sapma
            var d = cekmeHedef - cekmeNokta; d.y = 0; d.Normalize(); var ileri = transform.forward; ileri.y = 0; ileri.Normalize();
            if (Vector3.Dot(d, ileri) < 0) ileri = -ileri;
            // ağacın tarafına hafif kayar ve burnu ağaca döner
            var agacYon = d; d = Vector3.Slerp(ileri, d, .55f); float vf = Vector3.Dot(rb.linearVelocity, d);
            rb.AddForce(d * Mathf.Clamp((cekmeHiz * cekme - vf) * 8, 0, 14) * rb.mass);
            float aci = Vector3.SignedAngle(ileri, agacYon, Vector3.up);
            rb.AddTorque(Vector3.up * Mathf.Clamp(aci, -35, 35) * Mathf.Deg2Rad * .9f, ForceMode.Acceleration);
            foreach (var t in ak.tekerler) { t.c.brakeTorque = 0; if (Mathf.Abs(t.c.motorTorque) < 1) t.c.motorTorque = 1; }   // torksuz duran WheelCollider kıpırdamıyor: hafif tork uyandırır
        }
        else if (hiz > .05f)
        {
            var y = camurAlani.InverseTransformPoint(transform.position); float yon = Vector3.Dot(yatay, camurAlani.forward) >= 0 ? 1 : -1;
            float kalan = Mathf.Max(1.2f, (durmaNoktasi - y.z) * yon + 1.2f);
            float yav = Mathf.Max(hiz * hiz / (2 * kalan), 2.5f) * 1.15f;
            if (hiz < 1.2f) yav = Mathf.Max(yav, 6 * hiz);   // dururken kaymasın
            rb.AddForce(-yatay / hiz * Mathf.Min(yav, hiz / Time.fixedDeltaTime) * rb.mass);
        }
        rb.angularVelocity = new Vector3(rb.angularVelocity.x, rb.angularVelocity.y * (1 - .15f * b), rb.angularVelocity.z);
        // tekerler: yarıçap küçülür -> gövde çöker, teker görseli zemine gömülür; tutuş kaybolur -> boşa döner
        for (int i = 0; i < ak.tekerler.Length; i++)
        {
            var t = ak.tekerler[i]; float g = t.on ? onGomme : arkaGomme;
            t.c.radius = ilkYaricap[i] - g * b;
            var f = ilkIleri[i]; f.stiffness = Mathf.Lerp(ilkIleri[i].stiffness, .06f, b); t.c.forwardFriction = f;
            var s = ilkYan[i]; s.stiffness = Mathf.Lerp(ilkYan[i].stiffness, .5f, b); t.c.sidewaysFriction = s;
            float azami = azamiDevir * 6; if (Mathf.Abs(t.c.rotationSpeed) > azami) t.c.rotationSpeed = Mathf.Sign(t.c.rotationSpeed) * azami;   // derece/sn
        }
        // gaz verirken gövde hafifçe sarsılır (çamurda boşa dönme)
        float gaz = Mathf.Abs(ak.GazGirdisi);
        if (b > .6f && gaz > .2f && ak.motorAcik)
        {
            float tt = Time.time * 9;
            rb.AddRelativeTorque(new Vector3(Mathf.PerlinNoise(tt, 1) - .5f, 0, Mathf.PerlinNoise(tt, 7) - .5f) * rb.mass * .9f * gaz);
        }
    }

    // ilk patinajda kısa dış çekim: kamera arka tekere alçaktan bakar, yavaşça kayar, sonra geri döner
    public bool SinematikteMi { get; private set; }
    System.Collections.IEnumerator Sinematik()
    {
        var kam = FindAnyObjectByType<AracKamera>(); if (!kam) yield break;
        var cm = kam.transform; SinematikteMi = true; kam.enabled = false; var eP = cm.position; var eR = cm.rotation;
        var cam = cm.GetComponent<Camera>(); float eFov = cam ? cam.fieldOfView : 60; if (cam) cam.fieldOfView = 50;
        // sürücü tarafı (sol) arka teker: göz hizası alçak, hafif arkadan
        Vector3 bas = new Vector3(-2.6f, .45f, -4.4f), son = new Vector3(-3.1f, .7f, -2.6f), hedef = new Vector3(-.9f, .25f, -1.9f);
        for (float t = 0; t < sinematikSure; t += Time.deltaTime)
        {
            float u = Mathf.SmoothStep(0, 1, t / sinematikSure);
            var p = transform.TransformPoint(Vector3.Lerp(bas, son, u)); p += Random.insideUnitSphere * .006f * Patinaj;
            cm.position = p; cm.rotation = Quaternion.LookRotation(transform.TransformPoint(hedef) - p, Vector3.up);
            yield return null;
        }
        if (cam) cam.fieldOfView = eFov; cm.SetPositionAndRotation(eP, eR); kam.enabled = true; SinematikteMi = false;
    }

    // taş / vinç ile kurtulma: tutuş ve tekerler eski haline döner, bir daha saplanmaz
    public void Kurtul()
    {
        kurtuldu = true; sapli = false; batma = 0; rb.linearDamping = ilkSonum;
        if (tumsek != null) for (int i = 0; i < tumsek.Length; i++) { tumsek[i].gameObject.SetActive(false); var em = sicrama[i].emission; em.rateOverTime = 0; var et = topak[i].emission; et.rateOverTime = 0; }
        Patinaj = 0;
        for (int i = 0; i < ak.tekerler.Length; i++) { var c = ak.tekerler[i].c; c.radius = ilkYaricap[i]; c.forwardFriction = ilkIleri[i]; c.sidewaysFriction = ilkYan[i]; }
    }
}
